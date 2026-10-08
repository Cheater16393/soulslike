using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Souls.EditorTools
{
    /// <summary>
    /// One-shot project configuration: URP asset, folders, and the settings the combat code depends on.
    /// Safe to re-run; every step checks whether it already happened.
    /// </summary>
    public static class ProjectBootstrapper
    {
        public const string Root = "Assets/_Project";
        public const string SettingsFolder = Root + "/Settings";
        public const string DataFolder = Root + "/Data";
        public const string AttackFolder = DataFolder + "/Attacks";
        public const string MaterialFolder = DataFolder + "/Materials";
        public const string SceneFolder = Root + "/Scenes";
        public const string GrayboxScene = SceneFolder + "/Graybox.unity";

        const string UrpAssetPath = SettingsFolder + "/UniversalRP.asset";
        const string UrpRendererPath = SettingsFolder + "/UniversalRenderer.asset";
        const string UrpLitShader = "Universal Render Pipeline/Lit";

        [MenuItem("Souls/1. Setup Project (URP + folders)")]
        public static void SetupProject()
        {
            EnsureFolder(SettingsFolder);
            EnsureFolder(DataFolder);
            EnsureFolder(AttackFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(SceneFolder);
            EnsureUrpAssigned();
            EnsureLogicRate();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Report();
        }

        [MenuItem("Souls/2. Build Graybox Scene")]
        public static void BuildGraybox() => GrayboxSceneBuilder.Build(GrayboxScene);

        [MenuItem("Souls/3. Setup + Animator + Scenes (what batchmode runs)")]
        public static void BootstrapAll()
        {
            SetupProject();
            AnimatorControllerBuilder.Build();
            GrayboxSceneBuilder.Build(GrayboxScene);
            ModularLevelBuilder.BuildLevel(ModularLevelBuilder.ScenePath);
        }

        static void EnsureUrpAssigned()
        {
            UniversalRenderPipelineAsset asset = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);
                AssetDatabase.CreateAsset(rendererData, UrpRendererPath);

                asset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(asset, UrpAssetPath);
                AssetDatabase.SaveAssets();

                asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
                GraphicsSettings.defaultRenderPipeline = asset;
                Debug.Log("[Souls] URP asset created and assigned to Graphics + Quality settings.");
            }

            if (QualitySettings.renderPipeline != asset) QualitySettings.renderPipeline = asset;

            asset.shadowDistance = 45f;
            asset.supportsHDR = true;
            EditorUtility.SetDirty(asset);
        }

        static void EnsureLogicRate()
        {
            const float expected = 1f / 120f;
            if (Mathf.Abs(Time.fixedDeltaTime - expected) < 0.0002f) return;
            Time.fixedDeltaTime = expected;
            Debug.Log("[Souls] Fixed timestep set to " + Time.fixedDeltaTime.ToString("0.000000") + " s (120 Hz).");
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string parent = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string child = parent + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(child)) AssetDatabase.CreateFolder(parent, parts[i]);
                parent = child;
            }
        }

        internal static void EnsureFolders(params string[] paths)
        {
            foreach (string path in paths) EnsureFolder(path);
        }

        internal static Material EnsureMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find(UrpLitShader);
            if (shader == null)
            {
                Debug.LogError("[Souls] URP Lit shader not found — is com.unity.render-pipelines.universal installed?");
                return null;
            }

            var material = new Material(shader) { name = name };
            material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void Report()
        {
            int handler = ReadSerializedInt("ProjectSettings/ProjectSettings.asset", "activeInputHandler");
            Debug.Log(string.Join("\n", new[]
            {
                "[Souls] Project setup report",
                "  render pipeline : " + (GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.name : "NONE"),
                "  quality rp      : " + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "NONE"),
                "  fixed timestep  : " + Time.fixedDeltaTime.ToString("0.000000"),
                "  active handler  : " + handler + " (0=old, 1=new, 2=both)",
                "  layers          : " + LayerMask.LayerToName(6) + "/" + LayerMask.LayerToName(7) + "/" +
                                    LayerMask.LayerToName(8) + "/" + LayerMask.LayerToName(10) + "/" + LayerMask.LayerToName(12),
                "  scene folder    : " + (Directory.Exists(Application.dataPath + "/_Project/Scenes") ? "ok" : "missing")
            }));
        }

        static int ReadSerializedInt(string assetPath, string property)
        {
            Object[] objects = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (objects == null || objects.Length == 0) return -1;
            SerializedObject serialized = new SerializedObject(objects[0]);
            SerializedProperty found = serialized.FindProperty(property);
            return found != null && found.propertyType == SerializedPropertyType.Integer ? found.intValue : -1;
        }
    }
}
