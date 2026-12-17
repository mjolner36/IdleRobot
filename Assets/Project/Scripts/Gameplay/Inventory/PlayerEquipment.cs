using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using Idle.Gameplay.Robots;
using UnityEngine;

namespace Idle.Gameplay.Inventory
{
    [Serializable]
    public sealed class PlayerEquipment : IDisposable
    {
        [Serializable]
        private sealed class EquippedItem
        {
            public ItemDefinition Item;
            [NonSerialized] public AffixEffectBuilder.Effect[] Effects;
        }

        [SerializeField, GameplayTagFilter("Equipment.Slot"), DictionaryDisplay(keyLabel = "Slot", valueLabel = "Part")]
        private Dictionary<GameplayTag, EquippedItem> slots = new();

        [NonSerialized] private PlayerInventory inventory;
        [NonSerialized] private AbilitySystemComponent asc;
        [NonSerialized] private RobotModel model;

        public event Action<GameplayTag> OnEquipmentChanged;

        public static GameplayTag GetSlotTag(BodyPartSlot slot) => slot switch
        {
            BodyPartSlot.Head => GameplayTagManager.RequestTag("Equipment.Slot.Head"),
            BodyPartSlot.Body => GameplayTagManager.RequestTag("Equipment.Slot.Body"),
            BodyPartSlot.RightArm => GameplayTagManager.RequestTag("Equipment.Slot.Arm.Right"),
            BodyPartSlot.LeftArm => GameplayTagManager.RequestTag("Equipment.Slot.Arm.Left"),
            BodyPartSlot.RightLeg => GameplayTagManager.RequestTag("Equipment.Slot.Leg.Right"),
            BodyPartSlot.LeftLeg => GameplayTagManager.RequestTag("Equipment.Slot.Leg.Left"),
            BodyPartSlot.Lenses => GameplayTagManager.RequestTag("Equipment.Slot.Lenses"),
            _ => GameplayTag.None
        };

        public ItemDefinition GetEquipped(GameplayTag slot) => slots.GetValueOrDefault(slot)?.Item;

        internal void Initialize(PlayerInventory inventory, AbilitySystemComponent asc)
        {
            if (slots.Count != BodyPart.SlotCount)
                throw new InvalidOperationException("Starting equipment must contain one item for each robot slot.");

            this.inventory = inventory;
            this.asc = asc;
            try
            {
                // Prepare the entire set before changing any attributes.
                foreach (var (slot, entry) in slots)
                {
                    var item = entry?.Item;
                    if (item == null || !item.FitsEquipSlot(slot))
                        throw new InvalidOperationException($"Missing or incompatible starting item for '{slot}'.");
                    if (!AffixEffectBuilder.TryBuild(item, out var effects))
                        throw new InvalidOperationException($"Invalid affixes on starting item '{item.name}'.");

                    entry.Effects = effects;
                }

                foreach (var entry in slots.Values)
                    AffixEffectBuilder.Apply(asc, entry.Effects);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal bool CanDisplayOn(RobotModel model)
        {
            if (asc == null)
                return false;

            foreach (var entry in slots.Values)
                if (!model.CanEquip(entry.Item.BodyPart))
                    return false;

            return true;
        }

        internal void BindModel(RobotModel model) => this.model = model;

        public bool TryEquip(int inventoryIndex, GameplayTag slot)
        {
            if (asc == null || !slots.TryGetValue(slot, out var entry))
                return false;

            var item = inventory.FindItemAtSlot(inventoryIndex);
            if (item == null || !item.FitsEquipSlot(slot) ||
                (model != null && !model.CanEquip(item.BodyPart)))
                return false;

            var previous = entry.Item;
            if (previous == item)
                return true;
            if (!AffixEffectBuilder.TryBuild(item, out var effects))
                return false;

            // Keep the previous bonuses until the new ones are active, including bonuses to spent resources.
            try
            {
                AffixEffectBuilder.Apply(asc, effects);
            }
            catch
            {
                AffixEffectBuilder.Release(asc, effects);
                throw;
            }

            AffixEffectBuilder.Release(asc, entry.Effects);
            entry.Effects = effects;
            entry.Item = item;
            inventory.ExchangeEquippedItem(inventoryIndex, previous);
            OnEquipmentChanged?.Invoke(slot);
            return true;
        }

        public void Dispose()
        {
            foreach (var entry in slots.Values)
            {
                if (entry?.Effects == null)
                    continue;

                AffixEffectBuilder.Release(asc, entry.Effects);
                entry.Effects = null;
            }
            asc = null;
        }
    }
}
