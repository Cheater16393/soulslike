using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Souls.AI;
using Souls.Combat;
using Souls.Core;
using Souls.Data;
using Souls.Dev;
using Souls.Player;
using Souls.Progression;
using Souls.UI;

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
            BuildHud(player, enemy);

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
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.96f, 0.9f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.55f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.31f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.14f, 0.16f);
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
            controller.height = 1.9f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.95f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.03f;

            MountModel(root, "Body", GameLayers.Player);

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
            controller.height = 1.9f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.95f, 0f);
            controller.stepOffset = 0.35f;

            MountModel(root, "Body", GameLayers.Enemy, AdversaryModelPath,
                ProjectBootstrapper.EnsureMaterial("Graybox_Enemy", EnemyColor));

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

        static readonly Color BarBackground = new Color(0.05f, 0.05f, 0.07f, 0.72f);
        static readonly Color HealthColor = new Color(0.72f, 0.11f, 0.11f);
        static readonly Color StaminaColor = new Color(0.16f, 0.55f, 0.24f);
        static readonly Color PoiseColor = new Color(0.22f, 0.42f, 0.72f);
        static readonly Color TextColor = new Color(0.92f, 0.9f, 0.85f);

        /// <summary>
        /// DS3 corner layout: vitals top-left, souls bottom-right, adversary bar top-centre, death banner
        /// centre. Built from legacy uGUI so a generated scene needs no font or sprite assets to render.
        /// </summary>
        static void BuildHud(GameObject player, GameObject enemy)
        {
            var canvasGo = new GameObject("Combat HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Transform canvasRoot = canvasGo.transform;
            BarFill health = Bar(canvasRoot, "Health Bar", new Vector2(26f, -26f), new Vector2(440f, 22f), HealthColor);
            BarFill poise = Bar(canvasRoot, "Poise Bar", new Vector2(26f, -52f), new Vector2(310f, 9f), PoiseColor);
            BarFill stamina = Bar(canvasRoot, "Stamina Bar", new Vector2(26f, -65f), new Vector2(310f, 16f), StaminaColor);

            Text essence = Label(canvasRoot, "Essence", new Vector2(1f, 0f), new Vector2(1f, 0f),
                                 new Vector2(-30f, 30f), new Vector2(300f, 42f), "0", 30, TextAnchor.MiddleRight, TextColor);

            RectTransform enemyGroup = Corner("Adversary", canvasRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                             new Vector2(0f, -34f), new Vector2(760f, 46f));
            Text enemyName = Label(enemyGroup, "Name", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                   new Vector2(0f, -2f), new Vector2(760f, 24f), string.Empty, 17,
                                   TextAnchor.MiddleCenter, TextColor);
            BarFill enemyFill = Bar(enemyGroup, "Health", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                    new Vector2(0f, -44f), new Vector2(760f, 16f), HealthColor);

            Text death = Label(canvasRoot, "Death Banner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                               new Vector2(0f, -40f), new Vector2(900f, 100f), "YOU DIED", 64,
                               TextAnchor.MiddleCenter, new Color(0.82f, 0.09f, 0.07f));

            CombatHud hud = canvasGo.AddComponent<CombatHud>();
            SerializedField.Set(hud, "player", player.GetComponent<CombatCharacter>());
            SerializedField.Set(hud, "playerDeath", player.GetComponent<PlayerDeathFlow>());
            SerializedField.Set(hud, "adversary", enemy.GetComponent<DummyEnemyController>());
            SerializedField.Set(hud, "healthFill", health);
            SerializedField.Set(hud, "poiseFill", poise);
            SerializedField.Set(hud, "staminaFill", stamina);
            SerializedField.Set(hud, "essenceText", essence);
            SerializedField.Set(hud, "enemyRoot", enemyGroup.gameObject);
            SerializedField.Set(hud, "enemyFill", enemyFill);
            SerializedField.Set(hud, "enemyName", enemyName);
            SerializedField.Set(hud, "deathBanner", death.gameObject);
        }

        static RectTransform Corner(string name, Transform parent, Vector2 anchor, Vector2 pivot,
                                    Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static BarFill Bar(Transform parent, string name, Vector2 position, Vector2 size, Color fill) =>
            Bar(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size, fill);

        static BarFill Bar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position,
                           Vector2 size, Color fill)
        {
            RectTransform background = Corner(name, parent, anchor, pivot, position, size);
            Solid(background, BarBackground);

            RectTransform fillRect = Corner(name + " Fill", background, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                                           Vector2.zero, new Vector2(size.x, size.y - 4f));
            Solid(fillRect, fill);
            return fillRect.gameObject.AddComponent<BarFill>();
        }

        static void Solid(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        static Text Label(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position,
                          Vector2 size, string content, int fontSize, TextAnchor alignment, Color color)
        {
            RectTransform rect = Corner(name, parent, anchor, pivot, position, size);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = HudFont();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.text = content;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Font cachedFont;

        static Font HudFont()
        {
            if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cachedFont;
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

        const string SolusModelPath = "Assets/_Project/Art/Characters/SolusKnight/Solus_The_Knight.fbx";
        const string AdversaryModelPath = "Assets/_Project/Art/Animations/Mixamo/X Bot.fbx";
        const string SoldierControllerPath = "Assets/_Project/Data/Animation/Soldier.controller";

        /// <summary>
        /// Mounts the Humanoid character under a logic root and hands it the generated controller. The model
        /// never carries collision: hurtboxes and the character controller live on the root.
        /// </summary>
        static void MountModel(GameObject root, string name, int layer,
                               string modelPath = SolusModelPath, Material tint = null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefab == null)
            {
                Debug.LogError("[Souls] Character model missing: " + modelPath);
                return;
            }

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = name;
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            SetLayerRecursive(model, layer);

            GroundModel(model, root);

            if (tint != null)
            {
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterial = tint;
                }
            }

            Animator animator = model.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                Debug.LogError("[Souls] " + modelPath + " has no Animator — it is not imported as Humanoid.");
                return;
            }

            animator.runtimeAnimatorController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SoldierControllerPath);
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }

        /// <summary>
        /// Tripo/Sketchfab exports rarely have their pivot at the feet, so the mesh is measured and shifted
        /// until its lowest point sits on the logic root. Without this the character visibly hovers.
        /// </summary>
        static void GroundModel(GameObject model, GameObject root)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogWarning("[Souls] " + root.name + " model has no renderer to measure.");
                return;
            }

            Bounds combined = renderers[0].bounds;
            foreach (Renderer renderer in renderers) combined.Encapsulate(renderer.bounds);

            Vector3 rootPosition = root.transform.position;
            model.transform.localPosition = new Vector3(
                rootPosition.x - combined.center.x,
                rootPosition.y - combined.min.y,
                rootPosition.z - combined.center.z);

            Debug.Log("[Souls] " + root.name + " grounded: mesh height " + combined.size.y.ToString("0.00") +
                      " m, feet offset applied " + (-combined.min.y - rootPosition.y).ToString("0.000") +
                      " m, mesh centre XZ error (" + (combined.center.x - rootPosition.x).ToString("0.000") + ", " +
                      (combined.center.z - rootPosition.z).ToString("0.000") + ")");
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
