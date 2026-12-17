using System;
using UnityEngine;

namespace AnimeStudio.Core.Actors
{
    /// <summary>
    /// Runtime handle for one character in the scene. Caches humanoid bone
    /// transforms so customization (bone scale) and studio posing (FK/IK) can
    /// address bones by <see cref="HumanBodyBones"/> without searching the hierarchy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActorRig : MonoBehaviour
    {
        [SerializeField] private string actorId = "actorA";
        [SerializeField] private Animator actorAnimator;

        private readonly Transform[] boneCache = new Transform[(int)HumanBodyBones.LastBone];
        // Per bone: rotation from the bone's own frame to an actor-aligned frame,
        // captured in the rest pose (T-pose) when the bone is registered.
        private readonly Quaternion[] restAlignmentCache = new Quaternion[(int)HumanBodyBones.LastBone];
        private Renderer[] rendererCache;

        /// <summary>Raised after bone lengths or scales are changed by customization.</summary>
        public event Action ProportionsChanged;

        public string ActorId => actorId;
        public Animator ActorAnimator => actorAnimator;

        private void Awake()
        {
            // Actors instantiated from a prefab arrive with the Animator already assigned.
            if (actorAnimator != null)
            {
                RebuildBoneCache();
            }
        }

        public void Initialize(string newActorId, Animator animator)
        {
            actorId = newActorId;
            actorAnimator = animator;
            RebuildBoneCache();
        }

        /// <summary>Re-reads bones from the Animator's humanoid avatar, if it has one.</summary>
        public void RebuildBoneCache()
        {
            rendererCache = GetComponentsInChildren<Renderer>();

            if (actorAnimator == null || !actorAnimator.isHuman)
            {
                return;
            }

            for (int boneIndex = 0; boneIndex < boneCache.Length; boneIndex++)
            {
                StoreBone(boneIndex, actorAnimator.GetBoneTransform((HumanBodyBones)boneIndex));
            }
        }

        /// <summary>Re-collects renderers, e.g. after equipment is added or removed.</summary>
        public void RefreshRendererCache()
        {
            rendererCache = GetComponentsInChildren<Renderer>();
        }

        /// <summary>
        /// Manually register a bone (used by rigs without a humanoid avatar).
        /// Call while the actor is still in its rest pose.
        /// </summary>
        public void RegisterBone(HumanBodyBones bone, Transform boneTransform)
        {
            StoreBone((int)bone, boneTransform);
        }

        private void StoreBone(int boneIndex, Transform boneTransform)
        {
            boneCache[boneIndex] = boneTransform;
            restAlignmentCache[boneIndex] = boneTransform != null
                ? Quaternion.Inverse(boneTransform.rotation) * transform.rotation
                : Quaternion.identity;
        }

        /// <summary>
        /// Rotation (bone local space) that maps actor axes onto the bone as it was
        /// in the rest pose. Lets customization and equipment use one set of axes
        /// (X = actor right, Y = up, Z = forward) whatever the model's bone orientations are.
        /// </summary>
        public Quaternion GetRestAlignment(HumanBodyBones bone)
        {
            int boneIndex = (int)bone;
            return boneIndex >= 0 && boneIndex < restAlignmentCache.Length
                ? restAlignmentCache[boneIndex]
                : Quaternion.identity;
        }

        /// <summary>
        /// World rotation of the bone's actor-aligned frame. Equals the actor rotation
        /// in the rest pose and follows the bone when it is posed.
        /// </summary>
        public Quaternion GetAlignedBoneRotation(HumanBodyBones bone)
        {
            Transform boneTransform = GetBone(bone);
            return boneTransform != null ? boneTransform.rotation * GetRestAlignment(bone) : transform.rotation;
        }

        public Transform GetBone(HumanBodyBones bone)
        {
            int boneIndex = (int)bone;
            return boneIndex >= 0 && boneIndex < boneCache.Length ? boneCache[boneIndex] : null;
        }

        public void NotifyProportionsChanged()
        {
            ProportionsChanged?.Invoke();
        }

        /// <summary>World-space bounds of every renderer on the actor.</summary>
        public Bounds CalculateRendererBounds()
        {
            if (rendererCache == null || rendererCache.Length == 0)
            {
                return new Bounds(transform.position + Vector3.up, Vector3.one);
            }

            Bounds combinedBounds = rendererCache[0].bounds;
            for (int rendererIndex = 1; rendererIndex < rendererCache.Length; rendererIndex++)
            {
                combinedBounds.Encapsulate(rendererCache[rendererIndex].bounds);
            }
            return combinedBounds;
        }

        /// <summary>Point the camera should orbit: upper chest height, or bounds centre.</summary>
        public Vector3 GetFocusPoint()
        {
            Transform chestBone = GetBone(HumanBodyBones.UpperChest);
            if (chestBone == null) chestBone = GetBone(HumanBodyBones.Chest);
            if (chestBone == null) chestBone = GetBone(HumanBodyBones.Spine);
            return chestBone != null ? chestBone.position : CalculateRendererBounds().center;
        }

        /// <summary>
        /// Rotates the upper arms down from a T-pose into a relaxed standing pose.
        /// Assumes the actor faces +Z with arms along the X axis, which holds for
        /// VRM models and the procedural mannequin.
        /// </summary>
        public void ApplyRelaxedArmPose(float armLowerAngle)
        {
            Vector3 forwardAxis = transform.forward;

            Transform leftUpperArm = GetBone(HumanBodyBones.LeftUpperArm);
            if (leftUpperArm != null)
            {
                leftUpperArm.rotation = Quaternion.AngleAxis(armLowerAngle, forwardAxis) * leftUpperArm.rotation;
            }

            Transform rightUpperArm = GetBone(HumanBodyBones.RightUpperArm);
            if (rightUpperArm != null)
            {
                rightUpperArm.rotation = Quaternion.AngleAxis(-armLowerAngle, forwardAxis) * rightUpperArm.rotation;
            }
        }
    }
}
