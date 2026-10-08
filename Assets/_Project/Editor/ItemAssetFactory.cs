using System.IO;
using UnityEditor;
using UnityEngine;
using Souls.Data;

namespace Souls.EditorTools
{
    /// <summary>
    /// Creates the starting item assets. Existing files are loaded back rather than overwritten so renamed or
    /// retuned items survive a scene regeneration.
    /// </summary>
    public static class ItemAssetFactory
    {
        public const string ItemFolder = ProjectBootstrapper.DataFolder + "/Items";

        public class Kit
        {
            public ItemDef Longsword;
            public ItemDef HeaterShield;
            public ItemDef SmallElixir;
            public ItemDef LargeElixir;

            public ItemDef[] All => new[] { Longsword, HeaterShield, SmallElixir, LargeElixir };
        }

        public static Kit Build(AttackDef[] combo)
        {
            ProjectBootstrapper.EnsureFolder(ItemFolder);

            return new Kit
            {
                Longsword = Ensure("Item_Longsword", "Longsword", ItemKind.Weapon,
                    weapon => SerializedField.Set(weapon, "combo", combo)),
                HeaterShield = Ensure("Item_Heater_Shield", "Heater Shield", ItemKind.Shield, null),
                SmallElixir = Ensure("Item_Small_Elixir", "Small Elixir", ItemKind.Consumable,
                    item => SerializedField.Set(item, "healAmount", 60f)),
                LargeElixir = Ensure("Item_Large_Elixir", "Large Elixir", ItemKind.Consumable,
                    item => SerializedField.Set(item, "healAmount", 140f))
            };
        }

        static ItemDef Ensure(string id, string displayName, ItemKind kind, System.Action<ItemDef> configure)
        {
            string path = ItemFolder + "/" + id + ".asset";
            ItemDef existing = AssetDatabase.LoadAssetAtPath<ItemDef>(path);
            if (existing != null) return existing;

            ItemDef item = ScriptableObject.CreateInstance<ItemDef>();
            SerializedField.Set(item, "id", id);
            SerializedField.Set(item, "displayName", displayName);
            SerializedField.Set(item, "kind", kind);
            configure?.Invoke(item);

            AssetDatabase.CreateAsset(item, path);
            return item;
        }
    }
}
