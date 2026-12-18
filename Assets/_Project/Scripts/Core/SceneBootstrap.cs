using System;
using System.Collections.Generic;
using AnimeStudio.Core.Actors;
using AnimeStudio.Core.Events;
using AnimeStudio.Studio;
using UnityEngine;

namespace AnimeStudio.Core
{
    /// <summary>
    /// Entry point for the test stage. Builds the stage, sets up the orbit
    /// camera and spawns one actor. Model source priority:
    ///   1. actorPrefab, if assigned (e.g. a VRM prefab imported into Assets)
    ///   2. an ActorModelProvider on this GameObject (e.g. load a .vrm from StreamingAssets)
    ///   3. the procedural mannequin, so the scene always has someone in it
    /// </summary>
    public sealed class SceneBootstrap : MonoBehaviour
    {
        [Header("Actor")]
        [SerializeField] private string primaryActorId = "actorA";
        [SerializeField] private GameObject actorPrefab;
        [SerializeField] private ActorModelProvider modelProvider;
        [SerializeField, Range(0f, 85f)] private float relaxedArmAngle = 65f;

        [Header("Scene")]
        [SerializeField] private bool buildStageEnvironment = true;
        [SerializeField] private StudioOrbitCamera orbitCamera;

        [Header("Events (optional)")]
        [SerializeField] private ActorEventChannelSO actorSpawnedChannel;

        /// <summary>Model name that means the built-in placeholder mannequin.</summary>
        public const string MannequinModelName = "Mannequin";

        private ActorRig primaryActor;
        private string currentModelName;
        private int loadRequestId;

        public ActorRig PrimaryActor => primaryActor;
        public string CurrentModelName => currentModelName;
        public bool IsLoadingModel { get; private set; }

        /// <summary>Raised after a model switch finishes (the new actor is registered).</summary>
        public event Action<string> ModelChanged;

        /// <summary>Models the creator can switch between: the mannequin, then any the provider offers.</summary>
        public IReadOnlyList<string> AvailableModels
        {
            get
            {
                var names = new List<string> { MannequinModelName };
                ActorModelProvider provider = ResolveModelProvider();
                if (actorPrefab == null && provider != null) names.AddRange(provider.AvailableModels);
                return names;
            }
        }

        /// <summary>
        /// Replaces the primary actor with another model. The old actor stays until the new
        /// one has loaded, so customization can move across before it is destroyed.
        /// </summary>
        public void SwitchModel(string modelName)
        {
            if (string.IsNullOrEmpty(modelName) || modelName == currentModelName) return;

            int requestId = ++loadRequestId;
            if (modelName == MannequinModelName || ResolveModelProvider() == null)
            {
                ReplaceActor(ProceduralMannequinBuilder.Build(primaryActorId, transform).gameObject, MannequinModelName);
                return;
            }

            IsLoadingModel = true;
            modelProvider.LoadModel(modelName, modelRoot =>
            {
                if (requestId != loadRequestId)
                {
                    // A newer switch was requested while this one loaded.
                    if (modelRoot != null) Destroy(modelRoot);
                    return;
                }

                IsLoadingModel = false;
                if (modelRoot == null)
                {
                    Debug.LogWarning("[SceneBootstrap] Could not load model '" + modelName + "'. Keeping the current one.");
                    ModelChanged?.Invoke(currentModelName);
                    return;
                }

                modelRoot.transform.SetParent(transform, false);
                ReplaceActor(modelRoot, modelName);
            });
        }

        private void ReplaceActor(GameObject newActorRoot, string modelName)
        {
            IsLoadingModel = false;
            ActorRig previousActor = primaryActor;
            currentModelName = modelName;
            RegisterActor(newActorRoot, applyRelaxedPose: true);
            if (previousActor != null && previousActor != primaryActor) Destroy(previousActor.gameObject);
        }

        private ActorModelProvider ResolveModelProvider()
        {
            if (modelProvider == null) modelProvider = GetComponent<ActorModelProvider>();
            return modelProvider;
        }

        private void Start()
        {
            if (buildStageEnvironment)
            {
                StageEnvironmentBuilder.Build(transform);
            }

            EnsureOrbitCamera();

            if (actorPrefab != null)
            {
                RegisterActor(Instantiate(actorPrefab, transform), applyRelaxedPose: true);
                return;
            }

            if (ResolveModelProvider() != null)
            {
                IsLoadingModel = true;
                currentModelName = modelProvider.DefaultModelName;
                modelProvider.LoadModel(OnModelLoaded);
            }
            else
            {
                SpawnMannequin();
            }
        }

        private void OnModelLoaded(GameObject modelRoot)
        {
            IsLoadingModel = false;
            if (modelRoot == null)
            {
                SpawnMannequin();
                return;
            }

            modelRoot.transform.SetParent(transform, false);
            RegisterActor(modelRoot, applyRelaxedPose: true);
        }

        private void SpawnMannequin()
        {
            currentModelName = MannequinModelName;
            ActorRig mannequinRig = ProceduralMannequinBuilder.Build(primaryActorId, transform);
            RegisterActor(mannequinRig.gameObject, applyRelaxedPose: true);
        }

        private void RegisterActor(GameObject actorRoot, bool applyRelaxedPose)
        {
            primaryActor = actorRoot.GetComponent<ActorRig>();
            if (primaryActor == null)
            {
                primaryActor = actorRoot.AddComponent<ActorRig>();
                primaryActor.Initialize(primaryActorId, actorRoot.GetComponentInChildren<Animator>());
            }

            if (applyRelaxedPose)
            {
                primaryActor.ApplyRelaxedArmPose(relaxedArmAngle);
            }

            Vector3 focusOffset = primaryActor.GetFocusPoint() - primaryActor.transform.position;
            float frameDistance = Mathf.Max(1.2f, primaryActor.CalculateRendererBounds().size.y * 1.5f);
            orbitCamera.SetFocusTarget(primaryActor.transform, focusOffset, frameDistance);

            if (actorSpawnedChannel != null)
            {
                actorSpawnedChannel.Raise(primaryActor);
            }

            ModelChanged?.Invoke(currentModelName);
        }

        private void EnsureOrbitCamera()
        {
            if (orbitCamera != null) return;

            Camera sceneCamera = Camera.main;
            if (sceneCamera == null)
            {
                var cameraObject = new GameObject("StudioCamera") { tag = "MainCamera" };
                sceneCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            sceneCamera.nearClipPlane = 0.05f;
            sceneCamera.fieldOfView = 30f;
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = new Color(0.20f, 0.22f, 0.26f);

            orbitCamera = sceneCamera.GetComponent<StudioOrbitCamera>();
            if (orbitCamera == null)
            {
                orbitCamera = sceneCamera.gameObject.AddComponent<StudioOrbitCamera>();
            }
        }
    }
}
