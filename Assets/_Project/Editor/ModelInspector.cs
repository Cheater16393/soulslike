using UnityEditor;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Reports what an imported FBX actually contains. Written because the answer decides the whole
    /// animation pipeline: a rigged Humanoid can take free Mixamo clips, an unrigged mesh cannot.
    /// </summary>
    public static class ModelInspector
    {
        const string SearchFolder = "Assets/_Project/Art";

        [MenuItem("Souls/4. Inspect Character Model")]
        public static void Inspect()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { SearchFolder });
            if (guids.Length == 0)
            {
                Debug.LogWarning("[Souls] No models found under " + SearchFolder);
                return;
            }

            foreach (string guid in guids)
            {
                Report(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        static void Report(string modelPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

            if (importer == null || prefab == null)
            {
                Debug.LogError("[Souls] Model not found or not imported: " + modelPath);
                return;
            }

            Transform[] nodes = prefab.GetComponentsInChildren<Transform>(true);
            MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            SkinnedMeshRenderer[] skinned = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            Object[] fileAssets = AssetDatabase.LoadAllAssetsAtPath(modelPath);
            AnimationClip[] clips = FindClips(fileAssets);
            Avatar avatar = null;
            foreach (Object asset in fileAssets)
            {
                if (asset is Avatar foundAvatar)
                {
                    avatar = foundAvatar;
                    break;
                }
            }

            int triangles = 0;
            int vertices = 0;
            foreach (MeshFilter filter in filters)
            {
                CountMesh(filter.sharedMesh, ref vertices, ref triangles);
            }
            foreach (SkinnedMeshRenderer renderer in skinned)
            {
                CountMesh(renderer.sharedMesh, ref vertices, ref triangles);
            }

            Bounds bounds = new Bounds(prefab.transform.position, Vector3.zero);
            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            var report = new System.Text.StringBuilder();
            report.AppendLine("[Souls] Model report — " + modelPath);
            report.AppendLine("  importer animationType : " + importer.animationType);
            report.AppendLine("  avatar                 : " + (avatar != null ? avatar.name : "null"));
            report.AppendLine("  nodes in hierarchy     : " + nodes.Length);
            report.AppendLine("  MeshFilter             : " + filters.Length + "   SkinnedMeshRenderer: " + skinned.Length);
            report.AppendLine("  bones exposed          : " + (skinned.Length > 0 ? skinned[0].bones.Length : 0));
            report.AppendLine("  vertices / triangles   : " + vertices + " / " + triangles);
            report.AppendLine("  world size (x,y,z)     : " + bounds.size);
            report.AppendLine("  clips in file          : " + clips.Length);
            report.AppendLine("  material import mode   : " + importer.materialImportMode);
            report.AppendLine("  materials              :");

            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null)
                    {
                        report.AppendLine("    " + renderer.name + " -> <missing material>");
                        continue;
                    }
                    var baseMap = material.GetTexture("_BaseMap") != null ? material.GetTexture("_BaseMap") : material.mainTexture;
                    report.AppendLine("    " + renderer.name + " -> " + material.name +
                                      " | shader: " + (material.shader != null ? material.shader.name : "null") +
                                      " | tex: " + (baseMap != null ? baseMap.name + " " + baseMap.width + "x" + baseMap.height : "NONE"));
                }
            }

            if (nodes.Length > 1)
            {
                report.Append("  first 24 node names    : ");
                for (int i = 0; i < Mathf.Min(24, nodes.Length); i++)
                {
                    report.Append(nodes[i].name);
                    if (i < Mathf.Min(24, nodes.Length) - 1) report.Append(", ");
                }
                report.AppendLine();
            }

            bool hasSkeleton = skinned.Length > 0 || CountBones(nodes) > 3;
            report.AppendLine("  VERDICT                : " + (hasSkeleton
                ? "rigged — animation pipeline can retarget clips"
                : "NO SKELETON — static mesh, needs auto-rigging before any animation work"));

            Debug.Log(report.ToString());
        }

        static void CountMesh(Mesh mesh, ref int vertices, ref int triangles)
        {
            if (mesh == null) return;
            vertices += mesh.vertexCount;
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                triangles += (int)(mesh.GetIndexCount(subMesh) / 3);
            }
        }

        static int CountBones(Transform[] nodes)
        {
            int bones = 0;
            foreach (Transform node in nodes)
            {
                if (node.GetComponents<Component>().Length == 1) bones++;
            }
            return bones;
        }

        static AnimationClip[] FindClips(Object[] assets)
        {
            var found = new System.Collections.Generic.List<AnimationClip>();
            foreach (Object asset in assets)
            {
                if (asset is AnimationClip clip) found.Add(clip);
            }
            return found.ToArray();
        }
    }
}
