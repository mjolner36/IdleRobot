using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using Idle.Gameplay.Robots;
using UnityEngine;

namespace Idle.Gameplay.Inventory
{
    [CreateAssetMenu(menuName = "Gameplay/Inventory/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, GameplayTagFilter("Item.Type")] private GameplayTag itemType;
        [SerializeField, GameplayTagFilter("Item.Rarity")] private GameplayTag rarity;
        [SerializeField, Min(1)] private int maxStackSize = 1;
        [SerializeField, GameplayTagFilter("Equipment.Slot")] private GameplayTag equipSlot;
        [SerializeField] private ItemAffix[] implicits = Array.Empty<ItemAffix>();
        [SerializeField] private ItemAffix[] affixes = Array.Empty<ItemAffix>();
        [SerializeField] private BodyPart bodyPart;

        public int MaxStackSize => Mathf.Max(1, maxStackSize);
        public GameplayTag EquipSlot => equipSlot;
        public IReadOnlyList<ItemAffix> Implicits => implicits;
        public IReadOnlyList<ItemAffix> Affixes => affixes;
        public BodyPart BodyPart => bodyPart;

        public bool FitsEquipSlot(GameplayTag slot) =>
            MaxStackSize == 1 && bodyPart != null && slot.IsValid && !slot.IsNone &&
            equipSlot == slot && PlayerEquipment.GetSlotTag(bodyPart.slot) == slot;
    }
}
