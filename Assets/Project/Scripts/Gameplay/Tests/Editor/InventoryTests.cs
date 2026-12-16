using Idle.Gameplay.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idle.Gameplay.Tests
{
    public sealed class InventoryTests
    {
        private PlayerInventory inventory;
        private ItemDefinition item;
        private ItemDefinition stackable;

        [SetUp]
        public void SetUp()
        {
            inventory = new PlayerInventory();
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            stackable = ScriptableObject.CreateInstance<ItemDefinition>();
            using var data = new SerializedObject(stackable);
            data.FindProperty("maxStackSize").intValue = 5;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(item);
            Object.DestroyImmediate(stackable);
        }

        [Test]
        public void SwappingStacksPreservesCountsAndRemovingAnItemFreesItsSlot()
        {
            Assert.AreEqual(40, inventory.Capacity);
            Assert.AreEqual(0, inventory.AddItem(item));
            Assert.AreEqual(0, inventory.AddItem(stackable, 3));
            Assert.IsTrue(inventory.TryMoveItem(0, 1));
            Assert.AreSame(stackable, inventory.FindItemAtSlot(0));
            Assert.AreEqual(3, inventory.GetCountAtSlot(0));
            Assert.AreSame(item, inventory.FindItemAtSlot(1));
            Assert.IsTrue(inventory.TryRemoveAtSlot(1));
            Assert.AreEqual(1, inventory.FindFreeSlotIndex());
            Assert.AreEqual(0, inventory.GetCountAtSlot(1));
            Assert.IsFalse(inventory.TryRemoveAtSlot(1));
            Assert.IsFalse(inventory.TryMoveItem(0, inventory.Capacity));
        }

        [Test]
        public void MovingPartiallyMergesStacksAndAddingFillsExistingStacksBeforeEmptySlots()
        {
            Assert.AreEqual(0, inventory.AddItem(stackable, 8));
            Assert.IsTrue(inventory.TryRemoveAtSlot(0, 1));
            Assert.IsTrue(inventory.TryMoveItem(1, 0));
            Assert.AreEqual(5, inventory.GetCountAtSlot(0));
            Assert.AreEqual(2, inventory.GetCountAtSlot(1));

            Assert.IsTrue(inventory.TryMoveItem(0, 2));
            Assert.AreEqual(0, inventory.AddItem(stackable, 4));
            Assert.AreEqual(5, inventory.GetCountAtSlot(1));
            Assert.AreEqual(1, inventory.GetCountAtSlot(0));
        }

        [Test]
        public void OverflowReturnsOnlyUnstoredItemsAndFailedAddsDoNotNotify()
        {
            int changes = 0;
            inventory.OnInventoryChanged += () => changes++;
            int fullCount = inventory.Capacity * stackable.MaxStackSize;
            Assert.AreEqual(3, inventory.AddItem(stackable, fullCount + 3));
            Assert.AreEqual(-1, inventory.FindFreeSlotIndex());
            Assert.AreEqual(2, inventory.AddItem(item, 2));
            Assert.AreEqual(1, changes);
        }
    }
}
