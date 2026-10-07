using System.Collections;
using Souls.Combat;
using Souls.Player;
using UnityEngine;

namespace Souls.Progression
{
    /// <summary>Death → pause → respawn at the last bonfire. Essence recovery at the bloodstain is Phase 1.</summary>
    [RequireComponent(typeof(PlayerCombat))]
    public sealed class PlayerDeathFlow : MonoBehaviour
    {
        [SerializeField] float respawnDelay = 1.8f;

        PlayerCombat combat;
        CombatCharacter character;
        Vector3 spawnPoint;

        public bool IsDead { get; private set; }

        void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            character = GetComponent<CombatCharacter>();
            spawnPoint = transform.position;
            combat.Died += OnDied;
        }

        void OnDied()
        {
            IsDead = true;
            StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            yield return new WaitForSecondsRealtime(respawnDelay);

            Bonfire checkpoint = WorldStateManager.Instance != null ? WorldStateManager.Instance.Checkpoint : null;
            character.Teleport(checkpoint != null ? checkpoint.RespawnPoint : spawnPoint);
            combat.Respawn(character.transform.position);
            IsDead = false;
        }
    }
}
