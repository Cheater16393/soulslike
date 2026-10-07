using UnityEngine;

namespace Souls.Combat
{
    /// <summary>
    /// A trigger collider that follows a bone or a proxy volume. Hurtboxes live on their own layer so
    /// hit queries never touch world collision.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] HealthComponent target;
        [SerializeField] string groupOverride;

        public HealthComponent Target => target != null ? target : (target = GetComponentInParent<HealthComponent>());
        public string Group => !string.IsNullOrEmpty(groupOverride) ? groupOverride : name;

        void Awake()
        {
            var c = GetComponent<Collider>();
            c.isTrigger = true;
            if (gameObject.layer != Souls.Core.GameLayers.Hurtbox)
            {
                gameObject.layer = Souls.Core.GameLayers.Hurtbox;
            }
        }
    }
}
