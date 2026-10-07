using System.Collections.Generic;
using UnityEngine;

namespace Souls.Combat
{
    /// <summary>
    /// Per-swing bookkeeping: one target may only be damaged once per attack unless the attack
    /// is explicitly multi-hit. Kept free of MonoBehaviour so it can be unit tested.
    /// </summary>
    public sealed class HitRegistration
    {
        readonly HashSet<int> registered = new HashSet<int>();

        public int Count => registered.Count;

        public bool TryRegister(Collider collider, string windowLabel)
        {
            if (collider == null) return false;
            return registered.Add(BuildKey(collider.GetInstanceID(), windowLabel));
        }

        public void Reset() => registered.Clear();

        static int BuildKey(int colliderId, string windowLabel)
        {
            unchecked
            {
                int hash = colliderId;
                if (!string.IsNullOrEmpty(windowLabel))
                {
                    for (int i = 0; i < windowLabel.Length; i++)
                    {
                        hash = hash * 31 + windowLabel[i];
                    }
                }
                return hash;
            }
        }
    }
}
