using System.Collections.Generic;
using System.Text;
using UnityEditor.Animations;
using UnityEditor;
using UnityEngine;
using Souls.Combat;
using Souls.Data;

namespace Souls.EditorTools
{
    /// <summary>
    /// Builds the soldier Animator Controller from the imported sword pack and points the AttackDef assets at
    /// it. Locomotion is a 1D blend tree driven by commanded speed; every combat state is a plain state that
    /// the C# state machine crossfades into, so animation never decides gameplay timing.
    /// </summary>
    public static class AnimatorControllerBuilder
    {
        const string ClipFolder = "Assets/_Project/Art/Animations/Mixamo";
        const string ControllerPath = "Assets/_Project/Data/Animation/Soldier.controller";

        static readonly Dictionary<string, AnimationClip> clipCache = new Dictionary<string, AnimationClip>();

        struct AttackTuning
        {
            public string AssetName;
            public string StateName;
            public float Duration;
            public float CancelFrom;
            public float WindowFrom;
            public float WindowTo;
            public float Damage;

            public AttackTuning(string asset, string state, float duration, float cancelFrom,
                               float windowFrom, float windowTo, float damage)
            {
                AssetName = asset; StateName = state; Duration = duration; CancelFrom = cancelFrom;
                WindowFrom = windowFrom; WindowTo = windowTo; Damage = damage;
            }
        }

        /// <summary>
        /// Damage ladder: the player's own swings, then adversaries from weakest to strongest. Keeping the
        /// numbers in one table means "the skeleton must hit harder than the yard knight" is checkable rather
        /// than remembered.
        /// </summary>
        static readonly AttackTuning[] Attacks =
        {
            new AttackTuning("Attack_Slash_01", "Attack_1", 1.50f, 0.62f, 0.30f, 0.42f, 26f),
            new AttackTuning("Attack_Slash_02", "Attack_2", 1.37f, 0.60f, 0.32f, 0.44f, 24f),
            new AttackTuning("Attack_Slam_03", "Attack_3", 1.00f, 0.68f, 0.42f, 0.56f, 42f),
            new AttackTuning("Attack_Enemy_HorizontalSwing", "Enemy_Swing", 1.57f, 0.92f, 0.58f, 0.70f, 22f),
            new AttackTuning("Attack_Skeleton_Swing", "Skeleton_Swing", 1.73f, 0.90f, 0.52f, 0.66f, 34f)
        };

        [MenuItem("Souls/7. Build Soldier Animator")]
        public static void Build()
        {
            ProjectBootstrapper.EnsureFolder("Assets/_Project/Data/Animation");
            clipCache.Clear();
            if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(AnimatorPlayback.SpeedParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimatorPlayback.SpeedXParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimatorPlayback.SpeedZParameter, AnimatorControllerParameterType.Float);
            var machine = controller.layers[0].stateMachine;

            var log = new StringBuilder();

            var locomotion = machine.AddState(AnimatorPlayback.Locomotion);
            locomotion.motion = BuildLocomotionTree(controller);
            machine.defaultState = locomotion;
            log.AppendLine("  Locomotion: idle 0 / walk " + WalkThreshold + " / run " + RunThreshold);

            void Add(string stateName, string clipName)
            {
                AnimationClip clip = Clip(clipName);
                if (clip == null)
                {
                    log.AppendLine("  " + stateName.PadRight(14) + " -> MISSING CLIP " + clipName);
                    return;
                }

                var state = machine.AddState(stateName);
                state.motion = clip;
                log.AppendLine("  " + stateName.PadRight(14) + " -> " + clipName +
                               " (" + clip.length.ToString("0.00") + "s)");
            }

            Add("Attack_1", "slash");
            Add("Attack_2", "slash_5");
            Add("Attack_3", "attack_4");
            Add("Enemy_Swing", "slash_3");
            Add("Skeleton_Swing", "attack_3");
            Add(AnimatorPlayback.Guard, "block_idle");
            Add(AnimatorPlayback.Roll, "sprinting_forward_roll");
            Add(AnimatorPlayback.Impact, "impact");
            Add(AnimatorPlayback.Death, "death");

            AssetDatabase.SaveAssets();
            RetuneAttacks(log);
            Debug.Log("[Souls] Soldier controller built at " + ControllerPath + "\n" + log);
        }

        static float WalkThreshold => Souls.Core.LocomotionTuning.WalkSpeed;
        static float RunThreshold => Souls.Core.LocomotionTuning.RunSpeed;

        static Motion BuildLocomotionTree(AnimatorController controller)
        {
            var children = new List<ChildMotion>();

            // Local space: +Z forward, +X right. The pack ships four strafe clips whose left/right order is
            // not recorded anywhere in the file names, so the two pairs below are an assumption to confirm
            // on screen; swapping strafe_2/strafe_3 and strafe/strafe_4 fixes it if they read inverted.
            Append(children, "idle", 0f, 0f);
            Append(children, "walk", 0f, WalkThreshold);
            Append(children, "walk_2", 0f, -WalkThreshold);
            Append(children, "strafe_2", -WalkThreshold, 0f);
            Append(children, "strafe_3", WalkThreshold, 0f);
            Append(children, "run", 0f, RunThreshold);
            Append(children, "run_2", 0f, -RunThreshold);
            Append(children, "strafe_4", -RunThreshold, 0f);
            Append(children, "strafe", RunThreshold, 0f);

            var tree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = AnimatorPlayback.SpeedXParameter,
                blendParameterY = AnimatorPlayback.SpeedZParameter,
                useAutomaticThresholds = false,
                children = children.ToArray()
            };

            AssetDatabase.AddObjectToAsset(tree, controller);
            return tree;
        }

        static void Append(List<ChildMotion> children, string clipName, float x, float z)
        {
            AnimationClip clip = Clip(clipName);
            if (clip == null)
            {
                Debug.LogWarning("[Souls] Locomotion clip missing: " + clipName);
                return;
            }
            children.Add(new ChildMotion { motion = clip, position = new Vector2(x, z), threshold = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)), timeScale = 1f });
        }

        static void RetuneAttacks(StringBuilder log)
        {
            foreach (AttackTuning tuning in Attacks)
            {
                string path = ProjectBootstrapper.AttackFolder + "/" + tuning.AssetName + ".asset";
                AttackDef def = AssetDatabase.LoadAssetAtPath<AttackDef>(path)
                                ?? SceneContent.EnsureAttackAsset(tuning.AssetName);
                if (def == null)
                {
                    log.AppendLine("  attack asset missing: " + tuning.AssetName);
                    continue;
                }

                SerializedField.Set(def, "animatorStateName", tuning.StateName);
                SerializedField.Set(def, "totalDurationSeconds", tuning.Duration);
                SerializedField.Set(def, "cancelFromNormalized", tuning.CancelFrom);

                HitWindow[] windows = def.Windows;
                if (windows.Length > 0)
                {
                    windows[0].startNormalized = tuning.WindowFrom;
                    windows[0].endNormalized = tuning.WindowTo;
                    windows[0].damage = tuning.Damage;
                }

                EditorUtility.SetDirty(def);
                log.AppendLine("  " + tuning.AssetName.PadRight(30) + " -> " + tuning.StateName +
                               " dur=" + tuning.Duration.ToString("0.00") +
                               " window=" + tuning.WindowFrom.ToString("0.00") + "-" + tuning.WindowTo.ToString("0.00"));
            }
        }

        internal static AnimationClip Clip(string clipName)
        {
            if (clipCache.TryGetValue(clipName, out AnimationClip cached)) return cached;

            AnimationClip found = null;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ClipFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    var candidate = asset as AnimationClip;
                    if (candidate != null && candidate.name == clipName)
                    {
                        found = candidate;
                        break;
                    }
                }
                if (found != null) break;
            }

            clipCache[clipName] = found;
            return found;
        }
    }
}
