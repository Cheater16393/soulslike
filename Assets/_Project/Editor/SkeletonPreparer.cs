using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Formats.Fbx.Exporter;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Mixamo's auto-rigger refuses a model split into pieces, and the downloaded skeleton pack is twenty body
    /// parts plus a full-body outline shell. This drops the outline, bakes the parts into one mesh with feet on
    /// y=0, and writes a ready-to-upload FBX outside Assets/ so the editor never has to import its own export.
    /// </summary>
    public static class SkeletonPreparer
    {
        const string SourceModel = "Assets/_Project/Art/Characters/Skeleton/human_skeleton.fbx";
        const string ScratchFolder = "Assets/_Project/Art/Characters/Skeleton/Export";
        const string ScratchModel = ScratchFolder + "/skeleton_merged.fbx";
        const string ScratchMesh = ScratchFolder + "/skeleton_merged.mesh";
        const string OutlineName = "OutLine";

        [MenuItem("Souls/10. Prepare Skeleton For Auto-Rig")]
        public static void Prepare()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceModel);
            if (source == null)
            {
                Debug.LogError("[Souls] Skeleton model missing: " + SourceModel);
                return;
            }

            if (!AssetDatabase.IsValidFolder(ScratchFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art/Characters/Skeleton", "Export");
            }

            GameObject instance = Object.Instantiate(source);
            instance.name = "skeleton_merged";

            try
            {
                Mesh merged = Merge(instance);
                if (merged == null) return;

                Material material = BodyMaterial(instance);

                var exportRoot = new GameObject("skeleton_for_rig");
                var filter = exportRoot.AddComponent<MeshFilter>();
                filter.sharedMesh = merged;
                var renderer = exportRoot.AddComponent<MeshRenderer>();
                if (material != null) renderer.sharedMaterial = material;

                ModelExporter.ExportObject(ScratchModel, exportRoot);
                Object.DestroyImmediate(exportRoot);

                string destination = WriteOutsideAssets(ScratchModel);

                // Read the stats before the scratch asset is deleted: the Mesh object dies with it.
                string summary = "  merged      : " + merged.vertexCount + " verts, " +
                                 (merged.triangles.Length / 3) + " tris, height " +
                                 merged.bounds.size.y.ToString("0.00") + " m\n" +
                                 "  material    : " + (material != null ? material.name : "none") + "\n" +
                                 "  upload this : " + destination;

                CleanupScratch();

                Debug.Log("[Souls] Skeleton prepared for auto-rig\n" + summary);
            }
            finally
            {
                Object.DestroyImmediate(instance);
                AssetDatabase.Refresh();
            }
        }

        static Mesh Merge(GameObject instance)
        {
            MeshFilter[] filters = instance.GetComponentsInChildren<MeshFilter>(true);
            var combines = new List<CombineInstance>();
            Matrix4x4 toLocal = instance.transform.worldToLocalMatrix;
            int skipped = 0;

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == null) continue;

                if (filter.transform.name.Contains(OutlineName))
                {
                    // A rim duplicate: half the vertex count and invisible to the rigger.
                    skipped++;
                    continue;
                }

                combines.Add(new CombineInstance
                {
                    mesh = filter.sharedMesh,
                    subMeshIndex = 0,
                    transform = toLocal * filter.transform.localToWorldMatrix
                });
            }

            if (combines.Count == 0)
            {
                Debug.LogError("[Souls] No meshes left to merge in " + SourceModel);
                return null;
            }

            var mesh = new Mesh { name = "skeleton_merged" };
            if (Needs32Bit(combines)) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(combines.ToArray(), true, true);
            mesh.RecalculateBounds();

            Bounds bounds = mesh.bounds;
            mesh.vertices = Shift(mesh.vertices, new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z));
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();

            AssetDatabase.CreateAsset(mesh, ScratchMesh);
            Debug.Log("[Souls] Merged " + combines.Count + " body parts, skipped " + skipped + " outline shells.");
            return AssetDatabase.LoadAssetAtPath<Mesh>(ScratchMesh);
        }

        static Vector3[] Shift(Vector3[] vertices, Vector3 offset)
        {
            for (int i = 0; i < vertices.Length; i++) vertices[i] += offset;
            return vertices;
        }

        static bool Needs32Bit(List<CombineInstance> combines)
        {
            int vertices = 0;
            foreach (CombineInstance combine in combines)
            {
                if (combine.mesh != null) vertices += combine.mesh.vertexCount;
            }
            return vertices > 65000;
        }

        static Material BodyMaterial(GameObject instance)
        {
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.Contains(OutlineName)) continue;
                if (renderer.sharedMaterial != null) return renderer.sharedMaterial;
            }
            return null;
        }

        static string WriteOutsideAssets(string scratchModel)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string folder = Path.Combine(projectRoot, "Export");
            Directory.CreateDirectory(folder);

            string destination = Path.Combine(folder, "skeleton_for_mixamo.fbx");
            File.Copy(scratchModel, destination, true);
            return destination;
        }

        static void CleanupScratch()
        {
            AssetDatabase.DeleteAsset(ScratchModel);
            AssetDatabase.DeleteAsset(ScratchMesh);
            AssetDatabase.DeleteAsset(ScratchFolder);
        }
    }
}
