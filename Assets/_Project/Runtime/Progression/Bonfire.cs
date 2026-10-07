using Souls.Combat;
using Souls.Core;
using UnityEngine;

namespace Souls.Progression
{
    /// <summary>Checkpoint: heals, refills, resets respawnables and becomes the respawn point.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Bonfire : MonoBehaviour, IInteractable
    {
        [SerializeField] string bonfireId;
        [SerializeField] float respawnRadius = 1.5f;

        public string BonfireId => string.IsNullOrEmpty(bonfireId) ? name : bonfireId;
        public bool IsLit { get; private set; }
        public Vector3 RespawnPoint => transform.position + transform.forward * respawnRadius;
        public string Prompt => IsLit ? "Rest" : "Kindle";

        public bool CanInteract(CombatCharacter by) => by != null && by.Health.IsAlive;

        public void Light() => IsLit = true;

        public void Interact(CombatCharacter by) => WorldStateManager.Instance?.RestAt(this, by);

        void Awake()
        {
            gameObject.layer = GameLayers.Interactable;
            WorldStateManager.Instance?.Register(this);
        }
    }
}
