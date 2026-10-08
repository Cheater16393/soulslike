using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Configures the downloaded sword-and-shield pack: Humanoid retargeting, stable clip names derived from
    /// the file name, and loop flags. Names have to be stable because the Animator Controller and the
    /// AttackDef assets reference states by name.
    /// </summary>
    public static class SwordPackImporter
    {
        const string Folder = "Assets/_Project/Art/Animations/Mixamo";
        const string ReferenceMesh = "X Bot.fbx";

        static readonly string[] LoopingKeywords =
        {
            "idle", "walk", "run", "strafe", "block idle", "crouch idle", "power up"
        };

        [MenuItem("Souls/6. Configure Sword Pack")]
        public static void Configure()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { Folder });
            var report = new StringBuilder();
            int configured = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileName(path);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                if (file == ReferenceMesh)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.SaveAndReimport();
                    report.AppendLine("  X Bot: Humanoid rig only (used for adversaries)");
                    continue;
                }

                string clipName = CleanName(System.IO.Path.GetFileNameWithoutExtension(file));
                bool loops = Loops(file);

                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;

                ModelImporterClipAnimation[] clips = importer.clipAnimations;
                if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].name = clips.Length > 1 ? clipName + "_" + i : clipName;
                    clips[i].loopTime = loops;

                    // Locomotion is code-driven, so the clip's own root translation must not move the mesh:
                    // without this the visible character walks away from its collider and its camera.
                    clips[i].keepOriginalPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();

                report.AppendLine("  " + clipName.PadRight(20) + (loops ? "loop " : "once ") +
                                  LengthOf(path, clips.Length));
                configured++;
            }

            Debug.Log("[Souls] Sword pack configured: " + configured + " files\n" + report);
        }

        static string LengthOf(string path, int clipCount)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            float longest = 0f;
            foreach (Object asset in assets)
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    longest = Mathf.Max(longest, clip.length);
                }
            }
            return "len=" + longest.ToString("0.00") + "s clips=" + clipCount;
        }

        static bool Loops(string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            foreach (string keyword in LoopingKeywords)
            {
                if (lower.Contains(keyword)) return true;
            }
            return false;
        }

        /// <summary>"sword and shield slash (3)" -> "slash_3", "sheath sword 1" -> "sheath_sword_1".</summary>
        internal static string CleanName(string fileNameWithoutExtension)
        {
            string lower = fileNameWithoutExtension.ToLowerInvariant();
            if (lower.StartsWith("sword and shield ")) lower = lower.Substring("sword and shield ".Length);
            else if (lower.StartsWith("sword and shield")) lower = lower.Substring("sword and shield".Length);

            lower = lower.Replace("(", "_").Replace(")", string.Empty).Replace(" ", "_");
            while (lower.Contains("__")) lower = lower.Replace("__", "_");
            return lower.Trim('_');
        }
    }
}
