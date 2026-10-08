using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Souls.Core;
using Souls.Data;

namespace Souls.EditorTools
{
    /// <summary>
    /// The Phase 0 test arena: flat ground, a spring-arm obstacle course and one adversary. Characters,
    /// HUD and services come from SceneContent so every generated scene shares one wiring path.
    /// </summary>
    public static class GrayboxSceneBuilder
    {
        public const string ScenePath = ProjectBootstrapper.SceneFolder + "/Graybox.unity";

        [MenuItem("Souls/2. Build Graybox Scene")]
        public static void Build() => Build(ScenePath);

        public static void Build(string scenePath)
        {
            ProjectBootstrapper.EnsureFolders(ProjectBootstrapper.SceneFolder, ProjectBootstrapper.AttackFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SceneContent.SetupAtmosphere(-35f);
            BuildArena();

            AttackDef[] combo = SceneContent.EnsurePlayerCombo();
            ItemAssetFactory.Kit items = ItemAssetFactory.Build(combo);
            AttackDef enemyAttack = SceneContent.EnsureEnemyAttack();

            GameObject player = SceneContent.BuildPlayer(items, new Vector3(0f, 1f, -6f));
            GameObject enemy = SceneContent.BuildEnemy(new SceneContent.AdversaryOptions(
                SceneContent.AdversaryKind.Knight, enemyAttack, "graybox_dummy",
                new Vector3(0f, 1f, 5f), 180f, 0f));
            SceneContent.BuildBonfire(new Vector3(-6f, 0.75f, -8f), "graybox_bonfire");
            SceneContent.BuildServices(player, enemy, items);
            SceneContent.BuildHud(player, enemy);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            SceneContent.RegisterInBuildSettings(scenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Souls] Graybox written to " + scenePath);
        }

        static void BuildArena()
        {
            GameObject ground = SceneContent.Block("Ground", Vector3.zero, new Vector3(60f, 0.5f, 60f),
                                                  "Graybox_Ground", SceneContent.GroundColor, GameLayers.Ground);
            ground.isStatic = true;

            Wall("Wall North", new Vector3(0f, 1.5f, 24f), new Vector3(48f, 3f, 1f));
            Wall("Wall South", new Vector3(0f, 1.5f, -24f), new Vector3(48f, 3f, 1f));
            Wall("Wall East", new Vector3(24f, 1.5f, 0f), new Vector3(1f, 3f, 48f));
            Wall("Wall West", new Vector3(-24f, 1.5f, 0f), new Vector3(1f, 3f, 48f));

            // Deliberate spring-arm test geometry: the camera must shorten instead of clipping through.
            Pillar("Pillar A", new Vector3(6f, 2f, 6f));
            Pillar("Pillar B", new Vector3(-7f, 2f, 4f));
            Pillar("Pillar C", new Vector3(2f, 2f, -8f));

            SceneContent.Block("Step", new Vector3(-4f, 0.4f, -3f), new Vector3(6f, 0.8f, 3f),
                               "Graybox_Wall", SceneContent.WallColor, GameLayers.Ground);
        }

        static void Wall(string name, Vector3 position, Vector3 size) =>
            SceneContent.Block(name, position, size, "Graybox_Wall", SceneContent.WallColor, GameLayers.Ground);

        static void Pillar(string name, Vector3 position) =>
            SceneContent.Block(name, position, new Vector3(1.2f, 4f, 1.2f), "Graybox_Wall",
                               SceneContent.WallColor, GameLayers.CameraBlock);
    }
}
