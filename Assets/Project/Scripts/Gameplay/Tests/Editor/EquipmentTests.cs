using System.Collections.Generic;
using System.Reflection;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Effects;
using Idle.Gameplay.Characters;
using Idle.Gameplay.Inventory;
using Klepa.Modular;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idle.Gameplay.Tests
{
    public sealed class EquipmentTests
    {
        private readonly List<Object> temporary = new();
        private GameObject owner;
        private PlayerInventory inventory;
        private PlayerEquipment equipment;
        private AbilitySystemComponent asc;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/Player/PlayerState.prefab");
            Assert.IsNotNull(prefab);
            owner = Object.Instantiate(prefab);
            var state = owner.GetComponent<PlayerState>();
            // Edit Mode skips the runtime lifecycle of the instantiated prefab.
            typeof(PlayerState).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(state, null);
            inventory = state.Inventory;
            equipment = state.Equipment;
            asc = state.ASC;
        }

        [TearDown]
        public void TearDown()
        {
            equipment?.Dispose();
            Object.DestroyImmediate(owner);
            foreach (var obj in temporary)
                if (obj)
                    Object.DestroyImmediate(obj);
            temporary.Clear();
        }

        [Test]
        public void AllSevenStartingItemsMatchTheirSlotAndModel()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/Klepa/Klepa.prefab")
                .GetComponent<KlepaLoadout>();
            Assert.AreEqual(7, KlepaLoadout.SlotCount);
            for (int i = 0; i < KlepaLoadout.SlotCount; i++)
            {
                var slot = (Slot)i;
                var item = Equipped(slot);
                Assert.IsNotNull(item, slot.ToString());
                Assert.AreEqual(slot, item.BodyPart.slot);
                Assert.IsTrue(model.CanEquip(item.BodyPart), item.name);
            }
        }

        [Test]
        public void SerializedMapsReflectTheSwapAndOnlyContainOccupiedSlots()
        {
            var head = Equipped(Slot.Head);
            var replacement = AssetDatabase.LoadAssetAtPath<ItemDefinition>(
                "Assets/Project/Data/Items/Klepa/ID_Head-Headphones.asset");
            using var data = new SerializedObject(owner.GetComponent<PlayerState>());
            Assert.AreEqual(0, data.FindProperty("inventory.slots").arraySize);
            Assert.AreEqual(0, inventory.AddItem(replacement));
            Assert.IsTrue(inventory.TryMoveItem(0, 39));
            Assert.IsTrue(equipment.TryEquip(39, head.EquipSlot));

            data.Update();
            var items = data.FindProperty("inventory.slots");
            Assert.AreEqual(1, items.arraySize);
            var row = items.GetArrayElementAtIndex(0);
            Assert.AreEqual(39, row.FindPropertyRelative("key").intValue);
            Assert.AreSame(head, row.FindPropertyRelative("value.Item").objectReferenceValue);
            Assert.AreEqual(1, row.FindPropertyRelative("value.Count").intValue);

            var parts = data.FindProperty("equipment.slots");
            Assert.AreEqual(KlepaLoadout.SlotCount, parts.arraySize);
            for (int i = 0; i < parts.arraySize; i++)
            {
                var part = parts.GetArrayElementAtIndex(i);
                var tag = GameplayTagManager.RequestTag(part.FindPropertyRelative("key.m_Name").stringValue);
                Assert.AreSame(equipment.GetEquipped(tag), part.FindPropertyRelative("value.Item").objectReferenceValue);
            }
            Assert.AreSame(replacement, Equipped(Slot.Head));

            Assert.IsTrue(inventory.TryRemoveAtSlot(39));
            data.Update();
            Assert.AreEqual(0, data.FindProperty("inventory.slots").arraySize);
        }

        [Test]
        public void ClonedStateOwnsItsSlotsAndDoesNotInheritActiveEffects()
        {
            var original = Equipped(Slot.Head);
            var head = WithShield(Slot.Head);
            inventory.AddItem(head);
            Assert.IsTrue(equipment.TryEquip(0, head.EquipSlot));
            Assert.AreEqual(5f, Shield());

            var clone = Object.Instantiate(owner);
            temporary.Add(clone);
            var copy = clone.GetComponent<PlayerState>();
            Assert.AreNotSame(inventory, copy.Inventory);
            Assert.AreNotSame(equipment, copy.Equipment);
            Assert.AreSame(original, copy.Inventory.FindItemAtSlot(0));
            Assert.AreSame(head, copy.Equipment.GetEquipped(head.EquipSlot));
            Assert.IsTrue(copy.Inventory.TryRemoveAtSlot(0));
            Assert.AreSame(original, inventory.FindItemAtSlot(0));

            copy.Equipment.Dispose();
            Assert.AreEqual(5f, Shield());
            Assert.IsTrue(equipment.TryEquip(0, original.EquipSlot));
            Assert.AreSame(head, copy.Equipment.GetEquipped(head.EquipSlot));
            Assert.AreEqual(0f, Shield());
        }

        [Test]
        public void DisposingEquipmentReleasesBonusesAndKeepsTheItem()
        {
            var head = WithShield(Slot.Head);
            inventory.AddItem(head);
            Assert.IsTrue(equipment.TryEquip(0, head.EquipSlot));
            Assert.AreEqual(5f, Shield());

            equipment.Dispose();
            equipment.Dispose();

            Assert.AreEqual(0f, Shield());
            Assert.AreSame(head, Equipped(Slot.Head));
        }

        [Test]
        public void FullBagExchangesTheHeadInPlaceWithoutChangingLenses()
        {
            var head = Equipped(Slot.Head);
            var lenses = Equipped(Slot.Lenses);
            var replacement = AssetDatabase.LoadAssetAtPath<ItemDefinition>(
                "Assets/Project/Data/Items/Klepa/ID_Head-Headphones.asset");
            Assert.AreNotSame(head, replacement);
            Assert.AreEqual(0, inventory.AddItem(replacement, inventory.Capacity));
            int index = inventory.Capacity - 1;
            int changes = 0;
            inventory.OnInventoryChanged += () =>
            {
                Assert.AreSame(replacement, Equipped(Slot.Head));
                Assert.AreSame(head, inventory.FindItemAtSlot(index));
                changes++;
            };

            Assert.IsTrue(equipment.TryEquip(index, head.EquipSlot));
            Assert.AreEqual(1, changes);
            Assert.AreEqual(-1, inventory.FindFreeSlotIndex());
            Assert.AreSame(lenses, Equipped(Slot.Lenses));
        }

        [Test]
        public void WrongSlotRejectsTheSwapWithoutNotificationsOrChanges()
        {
            var head = Equipped(Slot.Head);
            var lenses = Equipped(Slot.Lenses);
            inventory.AddItem(head);
            int changes = 0;
            inventory.OnInventoryChanged += () => changes++;
            equipment.OnEquipmentChanged += _ => changes++;

            Assert.IsFalse(equipment.TryEquip(0, lenses.EquipSlot));
            Assert.AreSame(head, inventory.FindItemAtSlot(0));
            Assert.AreSame(head, Equipped(Slot.Head));
            Assert.AreSame(lenses, Equipped(Slot.Lenses));
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void SwappingOutOneOfTwoIdenticalBonusesRemovesOnlyItsContribution()
        {
            var head = WithShield(Slot.Head);
            var body = WithShield(Slot.Body);
            inventory.AddItem(head);
            inventory.AddItem(body);
            Assert.IsTrue(equipment.TryEquip(0, head.EquipSlot));
            Assert.IsTrue(equipment.TryEquip(1, body.EquipSlot));
            Assert.AreEqual(10f, Shield());
            Assert.IsTrue(equipment.TryEquip(0, head.EquipSlot));
            Assert.AreEqual(5f, Shield());
            Assert.IsTrue(equipment.TryEquip(1, body.EquipSlot));
            Assert.AreEqual(0f, Shield());
        }

        [Test]
        public void ImplicitAndAffixShareAnEffectButKeepIndependentDamageFilters()
        {
            var item = Object.Instantiate(Equipped(Slot.Head));
            temporary.Add(item);
            using var data = new SerializedObject(item);
            var implicitMod = AddDamageModifier(data, "implicits", AffixOperation.Increased, 0.2f);
            implicitMod.FindPropertyRelative("damageTypeTag.m_Name").stringValue = "DamageType.Elemental";
            var affix = AddDamageModifier(data, "affixes", AffixOperation.Increased, 0.1f);
            affix.FindPropertyRelative("skillTag.m_Name").stringValue = "Ability.ColdStrike";
            data.ApplyModifiedPropertiesWithoutUndo();

            int before = asc.ActiveGameplayEffects.Count;
            inventory.AddItem(item);
            Assert.IsTrue(equipment.TryEquip(0, item.EquipSlot));
            Assert.AreEqual(before + 1, asc.ActiveGameplayEffects.Count);
            Assert.AreEqual(130f, Damage("DamageType.Elemental.Cold", "Ability.ColdStrike"), 0.001f);
            Assert.AreEqual(120f, Damage("DamageType.Elemental.Fire"), 0.001f);
            Assert.AreEqual(110f, Damage("DamageType.Physical", "Ability.ColdStrike"), 0.001f);
            Assert.AreEqual(100f, Damage("DamageType.Physical"), 0.001f);

            float Damage(params string[] tags)
            {
                var source = new GameplayTagContainer();
                foreach (string tag in tags)
                    source.AddTag(GameplayTagManager.RequestTag(tag));
                return asc.AttributeSet.EvaluateWithBaseValue(GameplayTagManager.RequestTag("Attribute.Damage"),
                    100f, new GameplayEffectContext(source));
            }
        }

        [Test]
        public void FlatDamageWithoutASpecificTypeCannotReplaceWorkingEquipment()
        {
            var head = WithShield(Slot.Head);
            inventory.AddItem(head);
            Assert.IsTrue(equipment.TryEquip(0, head.EquipSlot));
            var item = Object.Instantiate(head);
            temporary.Add(item);
            using var data = new SerializedObject(item);
            var affix = AddDamageModifier(data, "implicits", AffixOperation.Flat, 10f);
            affix.FindPropertyRelative("damageTypeTag.m_Name").stringValue = "DamageType.Elemental";
            data.ApplyModifiedPropertiesWithoutUndo();
            inventory.AddItem(item);

            Assert.IsFalse(equipment.TryEquip(1, head.EquipSlot));
            Assert.AreSame(item, inventory.FindItemAtSlot(1));
            Assert.AreSame(head, Equipped(Slot.Head));
            Assert.AreEqual(5f, Shield());
        }

        private static SerializedProperty AddDamageModifier(SerializedObject data, string field, AffixOperation op,
            float value)
        {
            var list = data.FindProperty(field);
            list.arraySize = 1;
            var modifier = list.GetArrayElementAtIndex(0);
            modifier.FindPropertyRelative("attribute.m_Name").stringValue = "Attribute.Damage";
            modifier.FindPropertyRelative("operation").intValue = (int)op;
            modifier.FindPropertyRelative("magnitude").floatValue = value;
            return modifier;
        }

        [Test]
        public void ConditionalAffixTracksOwnerTagsWithoutReequipping()
        {
            var casting = GameplayTagManager.RequestTag("State.Casting");
            var head = WithShield(Slot.Head, casting.Name);
            inventory.AddItem(head);
            Assert.IsTrue(equipment.TryEquip(0, head.EquipSlot));
            Assert.AreEqual(0f, Shield());
            asc.AddLooseGameplayTag(casting);
            Assert.AreEqual(5f, Shield());
            asc.RemoveLooseGameplayTag(casting);
            Assert.AreEqual(0f, Shield());
        }

        private ItemDefinition Equipped(Slot slot) => equipment.GetEquipped(PlayerEquipment.GetSlotTag(slot));

        private float Shield() => asc.AttributeSet.EvaluateWithBaseValue(GameplayTagManager.RequestTag("Attribute.Shield"), 0f);

        private ItemDefinition WithShield(Slot slot, string condition = null)
        {
            var item = Object.Instantiate(Equipped(slot));
            temporary.Add(item);
            using var data = new SerializedObject(item);
            var affixes = data.FindProperty("affixes");
            affixes.arraySize++;
            var affix = affixes.GetArrayElementAtIndex(affixes.arraySize - 1);
            affix.FindPropertyRelative("attribute.m_Name").stringValue = "Attribute.Shield";
            affix.FindPropertyRelative("operation").intValue = (int)AffixOperation.Flat;
            affix.FindPropertyRelative("magnitude").floatValue = 5f;
            if (condition != null)
                affix.FindPropertyRelative("conditionTag.m_Name").stringValue = condition;
            data.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }
    }
}
