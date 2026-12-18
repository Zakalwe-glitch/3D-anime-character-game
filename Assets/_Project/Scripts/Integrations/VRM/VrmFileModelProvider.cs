using System;
using System.Collections.Generic;
using System.IO;
using AnimeStudio.Core.Actors;
using UniVRM10;
using UnityEngine;

namespace AnimeStudio.Integrations.VRM
{
    /// <summary>
    /// Loads a .vrm file (VRM 0.x or 1.0) at runtime from
    /// StreamingAssets/&lt;modelsFolderName&gt;/. Leave modelFileName empty to load
    /// the first .vrm found. Compiled only when the UniVRM package is installed.
    /// </summary>
    public sealed class VrmFileModelProvider : ActorModelProvider
    {
        [SerializeField] private string modelsFolderName = "Models";
        [SerializeField] private string modelFileName = "";

        public override IReadOnlyList<string> AvailableModels
        {
            get
            {
                var names = new List<string>();
                string modelsDirectory = ModelsDirectory;
                if (!Directory.Exists(modelsDirectory)) return names;

                string[] candidatePaths = Directory.GetFiles(modelsDirectory, "*.vrm");
                Array.Sort(candidatePaths, StringComparer.OrdinalIgnoreCase);
                foreach (string candidatePath in candidatePaths)
                {
                    names.Add(Path.GetFileNameWithoutExtension(candidatePath));
                }
                return names;
            }
        }

        public override string DefaultModelName
        {
            get
            {
                string modelPath = ResolveModelPath();
                return modelPath == null ? null : Path.GetFileNameWithoutExtension(modelPath);
            }
        }

        public override void LoadModel(Action<GameObject> onCompleted)
        {
            LoadFromPath(ResolveModelPath(), onCompleted);
        }

        public override void LoadModel(string modelName, Action<GameObject> onCompleted)
        {
            string modelPath = Path.Combine(ModelsDirectory, modelName + ".vrm");
            LoadFromPath(File.Exists(modelPath) ? modelPath : null, onCompleted);
        }

        private string ModelsDirectory => Path.Combine(Application.streamingAssetsPath, modelsFolderName);

        private async void LoadFromPath(string modelPath, Action<GameObject> onCompleted)
        {
            if (modelPath == null)
            {
                Debug.Log("[VrmFileModelProvider] No .vrm found in StreamingAssets/" + modelsFolderName +
                          ". Using the placeholder mannequin.");
                onCompleted(null);
                return;
            }

            try
            {
                // ControlRig disabled so ActorRig can pose bone transforms directly.
                Vrm10Instance vrmInstance = await Vrm10.LoadPathAsync(
                    modelPath,
                    canLoadVrm0X: true,
                    controlRigGenerationOption: ControlRigGenerationOption.None);

                if (vrmInstance == null)
                {
                    Debug.LogWarning("[VrmFileModelProvider] Failed to load " + modelPath);
                    onCompleted(null);
                    return;
                }

                vrmInstance.gameObject.name = Path.GetFileNameWithoutExtension(modelPath);
                onCompleted(vrmInstance.gameObject);
            }
            catch (Exception loadException)
            {
                Debug.LogException(loadException);
                onCompleted(null);
            }
        }

        private string ResolveModelPath()
        {
            string modelsDirectory = ModelsDirectory;
            if (!Directory.Exists(modelsDirectory)) return null;

            if (!string.IsNullOrEmpty(modelFileName))
            {
                string explicitPath = Path.Combine(modelsDirectory, modelFileName);
                return File.Exists(explicitPath) ? explicitPath : null;
            }

            string[] candidatePaths = Directory.GetFiles(modelsDirectory, "*.vrm");
            if (candidatePaths.Length == 0) return null;
            Array.Sort(candidatePaths, StringComparer.OrdinalIgnoreCase);
            return candidatePaths[0];
        }
    }
}
