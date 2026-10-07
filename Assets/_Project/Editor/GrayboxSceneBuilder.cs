using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Souls.AI;
using Souls.Combat;
using Souls.Core;
using Souls.Data;
using Souls.Dev;
using Souls.Player;
using Souls.Progression;

namespace Souls.EditorTools
{
    /// <summary>
    /// Generates the Phase 0 test arena end to end: geometry, player rig, one adversary, one bonfire and the
    /// attack data assets they reference. Re-running it overwrites the scene, never the tuned data assets.
    /// </summary>
    public static class GrayboxSceneBuilder
    {
        static readonly Color PlayerColor = new Color(0.35f, 0.55f, 0.85f);
        static readonly Color EnemyColor = new Color(0.85f, 0.35f, 0.3f);
        static readonly Color GroundColor = new Color(0.22f, 0.22f, 0.25f);
        static readonly Color WallColor = new Color(0.4f, 0.4f, 0.45f);
        static readonly Color BonfireColor = new Color(0.95f, 0.65f, 0.2f);

        public static void Build(string scenePath)
        {
            ProjectBootstrapper.EnsureFolder(ProjectBootstrapper.SceneFolder);
            ProjectBootstrapper.EnsureFolder(ProjectBootstrapper.AttackFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupEnvironment();

            AttackDef[] playerCombo = EnsurePlayerCombo();
            AttackDef enemyAttack = EnsureEnemyAttack();

            GameObject player = BuildPlayer(playerCombo);
            GameObject enemy = BuildEnemy(enemyAttack);
            BuildBonfire();
            BuildServices(player, enemy);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();

            Debug.Log("[Souls] Graybox written to " + scenePath +
                      "\n  Press Play. Movement is WASD/arrows, attack is LMB/J, roll is Space, guard is E, lock is Tab.");
        }

        static void SetupEnvironment()
        {
            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.intensity = 1.3f;
            light.color = new Color(1f, 0.96f, 0.9f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.35f, 0.4f, 0.5f);
            RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.1f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.16f, 0.17f, 0.2f);
            RenderSettings.fogDensity = 0.012f;

            GameObject ground = Box("Ground", Vector3.zero, new Vector3(60f, 0.5f, 60f), GroundColor, GameLayers.Ground);
            ground.isStatic = true;

            Box("Wall North", new Vector3(0f, 1.5f, 24f), new Vector3(48f, 3f, 1f), WallColor, GameLayers.Ground);
            Box("Wall South", new Vector3(0f, 1.5f, -24f), new Vector3(48f, 3f, 1f), WallColor, GameLayers.Ground);
            Box("Wall East", new Vector3(24f, 1.5f, 0f), new Vector3(1f, 3f, 48f), WallColor, GameLayers.Ground);
            Box("Wall West", new Vector3(-24f, 1.5f, 0f), new Vector3(1f, 3f, 48f), WallColor, GameLayers.Ground);

            // Deliberate spring-arm test geometry: the camera must shorten instead of clipping through.
            Box("Pillar A", new Vector3(6f, 2f, 6f), new Vector3(1.2f, 4f, 1.2f), WallColor, GameLayers.CameraBlock);
            Box("Pillar B", new Vector3(-7f, 2f, 4f), new Vector3(1.2f, 4f, 1.2f), WallColor, GameLayers.CameraBlock);
            Box("Pillar C", new Vector3(2f, 2f, -8f), new Vector3(1.2f, 4f, 1.2f), WallColor, GameLayers.CameraBlock);
            Box("Step", new Vector3(-4f, 0.4f, -3f), new Vector3(6f, 0.8f, 3f), WallColor, GameLayers.Ground);
        }

        static GameObject BuildPlayer(AttackDef[] combo)
        {
            var root = new GameObject("Player");
            root.layer = GameLayers.Player;
            root.tag = "Player";
            root.transform.position = new Vector3(0f, 1f, -6f);

            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.03f;

            GameObject body = Box("Body", Vector3.zero, new Vector3(0.7f, 1.8f, 0.7f), PlayerColor, GameLayers.Player);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            var socket = new GameObject("WeaponSocket");
            socket.transform.SetParent(root.transform, false);
            socket.transform.localPosition = new Vector3(0.35f, 1.05f, 0.35f);

            root.AddComponent<CombatCharacter>();
            HealthComponent health = root.AddComponent<HealthComponent>();
            SerializedField.Set(health, "maxHealth", 220f);
            SerializedField.Set(health, "maxPoise", 120f);
            root.AddComponent<StaminaComponent>();
            HitboxSweeper sweeper = root.AddComponent<HitboxSweeper>();
            SerializedField.Set(sweeper, "socket", socket.transform);

            LockOnController lockOn = root.AddComponent<LockOnController>();
            SoulsCameraController cameraRig = BuildCamera(root.transform);

            PlayerCombat combat = root.AddComponent<PlayerCombat>();
            SerializedField.Set(combat, "combo", combo);
            SerializedField.Set(combat, "cameraRig", cameraRig);
            SerializedField.Set(combat, "lockOn", lockOn);
            root.AddComponent<PlayerDeathFlow>();

            return root;
        }

        static SoulsCameraController BuildCamera(Transform follow)
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
            // URP adds this itself when the scene is opened; writing it here keeps a generated scene
            // byte-identical to an opened one instead of dirtying the file on first load.
            cameraGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            SoulsCameraController rig = cameraGo.AddComponent<SoulsCameraController>();
            SerializedField.Set(rig, "follow", follow);
            return rig;
        }

        static GameObject BuildEnemy(AttackDef attack)
        {
            var root = new GameObject("Dummy Enemy");
            root.layer = GameLayers.Enemy;
            root.tag = "Enemy";
            root.transform.position = new Vector3(0f, 1f, 5f);

            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.35f;

            GameObject body = Box("Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 1.8f, 0.7f), EnemyColor, GameLayers.Enemy);
            body.transform.SetParent(root.transform, false);

            GameObject socketGo = new GameObject("WeaponSocket");
            socketGo.transform.SetParent(root.transform, false);
            socketGo.transform.localPosition = new Vector3(0.3f, 1.1f, 0.4f);

            HealthComponent health = root.AddComponent<HealthComponent>();
            SerializedField.Set(health, "maxHealth", 180f);
            root.AddComponent<StaminaComponent>();
            HitboxSweeper sweeper = root.AddComponent<HitboxSweeper>();
            SerializedField.Set(sweeper, "socket", socketGo.transform);

            BuildHurtbox(root, "Hurtbox Torso", new Vector3(0f, 1.05f, 0f), new Vector3(0.75f, 1.1f, 0.6f));
            BuildHurtbox(root, "Hurtbox Head", new Vector3(0f, 1.75f, 0f), new Vector3(0.45f, 0.45f, 0.45f));

            DummyEnemyController ai = root.AddComponent<DummyEnemyController>();
            SerializedField.Set(ai, "attack", attack);
            SerializedField.Set(ai, "respawnId", "graybox_dummy");
            return root;
        }

        static void BuildHurtbox(GameObject parent, string name, Vector3 localPosition, Vector3 size)
        {
            var hurtGo = new GameObject(name);
            hurtGo.transform.SetParent(parent.transform, false);
            hurtGo.transform.localPosition = localPosition;
            hurtGo.layer = GameLayers.Hurtbox;

            var box = hurtGo.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            hurtGo.AddComponent<Hurtbox>();
        }

        static void BuildBonfire()
        {
            var root = new GameObject("Bonfire");
            root.layer = GameLayers.Interactable;
            root.tag = "Bonfire";
            root.transform.position = new Vector3(-6f, 0.75f, -8f);

            Box("Visual", Vector3.zero, new Vector3(1.4f, 1.5f, 1.4f), BonfireColor, GameLayers.Interactable)
                .transform.SetParent(root.transform, false);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3f, 3f, 3f);
            trigger.center = new Vector3(0f, 0.5f, 0f);
            root.AddComponent<Bonfire>();
        }

        static void BuildServices(GameObject player, GameObject enemy)
        {
            var managers = new GameObject("[Game Services]");
            managers.AddComponent<WorldStateManager>();

            var hud = new GameObject("Debug Combat HUD");
            DebugCombatHud hudComponent = hud.AddComponent<DebugCombatHud>();
            SerializedField.Set(hudComponent, "player", player.GetComponent<PlayerCombat>());
            SerializedField.Set(hudComponent, "enemy", enemy.GetComponent<DummyEnemyController>());
        }

        static GameObject Box(string name, Vector3 position, Vector3 size, Color color, int layer)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = size;
            go.layer = layer;
            Material material = ProjectBootstrapper.EnsureMaterial(MaterialName(color), color);
            if (material != null) go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Graybox palette is tiny and shared: one material per colour instead of one per prop.</summary>
        static string MaterialName(Color color)
        {
            if (color == PlayerColor) return "Graybox_Player";
            if (color == EnemyColor) return "Graybox_Enemy";
            if (color == GroundColor) return "Graybox_Ground";
            if (color == WallColor) return "Graybox_Wall";
            if (color == BonfireColor) return "Graybox_Bonfire";
            return "Graybox_Default";
        }

        static AttackDef[] EnsurePlayerCombo()
        {
            return new[]
            {
                EnsureAttack("Attack_Slash_01", 26f, 0.72f, 0.42f, 18f, 0.30f, 0.46f),
                EnsureAttack("Attack_Slash_02", 24f, 0.68f, 0.40f, 18f, 0.28f, 0.44f),
                EnsureAttack("Attack_Slam_03", 42f, 0.95f, 0.58f, 26f, 0.40f, 0.56f)
            };
        }

        static AttackDef EnsureEnemyAttack() =>
            EnsureAttack("Attack_Enemy_HorizontalSwing", 22f, 1.35f, 0.86f, 0f, 0.58f, 0.72f);

        /// <summary>Creates the asset on first run; later runs load it back so tuning survives regeneration.</summary>
        static AttackDef EnsureAttack(string id, float damage, float duration, float cancelFrom, float staminaCost,
                                      float windowStart, float windowEnd)
        {
            string path = ProjectBootstrapper.AttackFolder + "/" + id + ".asset";
            AttackDef existing = AssetDatabase.LoadAssetAtPath<AttackDef>(path);
            if (existing != null) return existing;

            var def = ScriptableObject.CreateInstance<AttackDef>();
            SerializedField.Set(def, "id", id);
            SerializedField.Set(def, "animatorStateName", id);
            SerializedField.Set(def, "totalDurationSeconds", duration);
            SerializedField.Set(def, "cancelFromNormalized", cancelFrom);
            SerializedField.Set(def, "staminaCost", staminaCost);

            var window = new HitWindow
            {
                label = "swing",
                startNormalized = windowStart,
                endNormalized = windowEnd,
                damage = damage,
                poiseDamage = 22f,
                staminaDamage = 18f,
                category = AttackCategory.Light
            };
            window.volume.offset = new Vector3(0.2f, 0f, 1.05f);
            window.volume.halfExtents = new Vector3(0.35f, 0.45f, 0.85f);
            window.volume.shape = HitboxVolume.VolumeShape.Box;

            SerializedField.Set(def, "windows", new[] { window });
            AssetDatabase.CreateAsset(def, path);
            return def;
        }
    }
}
