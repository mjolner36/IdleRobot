using System;
using System.Collections.Generic;
using UnityEngine;

namespace Idle.Gameplay.Inventory
{
    [Serializable]
    public sealed class PlayerInventory
    {
        [Serializable]
        private struct Stack
        {
            public ItemDefinition Item;
            public int Count;

            public Stack(ItemDefinition item, int count)
            {
                Item = item;
                Count = count;
            }
        }

        [SerializeField, DictionaryDisplay(keyLabel = "Index", valueLabel = "Stack", keyColumnFraction = 0.2f)]
        private Dictionary<int, Stack> slots = new();

        public int Capacity => 40;
        public event Action OnInventoryChanged;

        internal void Validate()
        {
            foreach (var (index, stack) in slots)
                if ((uint)index >= Capacity || !stack.Item || stack.Count < 1 || stack.Count > stack.Item.MaxStackSize)
                    throw new InvalidOperationException($"Invalid inventory stack at slot {index}.");
        }

        public ItemDefinition FindItemAtSlot(int index) => slots.GetValueOrDefault(index).Item;
        public int GetCountAtSlot(int index) => slots.GetValueOrDefault(index).Count;

        public int FindFreeSlotIndex()
        {
            for (int i = 0; i < Capacity; i++)
                if (!slots.ContainsKey(i))
                    return i;

            return -1;
        }

        /// <summary>Fill existing stacks, then empty slots. Returns the count that did not fit.</summary>
        public int AddItem(ItemDefinition item, int count = 1)
        {
            if (item == null || count <= 0)
                return count;

            int remaining = count;
            int maxStack = item.MaxStackSize;
            if (maxStack > 1)
            {
                for (int i = 0; i < Capacity && remaining > 0; i++)
                {
                    if (!slots.TryGetValue(i, out var stack) || stack.Item != item || stack.Count >= maxStack)
                        continue;

                    int added = Math.Min(remaining, maxStack - stack.Count);
                    stack.Count += added;
                    slots[i] = stack;
                    remaining -= added;
                }
            }

            for (int i = 0; i < Capacity && remaining > 0; i++)
            {
                if (slots.ContainsKey(i))
                    continue;

                int added = Math.Min(remaining, maxStack);
                slots[i] = new Stack(item, added);
                remaining -= added;
            }

            if (remaining != count)
                OnInventoryChanged?.Invoke();

            return remaining;
        }

        public bool TryRemoveAtSlot(int index, int count = 1)
        {
            if (count <= 0 || !slots.TryGetValue(index, out var stack))
                return false;

            stack.Count -= count;
            if (stack.Count > 0)
                slots[index] = stack;
            else
                slots.Remove(index);

            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool TryMoveItem(int from, int to)
        {
            if (from == to || (uint)to >= Capacity || !slots.TryGetValue(from, out var source))
                return false;

            var target = slots.GetValueOrDefault(to);
            if (source.Item == target.Item && target.Count < source.Item.MaxStackSize)
            {
                int moved = Math.Min(source.Count, source.Item.MaxStackSize - target.Count);
                target.Count += moved;
                slots[to] = target;
                return TryRemoveAtSlot(from, moved);
            }

            slots[to] = source;
            if (target.Item)
                slots[from] = target;
            else
                slots.Remove(from);

            OnInventoryChanged?.Invoke();
            return true;
        }

        // Equipment validates the outgoing item and commits its slot before notifying observers.
        internal void ExchangeEquippedItem(int index, ItemDefinition previous)
        {
            slots[index] = new Stack(previous, 1);
            OnInventoryChanged?.Invoke();
        }
    }
}
