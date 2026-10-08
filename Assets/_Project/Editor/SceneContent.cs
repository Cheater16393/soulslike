using UnityEditor;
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
    /// Shared scene furniture for every generated level: characters, bonfire, services, HUD and primitive
    /// helpers. Kept separate from any one layout so the graybox arena and the modular level wire their
    /// rigs through exactly the same code path.
    /// </summary>
    public static class SceneContent
    {
        public static readonly Color PlayerColor = new Color(0.35f, 0.55f, 0.85f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.35f, 0.3f);
        public static readonly Color GroundColor = new Color(0.22f, 0.22f, 0.25f);
        public static readonly Color WallColor = new Color(0.4f, 0.4f, 0.45f);
        public static readonly Color StoneColor = new Color(0.34f, 0.33f, 0.36f);
        public static readonly Color StoneDarkColor = new Color(0.2f, 0.2f, 0.23f);
        public static readonly Color BonfireColor = new Color(0.95f, 0.65f, 0.2f);
        public static readonly Color BoneColor = new Color(0.87f, 0.85f, 0.76f);

        public enum AdversaryKind { Knight, Skeleton }

        const string SolusModelPath = "Assets/_Project/Art/Characters/SolusKnight/Solus_The_Knight.fbx";
        const string AdversaryModelPath = "Assets/_Project/Art/Animations/Mixamo/X Bot.fbx";
        const string SkeletonModelPath = "Assets/_Project/Art/Characters/Skeletonzombie/skeleton_zombie.fbx";
        const string SoldierControllerPath = "Assets/_Project/Data/Animation/Soldier.controller";

        static readonly Color BarBackground = new Color(0.05f, 0.05f, 0.07f, 0.72f);
        static readonly Color HealthColor = new Color(0.72f, 0.11f, 0.11f);
        static readonly Color StaminaColor = new Color(0.16f, 0.55f, 0.24f);
        static readonly Color PoiseColor = new Color(0.22f, 0.42f, 0.72f);
        static readonly Color TextColor = new Color(0.92f, 0.9f, 0.85f);

        public static void SetupAtmosphere(float lightYaw)
        {
            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(46f, lightYaw, 0f);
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
            RenderSettings.fogDensity = 0.011f;
        }

        public static GameObject BuildPlayer(ItemAssetFactory.Kit kit, Vector3 spawn)
        {
            var root = new GameObject("Player");
            root.layer = GameLayers.Player;
            root.tag = "Player";
            root.transform.position = spawn;

            CharacterController controller = AddCharacterController(root);

            MountModel(root, "Body", GameLayers.Player, SolusModelPath, null);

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
            SerializedField.Set(combat, "cameraRig", cameraRig);
            SerializedField.Set(combat, "lockOn", lockOn);

            Souls.Items.Inventory inventory = root.AddComponent<Souls.Items.Inventory>();
            inventory.EquipRightHand(kit.Longsword);
            inventory.EquipLeftHand(kit.HeaterShield);
            inventory.Add(kit.SmallElixir, 3);
            inventory.Add(kit.LargeElixir, 1);
            SerializedField.Set(combat, "inventory", inventory);

            // Roll length comes from the clip itself; guessing it is how the i-frame window stops matching
            // the animation the first time someone swaps a clip.
            AnimationClip rollClip = AnimatorControllerBuilder.Clip("sprinting_forward_roll");
            if (rollClip != null) SerializedField.Set(combat, "rollDuration", rollClip.length);

            root.AddComponent<PlayerDeathFlow>();
            return root;
        }

        /// <summary>
        /// One adversary: which body it wears, how hard it hits and how tall it is. Heights are normalised so
        /// a downloaded model that happens to be 2.2 m does not tower over the player by accident.
        /// </summary>
        public struct AdversaryOptions
        {
            public AdversaryKind Kind;
            public AttackDef Attack;
            public string RespawnId;
            public Vector3 Position;
            public float MaxHealth;
            public float Height;

            public AdversaryOptions(AdversaryKind kind, AttackDef attack, string respawnId, Vector3 position,
                                    float maxHealth, float height)
            {
                Kind = kind; Attack = attack; RespawnId = respawnId; Position = position;
                MaxHealth = maxHealth; Height = height;
            }
        }

        public static GameObject BuildEnemy(AdversaryOptions options)
        {
            bool skeleton = options.Kind == AdversaryKind.Skeleton;
            var root = new GameObject(skeleton ? "Skeleton" : "Adversary");
            root.layer = GameLayers.Enemy;
            root.tag = "Enemy";
            root.transform.position = options.Position;

            AddCharacterController(root);
            MountModel(root, "Body", GameLayers.Enemy,
                skeleton ? SkeletonModelPath : AdversaryModelPath,
                ProjectBootstrapper.EnsureMaterial(skeleton ? "Graybox_Skeleton" : "Graybox_Enemy",
                                                   skeleton ? BoneColor : EnemyColor),
                options.Height);

            GameObject socketGo = new GameObject("WeaponSocket");
            socketGo.transform.SetParent(root.transform, false);
            socketGo.transform.localPosition = new Vector3(0.3f, 1.1f, 0.4f);

            HealthComponent health = root.AddComponent<HealthComponent>();
            SerializedField.Set(health, "maxHealth", options.MaxHealth);
            root.AddComponent<StaminaComponent>();
            HitboxSweeper sweeper = root.AddComponent<HitboxSweeper>();
            SerializedField.Set(sweeper, "socket", socketGo.transform);

            BuildHurtbox(root, "Hurtbox Torso", new Vector3(0f, 1.05f, 0f), new Vector3(0.75f, 1.1f, 0.6f));
            BuildHurtbox(root, "Hurtbox Head", new Vector3(0f, 1.75f, 0f), new Vector3(0.45f, 0.45f, 0.45f));

            DummyEnemyController ai = root.AddComponent<DummyEnemyController>();
            SerializedField.Set(ai, "attack", options.Attack);
            SerializedField.Set(ai, "respawnId", options.RespawnId);

            // Adversaries are deliberately slower than the player so disengaging is always possible.
            CombatCharacter character = root.GetComponent<CombatCharacter>();
            SerializedField.Set(character, "moveSpeed", 1.9f);
            SerializedField.Set(character, "runSpeed", 4.2f);
            return root;
        }

        static CharacterController AddCharacterController(GameObject root)
        {
            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.9f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.95f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.03f;
            return controller;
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

        public static GameObject BuildBonfire(Vector3 position, string id)
        {
            var root = new GameObject("Bonfire " + id);
            root.layer = GameLayers.Interactable;
            root.tag = "Bonfire";
            root.transform.position = position;

            GameObject visual = Block("Visual", Vector3.zero, new Vector3(1.4f, 1.5f, 1.4f),
                                      "Graybox_Bonfire", BonfireColor, GameLayers.Interactable);
            visual.transform.SetParent(root.transform, false);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3f, 3f, 3f);
            trigger.center = new Vector3(0f, 0.5f, 0f);
            root.AddComponent<Bonfire>();
            SerializedField.Set(root.GetComponent<Bonfire>(), "bonfireId", id);
            return root;
        }

        public static void BuildServices(GameObject player, GameObject primaryAdversary, ItemAssetFactory.Kit kit)
        {
            var managers = new GameObject("[Game Services]");
            managers.AddComponent<WorldStateManager>();

            Souls.Items.ItemDatabase database = managers.AddComponent<Souls.Items.ItemDatabase>();
            SerializedField.Set(database, "items", kit.All);

            var hud = new GameObject("Debug Combat HUD");
            DebugCombatHud hudComponent = hud.AddComponent<DebugCombatHud>();
            SerializedField.Set(hudComponent, "player", player.GetComponent<PlayerCombat>());
            SerializedField.Set(hudComponent, "enemy", primaryAdversary.GetComponent<DummyEnemyController>());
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

        public static void BuildHud(GameObject player, GameObject enemy)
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

            BuildItemHud(canvasGo, player);
        }

        /// <summary>
        /// Four quick slots above the soul counter and the two hand slots bottom-left, matching where the eye
        /// already looks. Icons are absent until art exists, so each slot tints by item kind instead.
        /// </summary>
        static void BuildItemHud(GameObject canvasGo, GameObject player)
        {
            Transform root = canvasGo.transform;
            var frames = new Image[InventorySlots];
            var icons = new Image[InventorySlots];
            var counts = new Text[InventorySlots];

            for (int i = 0; i < InventorySlots; i++)
            {
                RectTransform frame = Corner("Quick Slot " + (i + 1), root, new Vector2(1f, 0f), new Vector2(1f, 0f),
                                            new Vector2(-30f - (InventorySlots - 1 - i) * 62f, 96f),
                                            new Vector2(56f, 56f));
                frames[i] = Solid(frame, new Color(0.08f, 0.08f, 0.1f, 0.65f));

                RectTransform icon = Corner("Icon", frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                           Vector2.zero, new Vector2(44f, 44f));
                icons[i] = Solid(icon, Color.white);
                icon.gameObject.SetActive(false);

                counts[i] = Label(frame, "Count", new Vector2(1f, 0f), new Vector2(1f, 0f),
                                  new Vector2(-4f, 2f), new Vector2(40f, 20f), string.Empty, 15,
                                  TextAnchor.LowerRight, TextColor);
            }

            RectTransform rightHand = Corner("Right Hand", root, new Vector2(0f, 0f), new Vector2(0f, 0f),
                                             new Vector2(26f, 30f), new Vector2(64f, 64f));
            Solid(rightHand, new Color(0.08f, 0.08f, 0.1f, 0.65f));
            Text rightLabel = Label(rightHand, "Name", new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
                                    new Vector2(0f, -18f), new Vector2(160f, 18f), string.Empty, 14,
                                    TextAnchor.UpperCenter, TextColor);

            RectTransform leftHand = Corner("Left Hand", root, new Vector2(0f, 0f), new Vector2(0f, 0f),
                                            new Vector2(98f, 30f), new Vector2(64f, 64f));
            Solid(leftHand, new Color(0.08f, 0.08f, 0.1f, 0.65f));
            Text leftLabel = Label(leftHand, "Name", new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
                                   new Vector2(0f, -18f), new Vector2(160f, 18f), string.Empty, 14,
                                   TextAnchor.UpperCenter, TextColor);

            InventoryHud itemHud = canvasGo.AddComponent<InventoryHud>();
            SerializedField.Set(itemHud, "inventory", player.GetComponent<Souls.Items.Inventory>());
            SerializedField.Set(itemHud, "slotFrames", frames);
            SerializedField.Set(itemHud, "slotIcons", icons);
            SerializedField.Set(itemHud, "slotCounts", counts);
            SerializedField.Set(itemHud, "rightHandLabel", rightLabel);
            SerializedField.Set(itemHud, "leftHandLabel", leftLabel);
        }

        const int InventorySlots = 4;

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

        static Image Solid(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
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

        public static GameObject Block(string name, Vector3 position, Vector3 size, string materialName,
                                       Color color, int layer)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = size;
            go.layer = layer;
            Material material = ProjectBootstrapper.EnsureMaterial(materialName, color);
            if (material != null) go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static void MountModel(GameObject root, string name, int layer, string modelPath, Material tint,
                               float targetHeight = 0f)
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

            GroundModel(model, root, targetHeight);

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
            animator.applyRootMotion = false;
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
        /// These exports keep their pivot at the top of the mesh, so the model is measured and shifted until
        /// its lowest point sits on the logic root. When a target height is given the model is scaled first and
        /// measured again, because the ground offset depends on the scale.
        /// </summary>
        static void GroundModel(GameObject model, GameObject root, float targetHeight)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogWarning("[Souls] " + root.name + " model has no renderer to measure.");
                return;
            }

            Bounds combined = Measure(renderers);
            float scale = 1f;

            if (targetHeight > 0f && combined.size.y > 0.01f)
            {
                scale = targetHeight / combined.size.y;
                model.transform.localScale = Vector3.one * scale;
                combined = Measure(renderers);
            }

            Vector3 rootPosition = root.transform.position;
            float applied = rootPosition.y - combined.min.y;
            model.transform.localPosition = new Vector3(
                rootPosition.x - combined.center.x,
                applied,
                rootPosition.z - combined.center.z);

            Debug.Log("[Souls] " + root.name + " grounded: scale " + scale.ToString("0.000") +
                      ", measured height " + combined.size.y.ToString("0.00") + " m, feet at y=" +
                      combined.min.y.ToString("0.000") + " vs root y=" + rootPosition.y.ToString("0.000") +
                      " -> applied " + applied.ToString("0.000") + " m");
        }

        static Bounds Measure(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        public static AttackDef[] EnsurePlayerCombo()
        {
            return new[]
            {
                EnsureAttack("Attack_Slash_01"),
                EnsureAttack("Attack_Slash_02"),
                EnsureAttack("Attack_Slam_03")
            };
        }

        public static AttackDef EnsureEnemyAttack() => EnsureAttack("Attack_Enemy_HorizontalSwing");

        public static AttackDef EnsureSkeletonAttack() => EnsureAttack("Attack_Skeleton_Swing");

        /// <summary>Exposed so the tuning table can create what it references instead of skipping it.</summary>
        public static AttackDef EnsureAttackAsset(string id) => EnsureAttack(id);

        /// <summary>Creates the asset on first run; later runs load it back so tuning survives regeneration.</summary>
        static AttackDef EnsureAttack(string id)
        {
            string path = ProjectBootstrapper.AttackFolder + "/" + id + ".asset";
            AttackDef existing = AssetDatabase.LoadAssetAtPath<AttackDef>(path);
            if (existing != null) return existing;

            var def = ScriptableObject.CreateInstance<AttackDef>();
            SerializedField.Set(def, "id", id);
            SerializedField.Set(def, "animatorStateName", id);
            SerializedField.Set(def, "totalDurationSeconds", 1.2f);
            SerializedField.Set(def, "cancelFromNormalized", 0.6f);
            SerializedField.Set(def, "staminaCost", 18f);

            var window = new HitWindow
            {
                label = "swing",
                startNormalized = 0.3f,
                endNormalized = 0.45f,
                damage = 25f,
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

        public static void RegisterInBuildSettings(string scenePath)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    scenes[i] = new EditorBuildSettingsScene(scenePath, true);
                    found = true;
                }
            }
            if (!found) scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
