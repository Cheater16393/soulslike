using Souls.AI;
using Souls.Combat;
using Souls.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Souls.UI
{
    /// <summary>
    /// Dark Souls style corner HUD: vitals top-left, currency bottom-right, adversary bar top-centre only
    /// while engaged, and the death banner. It reads the live components every frame instead of mirroring
    /// state through events, so it can never disagree with the simulation.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    [DisallowMultipleComponent]
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] CombatCharacter player;
        [SerializeField] PlayerDeathFlow playerDeath;
        [SerializeField] DummyEnemyController adversary;

        [SerializeField] BarFill healthFill;
        [SerializeField] BarFill staminaFill;
        [SerializeField] BarFill poiseFill;
        [SerializeField] Text essenceText;
        [SerializeField] GameObject enemyRoot;
        [SerializeField] BarFill enemyFill;
        [SerializeField] Text enemyName;
        [SerializeField] GameObject deathBanner;

        void Awake()
        {
            if (adversary == null) adversary = FindFirstObjectByType<DummyEnemyController>();
        }

        void Update()
        {
            if (player == null) return;

            healthFill.SetPercent(player.Health.HealthPercent);
            staminaFill.SetPercent(player.Stamina.Percent);
            poiseFill.SetPercent(player.Health.PoisePercent);

            if (essenceText != null && WorldStateManager.Instance != null)
            {
                essenceText.text = WorldStateManager.Instance.Essence.ToString("N0");
            }

            UpdateEnemyBar();

            if (deathBanner != null && playerDeath != null) deathBanner.SetActive(playerDeath.IsDead);
        }

        void UpdateEnemyBar()
        {
            bool show = adversary != null && adversary.IsAlive && adversary.IsEngaged;
            if (enemyRoot != null && enemyRoot.activeSelf != show) enemyRoot.SetActive(show);
            if (!show) return;

            HealthComponent health = adversary.GetComponent<HealthComponent>();
            enemyFill.SetPercent(health.HealthPercent);
            if (enemyName != null) enemyName.text = adversary.name;
        }
    }
}
