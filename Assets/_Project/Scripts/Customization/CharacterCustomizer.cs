using AnimeStudio.Core.Actors;
using AnimeStudio.Core.Events;
using AnimeStudio.Data;
using UnityEngine;

namespace AnimeStudio.Customization
{
    /// <summary>
    /// Owns the active <see cref="CharacterProfileData"/> for one actor and keeps
    /// the actor in sync with it. The creator UI never touches this component:
    /// it edits the profile it receives on <see cref="activeProfileChannel"/>
    /// and reports edits on <see cref="profileChangedChannel"/>.
    ///
    /// Channels:
    ///   actorSpawnedChannel    in   bind to the spawned actor
    ///   profileChangedChannel  in   the active profile was edited in place (scope says what)
    ///   profileLoadChannel     in   replace the active profile with a copy of the payload
    ///   activeProfileChannel   out  the active profile instance changed or was replaced
    /// </summary>
    public sealed class CharacterCustomizer : MonoBehaviour
    {
        [Header("Content")]
        [SerializeField] private CustomizationCatalogSO catalog;
        [Tooltip("Profile applied when the actor first spawns. Empty = default proportions.")]
        [SerializeField] private CharacterPresetSO startingPreset;

        [Header("Event channels")]
        [SerializeField] private ActorEventChannelSO actorSpawnedChannel;
        [SerializeField] private ProfileChangeEventChannelSO profileChangedChannel;
        [SerializeField] private CharacterProfileEventChannelSO profileLoadChannel;
        [SerializeField] private CharacterProfileEventChannelSO activeProfileChannel;

        [Header("Target (optional)")]
        [Tooltip("Only customize this actor id. Empty = first actor that spawns.")]
        [SerializeField] private string targetActorId = "";

        private readonly BoneScaleDriver boneScaleDriver = new BoneScaleDriver();
        private readonly BlendshapeDriver blendshapeDriver = new BlendshapeDriver();
        private readonly MaterialColorDriver materialColorDriver = new MaterialColorDriver();
        private readonly WardrobeController wardrobeController = new WardrobeController();

        private CharacterProfileData activeProfile;
        private ActorRig boundActor;

        public CharacterProfileData ActiveProfile => activeProfile;
        public ActorRig BoundActor => boundActor;
        public CustomizationCatalogSO Catalog => catalog;

        private void Awake()
        {
            activeProfile = startingPreset != null ? startingPreset.CreateProfileCopy() : new CharacterProfileData();
            activeProfile.EnsureInitialized();
        }

        private void OnEnable()
        {
            if (actorSpawnedChannel != null) actorSpawnedChannel.OnRaised += HandleActorSpawned;
            if (profileChangedChannel != null) profileChangedChannel.OnRaised += HandleProfileChanged;
            if (profileLoadChannel != null) profileLoadChannel.OnRaised += LoadProfile;
        }

        private void OnDisable()
        {
            if (actorSpawnedChannel != null) actorSpawnedChannel.OnRaised -= HandleActorSpawned;
            if (profileChangedChannel != null) profileChangedChannel.OnRaised -= HandleProfileChanged;
            if (profileLoadChannel != null) profileLoadChannel.OnRaised -= LoadProfile;
        }

        /// <summary>Binds to an actor directly (for code that spawns actors without the channel).</summary>
        public void BindActor(ActorRig actorRig)
        {
            if (actorRig == null) return;

            boundActor = actorRig;
            boneScaleDriver.Bind(actorRig);
            materialColorDriver.BindBaseModel(actorRig.gameObject, catalog);
            wardrobeController.Bind(actorRig);
            blendshapeDriver.Bind(actorRig);

            ApplyScope(ProfileChangeScope.All);
            PublishActiveProfile();
        }

        /// <summary>
        /// Replaces the active profile with a validated copy of <paramref name="profile"/>.
        /// Used by presets, randomize and (step 3) PNG card loading.
        /// </summary>
        public void LoadProfile(CharacterProfileData profile)
        {
            if (profile == null) return;

            // Copy into the existing instance so anything holding a reference stays valid.
            activeProfile.CopyFrom(profile);
            activeProfile.EnsureInitialized();
            ProportionRanges.ClampProfile(activeProfile);

            ApplyScope(ProfileChangeScope.All);
            PublishActiveProfile();
        }

        /// <summary>Independent copy of the current profile (for saving cards or scenes).</summary>
        public CharacterProfileData CreateProfileSnapshot()
        {
            return activeProfile.Clone();
        }

        private void HandleActorSpawned(ActorRig actorRig)
        {
            if (!string.IsNullOrEmpty(targetActorId) && actorRig.ActorId != targetActorId) return;
            // Without a target id, stay on the first actor unless this one replaces it (same id).
            if (boundActor != null && string.IsNullOrEmpty(targetActorId) &&
                actorRig != boundActor && actorRig.ActorId != boundActor.ActorId) return;
            BindActor(actorRig);
        }

        private void HandleProfileChanged(ProfileChangeScope scope)
        {
            ApplyScope(scope);
        }

        private void ApplyScope(ProfileChangeScope scope)
        {
            if (boundActor == null) return;

            bool rebindBlendshapes = false;
            if ((scope & ProfileChangeScope.Equipment) != 0)
            {
                bool equipmentChanged = wardrobeController.Synchronize(activeProfile, catalog, materialColorDriver);
                if (equipmentChanged)
                {
                    // New parts need the current proportions, colours and blendshapes too.
                    scope |= ProfileChangeScope.Body | ProfileChangeScope.Face | ProfileChangeScope.Colors;
                    rebindBlendshapes = true;
                }
            }

            if (rebindBlendshapes)
            {
                blendshapeDriver.Bind(boundActor);
            }

            if ((scope & (ProfileChangeScope.Body | ProfileChangeScope.Face)) != 0)
            {
                boneScaleDriver.Apply(activeProfile);
            }

            if ((scope & ProfileChangeScope.Face) != 0)
            {
                BlendshapeMapSO blendshapeMap = catalog != null ? catalog.FindBlendshapeMap(activeProfile.baseModelId) : null;
                blendshapeDriver.Apply(activeProfile, blendshapeMap);
            }

            if ((scope & ProfileChangeScope.Colors) != 0)
            {
                materialColorDriver.Apply(activeProfile);
            }
        }

        private void PublishActiveProfile()
        {
            if (activeProfileChannel != null) activeProfileChannel.Raise(activeProfile);
        }
    }
}
