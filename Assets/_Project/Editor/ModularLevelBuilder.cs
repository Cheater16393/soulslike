using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Souls.Core;
using Souls.Data;

namespace Souls.EditorTools
{
    /// <summary>
    /// Builds a 4 m modular kit and composes the first real level from it. Modules are single meshes with a
    /// mesh collider and a bottom-centre pivot, so any tile drops onto the grid without per-piece fixing —
    /// that is the whole reason to author levels from a kit instead of one big model.
    /// </summary>
    public static class ModularLevelBuilder
    {
        public const string ScenePath = ProjectBootstrapper.SceneFolder + "/Level01_Courtyard.unity";
        public const string ModuleFolder = ProjectBootstrapper.Root + "/Prefabs/Modules";
        public const string MeshFolder = ProjectBootstrapper.DataFolder + "/Meshes";

        const float Tile = 4f;
        const float StepRise = 0.3f;
        const int Steps = 8;

        struct BoxSpec
        {
            public Vector3 Center;
            public Vector3 Size;
            public BoxSpec(Vector3 center, Vector3 size) { Center = center; Size = size; }
        }

        [MenuItem("Souls/8. Build Modular Kit")]
        public static void BuildKit()
        {
            ProjectBootstrapper.EnsureFolders(ModuleFolder, MeshFolder);

            Dictionary<string, List<BoxSpec>> kit = new Dictionary<string, List<BoxSpec>>
            {
                { "Floor_4x4", new List<BoxSpec> { new BoxSpec(new Vector3(0f, -0.125f, 0f), new Vector3(Tile, 0.25f, Tile)) } },
                { "Wall_4", new List<BoxSpec> { new BoxSpec(new Vector3(0f, 2f, 0f), new Vector3(Tile, 4f, 0.5f)) } },
                { "Wall_Corner", Corner() },
                { "Railing_4", new List<BoxSpec> { new BoxSpec(new Vector3(0f, 0.55f, 0f), new Vector3(Tile, 1.1f, 0.3f)) } },
                { "Pillar_1x4", new List<BoxSpec> { new BoxSpec(new Vector3(0f, 2f, 0f), new Vector3(1f, 4f, 1f)) } },
                { "Arch_4", Arch() },
                { "Stairs_4x24", Stairs() }
            };

            var log = new StringBuilder();
            foreach (KeyValuePair<string, List<BoxSpec>> entry in kit)
            {
                Mesh mesh = BuildMesh(entry.Key, entry.Value);
                Material material = ProjectBootstrapper.EnsureMaterial("Kit_Stone", SceneContent.StoneColor);
                GameObject module = MakeModule(entry.Key, mesh, material);
                SavePrefab(module, entry.Key);
                log.AppendLine("  " + entry.Key.PadRight(14) + " tris=" + (mesh.triangles.Length / 3) +
                               " size=" + mesh.bounds.size);
                Object.DestroyImmediate(module);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Souls] Modular kit written to " + ModuleFolder + "\n" + log);
        }

        static List<BoxSpec> Corner()
        {
            var boxes = new List<BoxSpec>
            {
                new BoxSpec(new Vector3(0f, 2f, -1.75f), new Vector3(Tile, 4f, 0.5f)),
                new BoxSpec(new Vector3(-1.75f, 2f, 0f), new Vector3(0.5f, 4f, Tile))
            };
            return boxes;
        }

        static List<BoxSpec> Arch()
        {
            var boxes = new List<BoxSpec>
            {
                new BoxSpec(new Vector3(-1.75f, 2f, 0f), new Vector3(0.5f, 4f, 0.5f)),
                new BoxSpec(new Vector3(1.75f, 2f, 0f), new Vector3(0.5f, 4f, 0.5f)),
                new BoxSpec(new Vector3(0f, 4.25f, 0f), new Vector3(4.5f, 0.5f, 0.7f))
            };
            return boxes;
        }

        /// <summary>Solid stepped rise: 8 steps of 0.3 m, which the character controller's stepOffset can climb.</summary>
        static List<BoxSpec> Stairs()
        {
            var boxes = new List<BoxSpec>();
            const float depth = Tile / Steps;
            for (int i = 0; i < Steps; i++)
            {
                float height = (i + 1) * StepRise;
                float z = -Tile * 0.5f + (i + 0.5f) * depth;
                boxes.Add(new BoxSpec(new Vector3(0f, height * 0.5f, z), new Vector3(Tile, height, depth)));
            }
            return boxes;
        }

        static Mesh BuildMesh(string name, List<BoxSpec> boxes)
        {
            var combines = new List<CombineInstance>();
            var sources = new List<GameObject>();

            foreach (BoxSpec box in boxes)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = name + "_source";
                combines.Add(new CombineInstance
                {
                    mesh = cube.GetComponent<MeshFilter>().sharedMesh,
                    subMeshIndex = 0,
                    transform = Matrix4x4.TRS(box.Center, Quaternion.identity, box.Size)
                });
                sources.Add(cube);
            }

            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(combines.ToArray(), true, true);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, MeshFolder + "/" + name + ".asset");

            foreach (GameObject source in sources) Object.DestroyImmediate(source);
            return mesh;
        }

        static GameObject MakeModule(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            if (material != null) renderer.sharedMaterial = material;

            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;

            go.layer = GameLayers.Ground;
            return go;
        }

        static void SavePrefab(GameObject module, string name)
        {
            string path = ModuleFolder + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(module, path);
        }

        [MenuItem("Souls/9. Build Level 01 (Courtyard)")]
        public static void BuildLevel() => BuildLevel(ScenePath);

        public static void BuildLevel(string scenePath)
        {
            BuildKit();
            ProjectBootstrapper.EnsureFolder(ProjectBootstrapper.SceneFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneContent.SetupAtmosphere(140f);

            int placed = 0;
            placed += Courtyard();
            placed += BridgeAndPlaza();

            AttackDef[] combo = SceneContent.EnsurePlayerCombo();
            ItemAssetFactory.Kit items = ItemAssetFactory.Build(combo);
            AttackDef enemyAttack = SceneContent.EnsureEnemyAttack();

            GameObject player = SceneContent.BuildPlayer(items, new Vector3(0f, 0.2f, -6f));
            GameObject first = SceneContent.BuildEnemy(new SceneContent.AdversaryOptions(
                SceneContent.AdversaryKind.Knight, enemyAttack, "level01_yard_knight",
                new Vector3(4f, 0.2f, 4f), 180f, 0f));
            SceneContent.BuildEnemy(new SceneContent.AdversaryOptions(
                SceneContent.AdversaryKind.Skeleton, SceneContent.EnsureSkeletonAttack(), "level01_bridge_skeleton",
                new Vector3(0f, 2.6f, 20f), 150f, 1.87f));
            SceneContent.BuildBonfire(new Vector3(-6f, 0.2f, -6f), "level01_yard");
            SceneContent.BuildBonfire(new Vector3(4f, 2.6f, 32f), "level01_plaza");
            SceneContent.BuildServices(player, first, items);
            SceneContent.BuildHud(player, first);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            SceneContent.RegisterInBuildSettings(scenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Souls] Level01 written to " + scenePath + " with " + placed + " module instances.");
        }

        static int Courtyard()
        {
            int count = 0;
            var floor = Load("Floor_4x4");
            var wall = Load("Wall_4");
            var corner = Load("Wall_Corner");
            var pillar = Load("Pillar_1x4");
            var arch = Load("Arch_4");

            for (int x = -2; x <= 2; x++)
            {
                for (int z = -2; z <= 2; z++)
                {
                    Place(floor, new Vector3(x * Tile, 0f, z * Tile), 0f);
                    count++;
                }
            }

            // Perimeter with a 4 m gate on the north edge.
            for (int x = -2; x <= 2; x++)
            {
                if (x == 0) continue;
                Place(wall, new Vector3(x * Tile, 0f, 2.5f * Tile), 0f);
                count++;
            }
            Place(arch, new Vector3(0f, 0f, 2.5f * Tile), 0f);
            count++;

            for (int z = -2; z <= 2; z++)
            {
                Place(wall, new Vector3(-2.5f * Tile, 0f, z * Tile), 90f);
                Place(wall, new Vector3(2.5f * Tile, 0f, z * Tile), 90f);
                count += 2;
            }
            for (int x = -2; x <= 2; x++)
            {
                Place(wall, new Vector3(x * Tile, 0f, -2.5f * Tile), 0f);
                count++;
            }

            Place(corner, new Vector3(-2.5f * Tile, 0f, 2.5f * Tile), 180f);
            Place(corner, new Vector3(2.5f * Tile, 0f, 2.5f * Tile), 270f);
            Place(corner, new Vector3(-2.5f * Tile, 0f, -2.5f * Tile), 90f);
            Place(corner, new Vector3(2.5f * Tile, 0f, -2.5f * Tile), 0f);
            count += 4;

            Place(pillar, new Vector3(-Tile, 0f, Tile), 0f);
            Place(pillar, new Vector3(Tile, 0f, Tile), 0f);
            count += 2;
            return count;
        }

        static int BridgeAndPlaza()
        {
            int count = 0;
            float deck = Steps * StepRise;

            var floor = Load("Floor_4x4");
            var railing = Load("Railing_4");
            var stairs = Load("Stairs_4x24");
            var pillar = Load("Pillar_1x4");

            Place(stairs, new Vector3(0f, 0f, 3.5f * Tile), 0f);
            count++;

            for (int z = 10; z <= 22; z += 4)
            {
                Place(floor, new Vector3(0f, deck, z), 0f);
                Place(railing, new Vector3(-2.15f, deck, z), 90f);
                Place(railing, new Vector3(2.15f, deck, z), 90f);
                count += 3;
            }

            for (int x = -1; x <= 1; x++)
            {
                for (int z = 26; z <= 30; z += 4)
                {
                    Place(floor, new Vector3(x * Tile, deck, z), 0f);
                    count++;
                }
            }

            Place(pillar, new Vector3(-Tile, deck, 24f), 0f);
            Place(pillar, new Vector3(Tile, deck, 24f), 0f);
            count += 2;
            return count;
        }

        static GameObject Load(string moduleName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModuleFolder + "/" + moduleName + ".prefab");
            if (prefab == null) Debug.LogError("[Souls] Kit module missing: " + moduleName);
            return prefab;
        }

        static int Place(GameObject prefab, Vector3 position, float yaw)
        {
            if (prefab == null) return 0;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            instance.isStatic = true;
            return 1;
        }
    }
}
