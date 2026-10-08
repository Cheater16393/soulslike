using Souls.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Souls.UI
{
    /// <summary>
    /// Quick slots and hand slots. Refreshes on the inventory's change event rather than every frame, so the
    /// HUD cannot show a count the inventory does not have.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryHud : MonoBehaviour
    {
        static readonly Color SelectedTint = new Color(0.92f, 0.8f, 0.45f, 1f);
        static readonly Color DimTint = new Color(0.55f, 0.55f, 0.58f, 0.55f);
        static readonly Color WeaponColor = new Color(0.75f, 0.76f, 0.8f);
        static readonly Color ShieldColor = new Color(0.45f, 0.55f, 0.75f);
        static readonly Color ConsumableColor = new Color(0.8f, 0.4f, 0.42f);

        [SerializeField] Inventory inventory;
        [SerializeField] Image[] slotFrames;
        [SerializeField] Image[] slotIcons;
        [SerializeField] Text[] slotCounts;
        [SerializeField] Text rightHandLabel;
        [SerializeField] Text leftHandLabel;

        void OnEnable()
        {
            if (inventory != null) inventory.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (inventory != null) inventory.Changed -= Refresh;
        }

        void Refresh()
        {
            if (inventory == null) return;

            for (int i = 0; i < slotFrames.Length && i < Inventory.SlotCount; i++)
            {
                QuickSlot slot = inventory.Slot(i);
                bool filled = !slot.IsEmpty;

                if (slotIcons != null && i < slotIcons.Length && slotIcons[i] != null)
                {
                    slotIcons[i].enabled = filled;
                    slotIcons[i].sprite = filled ? slot.item.Icon : null;
                    slotIcons[i].color = filled ? TintFor(slot.item) : Color.clear;
                }

                if (slotCounts != null && i < slotCounts.Length && slotCounts[i] != null)
                {
                    slotCounts[i].text = filled && slot.count > 1 ? slot.count.ToString() : string.Empty;
                }

                if (slotFrames[i] != null)
                {
                    slotFrames[i].color = i == inventory.Selected ? SelectedTint : DimTint;
                }
            }

            if (rightHandLabel != null) rightHandLabel.text = inventory.RightHand != null ? inventory.RightHand.DisplayName : string.Empty;
            if (leftHandLabel != null) leftHandLabel.text = inventory.LeftHand != null ? inventory.LeftHand.DisplayName : string.Empty;
        }

        static Color TintFor(Data.ItemDef item)
        {
            switch (item.Kind)
            {
                case Data.ItemKind.Shield: return ShieldColor;
                case Data.ItemKind.Consumable: return ConsumableColor;
                default: return WeaponColor;
            }
        }
    }
}
