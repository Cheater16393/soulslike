using System.Text;
using UnityEditor;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Turns the rigged FBX into a Unity Humanoid so free clips (Mixamo and friends) retarget onto it,
    /// and lists the animation takes the file already ships with.
    /// </summary>
    public static class CharacterRigSetup
    {
        const string SolusPath = "Assets/_Project/Art/Characters/SolusKnight/Solus_The_Knight.fbx";
        const string CharactersRoot = "Assets/_Project/Art/Characters";

        [MenuItem("Souls/12. Configure All Character Rigs")]
        public static void ConfigureAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { CharactersRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                try
                {
                    ConfigureAsset(path);
                }
                catch (System.Exception e)
                {
                    // One unmappable model must not stop the rest of the batch.
                    Debug.LogError("[Souls] Rig configuration failed for " + path + ": " + e.Message);
                }
            }
        }

        [MenuItem("Souls/5. Configure Solus As Humanoid")]
        public static void Configure() => ConfigureAsset(SolusPath);

        static void ConfigureAsset(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError("[Souls] Not found: " + path);
                return;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;

            ModelImporterClipAnimation[] settings = importer.clipAnimations;
            if (settings == null || settings.Length == 0) settings = importer.defaultClipAnimations;
            for (int i = 0; i < settings.Length; i++)
            {
                string lower = settings[i].name.ToLowerInvariant();
                settings[i].loopTime = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run") ||
                                       lower.Contains("strafe") || lower.Contains("block");
                settings[i].keepOriginalPositionXZ = true;
                settings[i].keepOriginalOrientation = true;
            }
            importer.clipAnimations = settings;
            importer.SaveAndReimport();

            var report = new StringBuilder();
            report.AppendLine("[Souls] Rig configuration — " + path);
            report.AppendLine("  animationType : " + importer.animationType);
            report.AppendLine("  avatarSetup   : " + importer.avatarSetup);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);

            Avatar avatar = null;
            int clips = 0;
            foreach (Object asset in assets)
            {
                if (avatar == null) avatar = asset as Avatar;
                if (asset is AnimationClip) clips++;
            }

            Animator animator = prefab != null ? prefab.GetComponentInChildren<Animator>(true) : null;
            report.AppendLine("  avatar        : " + (avatar != null ? avatar.name : "NONE"));
            report.AppendLine("  animator      : " + (animator != null ? "present" : "NONE"));
            report.AppendLine("  clips         : " + clips);

            if (avatar != null && animator != null)
            {
                report.AppendLine("  human bones   : " + CountHumanBones(prefab));
            }

            report.AppendLine("  clip list     :");
            foreach (Object asset in assets)
            {
                if (!(asset is AnimationClip clip)) continue;
                report.AppendLine("    " + clip.name.PadRight(34) + " len=" + clip.length.ToString("0.00") +
                                  "s  fps=" + clip.frameRate.ToString("0") +
                                  (clip.legacy ? "  [legacy]" : string.Empty));
            }

            Debug.Log(report.ToString());
        }

        /// <summary>
        /// GetBoneTransform only answers on a bound instance, so the prefab is instantiated, probed and
        /// discarded rather than inspected as an asset.
        /// </summary>
        static string CountHumanBones(GameObject prefab)
        {
            HumanBodyBones[] important =
            {
                HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest,
                HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightFoot
            };

            GameObject instance = Object.Instantiate(prefab);
            instance.name = "RigProbe";
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (animator == null) return "no bound Animator on instance";
                if (animator.avatar == null) return "no avatar";
                if (!animator.avatar.isHuman) return "avatar is Generic — Unity could not map it to Humanoid";

                int mapped = 0;
                foreach (HumanBodyBones bone in important)
                {
                    if (animator.GetBoneTransform(bone) != null) mapped++;
                }
                return mapped + " / " + important.Length + " core humanoid bones resolved";
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
