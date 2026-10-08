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
        public const string IconFolder = "Assets/_Project/Art/Icons";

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
                Longsword = Ensure("Item_Longsword", "Longsword", ItemKind.Weapon, "broadsword",
                    weapon => SerializedField.Set(weapon, "combo", combo)),
                HeaterShield = Ensure("Item_Heater_Shield", "Heater Shield", ItemKind.Shield, "rosa-shield", null),
                SmallElixir = Ensure("Item_Small_Elixir", "Small Elixir", ItemKind.Consumable, "potion-ball",
                    item => SerializedField.Set(item, "healAmount", 60f)),
                LargeElixir = Ensure("Item_Large_Elixir", "Large Elixir", ItemKind.Consumable, "round-bottom-flask",
                    item => SerializedField.Set(item, "healAmount", 140f))
            };
        }

        static ItemDef Ensure(string id, string displayName, ItemKind kind, string iconName,
                             System.Action<ItemDef> configure)
        {
            string path = ItemFolder + "/" + id + ".asset";
            ItemDef existing = AssetDatabase.LoadAssetAtPath<ItemDef>(path);
            if (existing != null)
            {
                if (existing.Icon == null)
                {
                    SerializedField.Set(existing, "icon", Icon(iconName));
                    EditorUtility.SetDirty(existing);
                }
                return existing;
            }

            ItemDef item = ScriptableObject.CreateInstance<ItemDef>();
            SerializedField.Set(item, "id", id);
            SerializedField.Set(item, "displayName", displayName);
            SerializedField.Set(item, "kind", kind);
            SerializedField.Set(item, "icon", Icon(iconName));
            configure?.Invoke(item);

            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        static Sprite Icon(string name)
        {
            string spritePath = IconFolder + "/" + name + ".svg";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite != null) return sprite;

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(spritePath))
            {
                if (asset is Sprite subAsset) return subAsset;
            }

            Debug.LogWarning("[Souls] No sprite imported for " + spritePath +
                             " — is com.unity.2d.sprite (SVG importer) enabled?");
            return null;
        }

        [MenuItem("Souls/11. Diagnose SVG Import")]
        public static void Diagnose()
        {
            var report = new System.Text.StringBuilder();
            string[] files = Directory.GetFiles(Application.dataPath + "/_Project/Art/Icons", "*.svg");

            foreach (string file in files)
            {
                string assetPath = "Assets/_Project/Art/Icons/" + Path.GetFileName(file);
                var types = new System.Collections.Generic.List<string>();
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                {
                    types.Add(asset.GetType().Name + ":" + asset.name);
                }
                report.AppendLine("  " + Path.GetFileName(file) + " -> " +
                                  (types.Count == 0 ? "NOTHING" : string.Join(", ", types)));
            }

            Debug.Log("[Souls] SVG import diagnosis\n" + report);
        }
    }
}
