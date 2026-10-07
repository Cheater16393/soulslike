using System;
using System.Collections.Generic;
using Souls.Core;
using UnityEngine;

namespace Souls.Data
{
    [Serializable]
    public sealed class HitboxVolume
    {
        public enum VolumeShape { Box, Sphere }

        public VolumeShape shape = VolumeShape.Box;
        /// <summary>Offset from the weapon socket (or the character root when no socket is assigned).</summary>
        public Vector3 offset = new Vector3(0f, 0.9f, 0.9f);
        public Vector3 halfExtents = new Vector3(0.35f, 0.35f, 0.75f);
        public float radius = 0.5f;
        public bool rotateWithSocket = true;

        public Vector3 WorldCenter(Transform socket) =>
            socket.TransformPoint(offset);

        public Quaternion WorldRotation(Transform socket) =>
            rotateWithSocket ? socket.rotation : Quaternion.identity;
    }

    /// <summary>
    /// A time slice inside an attack during which the volume is live. Times are normalized (0..1)
    /// against the driving animation state, which keeps windows correct at any frame rate.
    /// </summary>
    [Serializable]
    public sealed class HitWindow
    {
        public string label = "swing";
        [Range(0f, 1f)] public float startNormalized = 0.3f;
        [Range(0f, 1f)] public float endNormalized = 0.45f;
        public HitboxVolume volume = new HitboxVolume();
        public float damage = 25f;
        public float poiseDamage = 20f;
        public float staminaDamage = 15f;
        public AttackCategory category = AttackCategory.Light;

        public bool IsValid => endNormalized > startNormalized;

        public bool Contains(float t) => t >= startNormalized && t < endNormalized;
    }

    [CreateAssetMenu(menuName = "Souls/Combat/Attack Definition", fileName = "Attack_")]
    public sealed class AttackDef : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string animatorStateName = "Attack";
        [SerializeField] float staminaCost = 20f;
        [SerializeField] float totalDurationSeconds = 0.9f;
        [SerializeField] float cancelFromNormalized = 0.55f;
        [SerializeField] HitWindow[] windows = { new HitWindow() };

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string AnimatorStateName => animatorStateName;
        public float StaminaCost => staminaCost;
        public float TotalDurationSeconds => Mathf.Max(0.05f, totalDurationSeconds);
        public float CancelFromNormalized => cancelFromNormalized;
        public HitWindow[] Windows => windows;

        /// <summary>Momentum cancel: the attack only releases the player after its recovery starts.</summary>
        public bool AllowsCancelAt(float t, CombatAction action) =>
            action != CombatAction.None && t >= cancelFromNormalized;

        public static bool TryGetActiveWindows(AttackDef def, float t, List<HitWindow> buffer)
        {
            buffer.Clear();
            if (def == null || def.windows == null) return false;
            for (int i = 0; i < def.windows.Length; i++)
            {
                var w = def.windows[i];
                if (w != null && w.Contains(t)) buffer.Add(w);
            }
            return buffer.Count > 0;
        }

        void OnValidate()
        {
            if (windows == null || windows.Length == 0)
            {
                windows = new[] { new HitWindow() };
            }
            for (int i = 0; i < windows.Length; i++)
            {
                if (windows[i] == null) windows[i] = new HitWindow();
                if (windows[i].endNormalized <= windows[i].startNormalized)
                {
                    windows[i].endNormalized = Mathf.Min(1f, windows[i].startNormalized + 0.05f);
                }
            }
        }
    }
}
