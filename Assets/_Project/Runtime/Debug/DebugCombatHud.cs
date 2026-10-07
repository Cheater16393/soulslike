using Souls.AI;
using Souls.Combat;
using Souls.Core;
using Souls.Player;
using UnityEngine;

namespace Souls.Dev
{
    /// <summary>
    /// OnGUI telemetry for the graybox phase: the numbers here are the acceptance criteria for combat feel,
    /// and OnGUI avoids depending on a UI package that is not in the project yet.
    /// </summary>
    public sealed class DebugCombatHud : MonoBehaviour
    {
        [SerializeField] PlayerCombat player;
        [SerializeField] DummyEnemyController enemy;

        CombatCharacter playerCharacter;
        HitboxSweeper playerSweeper;
        GUIStyle labelStyle;
        GUIStyle barStyle;

        void Awake()
        {
            playerCharacter = player != null ? player.GetComponent<CombatCharacter>() : null;
            playerSweeper = player != null ? player.GetComponent<HitboxSweeper>() : null;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9)) ToggleEnemy();
        }

        void ToggleEnemy()
        {
            if (enemy == null) return;
            if (enemy.IsAlive) enemy.ApplyStagger(0.01f);
            else enemy.Respawn();
        }

        void OnGUI()
        {
            EnsureStyles();
            GUILayout.BeginArea(new Rect(Mathf.Max(0f, Screen.width - 396f), 16f, 380f, 340f));

            GUILayout.Label("Souls graybox — combat telemetry", labelStyle);
            Bar("HP", playerCharacter != null ? playerCharacter.Health.HealthPercent : 0f,
                playerCharacter != null ? playerCharacter.Health.Current : 0f, playerCharacter != null ? playerCharacter.Health.MaxHealth : 0f);
            Bar("Stamina", playerCharacter != null ? playerCharacter.Stamina.Percent : 0f,
                playerCharacter != null ? playerCharacter.Stamina.Current : 0f, playerCharacter != null ? playerCharacter.Stamina.Max : 0f);
            Bar("Poise", playerCharacter != null ? playerCharacter.Health.PoisePercent : 0f,
                playerCharacter != null ? playerCharacter.Health.Poise : 0f, playerCharacter != null ? playerCharacter.Health.MaxPoise : 0f);

            GUILayout.Label("state: " + player.CurrentState, labelStyle);
            GUILayout.Label("invulnerable: " + (playerCharacter != null && playerCharacter.IsInvulnerable), labelStyle);
            GUILayout.Label("lock-on: " + (player.IsLockedOn ? "yes" : "no"), labelStyle);
            GUILayout.Label("hits this swing: " + (playerSweeper != null ? playerSweeper.HitsThisAttack : 0), labelStyle);
            GUILayout.Label("logic: " + Time.fixedDeltaTime.ToString("0.0000") + " s  (" + Mathf.RoundToInt(1f / Time.fixedDeltaTime) + " Hz)", labelStyle);
            GUILayout.Label("render: " + Mathf.RoundToInt(1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f)) + " fps", labelStyle);

            if (enemy != null)
            {
                GUILayout.Label("enemy: " + enemy.CurrentState + "  hp " +
                                Mathf.RoundToInt(enemy.GetComponent<CombatCharacter>().Health.Current), labelStyle);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label("WASD/stick move · Shift run · RMB/LMB attack · Space roll · E guard · L parry · Tab lock · F interact · R rest · F9 reset enemy", labelStyle);
            GUILayout.EndArea();
        }

        void Bar(string name, float percent, float current, float max)
        {
            GUILayout.Label(name + "  " + Mathf.RoundToInt(current) + " / " + Mathf.RoundToInt(max), labelStyle);
            Rect rect = GUILayoutUtility.GetRect(320f, 12f);
            GUI.Box(rect, GUIContent.none, barStyle);
            Rect fill = new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(percent), rect.height);
            GUI.Box(fill, GUIContent.none, barStyle);
        }

        void EnsureStyles()
        {
            if (labelStyle != null) return;
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            labelStyle.normal.textColor = Color.white;
            barStyle = new GUIStyle(GUI.skin.box);
        }
    }
}
