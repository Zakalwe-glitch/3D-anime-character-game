using System;
using System.IO;
using AnimeStudio.Core;
using AnimeStudio.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AnimeStudio.EditorTools
{
    /// <summary>
    /// One-click project setup. Scenes and render assets are created here
    /// through Unity's API rather than hand-written YAML.
    ///   AnimeStudio > 1. Configure Project   (URP asset, linear colour space)
    ///   AnimeStudio > 2. Build Test Stage    (creates and opens Scenes/TestStage.unity)
    /// </summary>
    public static class ProjectSetupMenu
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string RendererAssetPath = SettingsFolder + "/AnimeStudio_URP_Renderer.asset";
        private const string PipelineAssetPath = SettingsFolder + "/AnimeStudio_URP.asset";
        private const string TestStageScenePath = ScenesFolder + "/TestStage.unity";
        private const string ToonOutlineFeatureTypeName =
            "VRM10.MToon10.MToonOutlineRenderFeature, VRM10.MToon10";
        private const string VrmProviderTypeName =
            "AnimeStudio.Integrations.VRM.VrmFileModelProvider, AnimeStudio.Integrations.VRM";

        [MenuItem("AnimeStudio/1. Configure Project (URP, Linear)", priority = 1)]
        public static void ConfigureProject()
        {
            EnsureFolder(SettingsFolder);

            var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipelineAsset == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);

                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                pipelineAsset.supportsHDR = true;
                pipelineAsset.msaaSampleCount = 4;
                pipelineAsset.shadowDistance = 20f;
                AssetDatabase.CreateAsset(pipelineAsset, PipelineAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            EnsureToonOutlineFeature();

            // Clear per-quality-level overrides so every level uses the default pipeline above.
            int originalQualityLevel = QualitySettings.GetQualityLevel();
            for (int qualityIndex = 0; qualityIndex < QualitySettings.names.Length; qualityIndex++)
            {
                QualitySettings.SetQualityLevel(qualityIndex, false);
                QualitySettings.renderPipeline = null;
            }
            QualitySettings.SetQualityLevel(originalQualityLevel, false);

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "AnimeStudio";
            PlayerSettings.productName = "AnimeStudio";

            AssetDatabase.SaveAssets();
            Debug.Log("[AnimeStudio] Project configured: URP assigned at " + PipelineAssetPath + ", linear colour space.");
        }

        /// <summary>Adds UniVRM's MToon outline pass to the URP renderer so toon materials draw outlines.</summary>
        internal static void EnsureToonOutlineFeature()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null) return;

            Type featureType = Type.GetType(ToonOutlineFeatureTypeName);
            if (featureType == null)
            {
                Debug.Log("[AnimeStudio] UniVRM MToon not found; toon outlines are off.");
                return;
            }

            foreach (ScriptableRendererFeature existing in rendererData.rendererFeatures)
            {
                if (existing != null && existing.GetType() == featureType) return;
            }

            var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(featureType);
            feature.name = "MToonOutline";
            AssetDatabase.AddObjectToAsset(feature, rendererData);
            AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);

            // Write both lists the URP renderer editor keeps in step.
            var serializedRenderer = new SerializedObject(rendererData);
            SerializedProperty features = serializedRenderer.FindProperty("m_RendererFeatures");
            SerializedProperty featureMap = serializedRenderer.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            featureMap.arraySize++;
            featureMap.GetArrayElementAtIndex(featureMap.arraySize - 1).longValue = localId;
            serializedRenderer.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
            Debug.Log("[AnimeStudio] Added MToon outline renderer feature to " + RendererAssetPath + ".");
        }

        [MenuItem("AnimeStudio/2. Build Test Stage Scene", priority = 2)]
        public static void BuildTestStageScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                ConfigureProject();
            }

            EnsureFolder(ScenesFolder);
            Scene testStageScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateStageBootstrap();

            EditorSceneManager.SaveScene(testStageScene, TestStageScenePath);
            AddSceneToBuildSettings(TestStageScenePath);
            Debug.Log("[AnimeStudio] Test stage saved to " + TestStageScenePath + ". Press Play.");
        }

        /// <summary>Stage bootstrap object shared by every scene builder: stage, camera, thermal, hint, VRM loader.</summary>
        internal static GameObject CreateStageBootstrap()
        {
            var bootstrapObject = new GameObject("SceneBootstrap");
            bootstrapObject.AddComponent<SceneBootstrap>();
            bootstrapObject.AddComponent<MacThermalOptimizer>();
            bootstrapObject.AddComponent<ControlsHintOverlay>();

            Type vrmProviderType = Type.GetType(VrmProviderTypeName);
            if (vrmProviderType != null)
            {
                bootstrapObject.AddComponent(vrmProviderType);
            }
            else
            {
                Debug.Log("[AnimeStudio] UniVRM not installed; the scene will use the placeholder mannequin.");
            }
            return bootstrapObject;
        }

        internal static void AddSceneToBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene buildScene in buildScenes)
            {
                if (buildScene.path == scenePath) return;
            }

            var updatedScenes = new EditorBuildSettingsScene[buildScenes.Length + 1];
            buildScenes.CopyTo(updatedScenes, 0);
            updatedScenes[buildScenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = updatedScenes;
        }

        internal static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string parentPath = Path.GetDirectoryName(assetFolderPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parentPath)) EnsureFolder(parentPath);
            AssetDatabase.CreateFolder(parentPath, folderName);
        }
    }
}
