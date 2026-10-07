using System;
using System.Collections.Generic;
using Souls.Combat;
using UnityEngine;

namespace Souls.Progression
{
    /// <summary>
    /// Owns world state: which respawnables are permanently dead, which bonfire is the checkpoint, and what
    /// a rest actually resets. Built before content so that "kill order matters" cases never need a refactor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldStateManager : MonoBehaviour
    {
        public static WorldStateManager Instance { get; private set; }

        readonly List<IRespawnable> respawnables = new List<IRespawnable>();
        readonly HashSet<string> permanentlyDead = new HashSet<string>();
        readonly List<Bonfire> bonfires = new List<Bonfire>();

        public event Action<Bonfire> Rested;

        public Bonfire Checkpoint { get; private set; }
        public int Essence { get; private set; }
        public IReadOnlyCollection<string> PermanentlyDead => permanentlyDead;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void Register(IRespawnable entity)
        {
            if (entity == null || respawnables.Contains(entity)) return;
            respawnables.Add(entity);
            if (permanentlyDead.Contains(entity.RespawnId)) entity.Respawn();
        }

        public void Register(Bonfire bonfire)
        {
            if (bonfire == null || bonfires.Contains(bonfire)) return;
            bonfires.Add(bonfire);
        }

        public void MarkPermanentlyDead(string id)
        {
            if (!string.IsNullOrEmpty(id)) permanentlyDead.Add(id);
        }

        public void AddEssence(int amount) => Essence = Mathf.Max(0, Essence + amount);

        public void RestAt(Bonfire bonfire, CombatCharacter character)
        {
            if (bonfire == null) return;
            Checkpoint = bonfire;
            bonfire.Light();

            for (int i = 0; i < respawnables.Count; i++)
            {
                IRespawnable entity = respawnables[i];
                if (entity.IsAlive || permanentlyDead.Contains(entity.RespawnId)) continue;
                entity.Respawn();
            }

            if (character != null)
            {
                character.Health.Revive();
                character.Stamina.Refill();
            }

            Rested?.Invoke(bonfire);
            SaveSystem.Save(Capture(character));
        }

        public void RestAtNearestBonfire(CombatCharacter character)
        {
            Bonfire nearest = null;
            float best = float.MaxValue;
            for (int i = 0; i < bonfires.Count; i++)
            {
                if (bonfires[i] == null) continue;
                float sqr = (bonfires[i].transform.position - character.transform.position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    nearest = bonfires[i];
                }
            }
            if (nearest != null && best <= 36f) RestAt(nearest, character);
        }

        public SaveGame Capture(CombatCharacter character)
        {
            return new SaveGame
            {
                playerPosition = character != null ? character.transform.position : Vector3.zero,
                checkpointId = Checkpoint != null ? Checkpoint.BonfireId : string.Empty,
                essence = Essence,
                permanentlyDead = new List<string>(permanentlyDead)
            };
        }

        public void Apply(SaveGame save)
        {
            if (save == null) return;
            Essence = save.essence;
            permanentlyDead.Clear();
            if (save.permanentlyDead != null)
            {
                for (int i = 0; i < save.permanentlyDead.Count; i++) permanentlyDead.Add(save.permanentlyDead[i]);
            }
        }
    }
}
