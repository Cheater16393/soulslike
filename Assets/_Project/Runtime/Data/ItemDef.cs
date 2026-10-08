using UnityEngine;

namespace Souls.Data
{
    public enum ItemKind { Weapon, Shield, Consumable }

    /// <summary>
    /// Only the effects that exist today. Stamina buff, poison and damage buff are queued behind the status
    /// effect system, and listing them here without one would create items that silently do nothing.
    /// </summary>
    public enum ConsumableEffect { Heal }

    [CreateAssetMenu(menuName = "Souls/Items/Item Definition", fileName = "Item_")]
    public sealed class ItemDef : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField] Sprite icon;
        [SerializeField] ItemKind kind;

        [Header("Weapon")]
        [SerializeField] AttackDef[] combo;

        [Header("Consumable")]
        [SerializeField] ConsumableEffect effect = ConsumableEffect.Heal;
        [SerializeField, Min(0f)] float healAmount = 60f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public Sprite Icon => icon;
        public ItemKind Kind => kind;
        public AttackDef[] Combo => kind == ItemKind.Weapon ? combo : null;
        public ConsumableEffect Effect => effect;
        public float HealAmount => healAmount;
        public bool IsStackable => kind == ItemKind.Consumable;
    }
}
