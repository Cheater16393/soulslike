using System;
using System.Collections.Generic;
using Souls.Combat;
using Souls.Data;
using UnityEngine;

namespace Souls.Items
{
    [Serializable]
    public struct QuickSlot
    {
        public ItemDef item;
        public int count;

        public QuickSlot(ItemDef item, int count)
        {
            this.item = item;
            this.count = count;
        }

        public bool IsEmpty => item == null || count <= 0;
    }

    /// <summary>
    /// Four quick slots plus two hand slots. This layer owns what the player is carrying and which item is
    /// selected; it deliberately does not know about stats, which is why using a consumable only supports the
    /// effects ItemDef can actually describe.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Inventory : MonoBehaviour
    {
        public const int SlotCount = 4;

        [SerializeField] QuickSlot[] slots = NewSlots();
        [SerializeField] int selected;
        [SerializeField] ItemDef leftHand;
        [SerializeField] ItemDef rightHand;

        HealthComponent health;

        public event Action Changed;

        public IReadOnlyList<QuickSlot> Slots => slots;
        public int Selected => Mathf.Clamp(selected, 0, SlotCount - 1);
        public ItemDef LeftHand => leftHand;
        public ItemDef RightHand => rightHand;

        public AttackDef[] WeaponCombo => rightHand != null ? rightHand.Combo : null;

        public QuickSlot Slot(int index) =>
            index >= 0 && index < slots.Length ? slots[index] : default;

        public ItemDef SelectedItem => Slot(Selected).item;

        static QuickSlot[] NewSlots()
        {
            var array = new QuickSlot[SlotCount];
            return array;
        }

        void Awake()
        {
            if (slots == null || slots.Length != SlotCount) slots = NewSlots();
            health = GetComponent<HealthComponent>();
        }

        public bool Select(int index)
        {
            index = Mathf.Clamp(index, 0, SlotCount - 1);
            if (index == selected) return false;
            selected = index;
            Changed?.Invoke();
            return true;
        }

        public void Cycle(int delta)
        {
            int next = ((selected + delta) % SlotCount + SlotCount) % SlotCount;
            Select(next);
        }

        public bool Add(ItemDef item, int count = 1)
        {
            if (item == null || count <= 0) return false;

            if (item.IsStackable)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].item == item)
                    {
                        slots[i] = new QuickSlot(item, slots[i].count + count);
                        Changed?.Invoke();
                        return true;
                    }
                }
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty) continue;
                slots[i] = new QuickSlot(item, item.IsStackable ? count : 1);
                Changed?.Invoke();
                return true;
            }

            return false;
        }

        public bool Remove(ItemDef item, int count = 1)
        {
            if (item == null) return false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].item != item) continue;
                int remaining = slots[i].count - count;
                slots[i] = remaining > 0 ? new QuickSlot(item, remaining) : default;
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>Returns true only when the item was consumed, so the caller can play a sound or not.</summary>
        public bool UseSelected()
        {
            QuickSlot slot = Slot(Selected);
            if (slot.IsEmpty || health == null || !health.IsAlive) return false;
            if (slot.item.Kind != ItemKind.Consumable) return false;

            if (slot.item.Effect == ConsumableEffect.Heal)
            {
                if (health.HealthPercent >= 1f) return false;
                health.Heal(slot.item.HealAmount);
            }
            else
            {
                return false;
            }

            Remove(slot.item, 1);
            return true;
        }

        public bool EquipRightHand(ItemDef item)
        {
            if (item == null || item.Kind != ItemKind.Weapon) return false;
            rightHand = item;
            Changed?.Invoke();
            return true;
        }

        public bool EquipLeftHand(ItemDef item)
        {
            if (item == null) return false;
            leftHand = item;
            Changed?.Invoke();
            return true;
        }

        public void LoadFrom(List<ItemSaveEntry> entries)
        {
            slots = NewSlots();
            if (entries == null) { Changed?.Invoke(); return; }

            for (int i = 0; i < Mathf.Min(entries.Count, slots.Length); i++)
            {
                slots[i] = new QuickSlot(ItemDatabase.Find(entries[i].itemId), entries[i].count);
            }
            Changed?.Invoke();
        }

        public List<ItemSaveEntry> Capture()
        {
            var entries = new List<ItemSaveEntry>();
            for (int i = 0; i < slots.Length; i++)
            {
                entries.Add(new ItemSaveEntry
                {
                    itemId = slots[i].IsEmpty ? string.Empty : slots[i].item.Id,
                    count = slots[i].IsEmpty ? 0 : slots[i].count
                });
            }
            return entries;
        }
    }

    [Serializable]
    public struct ItemSaveEntry
    {
        public string itemId;
        public int count;
    }
}
