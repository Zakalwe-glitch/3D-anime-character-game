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

        private ActorRig primaryActor;

        public ActorRig PrimaryActor => primaryActor;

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

            if (modelProvider == null)
            {
                modelProvider = GetComponent<ActorModelProvider>();
            }

            if (modelProvider != null)
            {
                modelProvider.LoadModel(OnModelLoaded);
            }
            else
            {
                SpawnMannequin();
            }
        }

        private void OnModelLoaded(GameObject modelRoot)
        {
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
