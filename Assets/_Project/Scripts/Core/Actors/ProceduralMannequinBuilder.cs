using System.Collections.Generic;
using UnityEngine;

namespace AnimeStudio.Core.Actors
{
    /// <summary>
    /// Builds a neutral, faceless placeholder mannequin from primitives with a
    /// proper humanoid bone hierarchy and a runtime humanoid Avatar. It lets the
    /// test scene work before any real model is imported, and gives later
    /// steps (bone scaling, posing) a rig to test against.
    /// Built in a T-pose facing +Z; total height is about 1.6 m.
    /// </summary>
    public static class ProceduralMannequinBuilder
    {
        private readonly struct BoneDefinition
        {
            public readonly HumanBodyBones bone;
            public readonly HumanBodyBones parentBone;
            public readonly Vector3 localOffset;
            public readonly float segmentRadius;

            public BoneDefinition(HumanBodyBones bone, HumanBodyBones parentBone, Vector3 localOffset, float segmentRadius)
            {
                this.bone = bone;
                this.parentBone = parentBone;
                this.localOffset = localOffset;
                this.segmentRadius = segmentRadius;
            }
        }

        // Parent must appear before child. LastBone as parent means "attach to root".
        // segmentRadius is the radius of the capsule drawn from this bone to its child.
        private static readonly BoneDefinition[] BoneDefinitions =
        {
            new BoneDefinition(HumanBodyBones.Hips, HumanBodyBones.LastBone, new Vector3(0f, 0.86f, 0f), 0.095f),
            new BoneDefinition(HumanBodyBones.Spine, HumanBodyBones.Hips, new Vector3(0f, 0.09f, 0f), 0.085f),
            new BoneDefinition(HumanBodyBones.Chest, HumanBodyBones.Spine, new Vector3(0f, 0.12f, 0f), 0.095f),
            new BoneDefinition(HumanBodyBones.Neck, HumanBodyBones.Chest, new Vector3(0f, 0.20f, 0f), 0.035f),
            new BoneDefinition(HumanBodyBones.Head, HumanBodyBones.Neck, new Vector3(0f, 0.08f, 0f), 0f),

            new BoneDefinition(HumanBodyBones.LeftShoulder, HumanBodyBones.Chest, new Vector3(-0.03f, 0.17f, 0f), 0.04f),
            new BoneDefinition(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftShoulder, new Vector3(-0.11f, 0f, 0f), 0.038f),
            new BoneDefinition(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftUpperArm, new Vector3(-0.24f, 0f, 0f), 0.032f),
            new BoneDefinition(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, new Vector3(-0.22f, 0f, 0f), 0f),

            new BoneDefinition(HumanBodyBones.RightShoulder, HumanBodyBones.Chest, new Vector3(0.03f, 0.17f, 0f), 0.04f),
            new BoneDefinition(HumanBodyBones.RightUpperArm, HumanBodyBones.RightShoulder, new Vector3(0.11f, 0f, 0f), 0.038f),
            new BoneDefinition(HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm, new Vector3(0.24f, 0f, 0f), 0.032f),
            new BoneDefinition(HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, new Vector3(0.22f, 0f, 0f), 0f),

            new BoneDefinition(HumanBodyBones.LeftUpperLeg, HumanBodyBones.Hips, new Vector3(-0.085f, -0.05f, 0f), 0.055f),
            new BoneDefinition(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperLeg, new Vector3(0f, -0.38f, 0f), 0.045f),
            new BoneDefinition(HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg, new Vector3(0f, -0.38f, 0f), 0.035f),
            new BoneDefinition(HumanBodyBones.LeftToes, HumanBodyBones.LeftFoot, new Vector3(0f, -0.04f, 0.11f), 0f),

            new BoneDefinition(HumanBodyBones.RightUpperLeg, HumanBodyBones.Hips, new Vector3(0.085f, -0.05f, 0f), 0.055f),
            new BoneDefinition(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightUpperLeg, new Vector3(0f, -0.38f, 0f), 0.045f),
            new BoneDefinition(HumanBodyBones.RightFoot, HumanBodyBones.RightLowerLeg, new Vector3(0f, -0.38f, 0f), 0.035f),
            new BoneDefinition(HumanBodyBones.RightToes, HumanBodyBones.RightFoot, new Vector3(0f, -0.04f, 0.11f), 0f),
        };

        private const float HeadRadius = 0.115f;
        private const float HandRadius = 0.04f;

        public static ActorRig Build(string actorId, Transform parent)
        {
            var actorRoot = new GameObject("Mannequin_" + actorId);
            actorRoot.transform.SetParent(parent, false);

            Material bodyMaterial = RuntimeMaterialFactory.CreateLit(new Color(0.86f, 0.84f, 0.82f), 0.3f);
            Material jointMaterial = RuntimeMaterialFactory.CreateLit(new Color(0.55f, 0.58f, 0.66f), 0.3f);

            var boneTransforms = new Dictionary<HumanBodyBones, Transform>(BoneDefinitions.Length);
            foreach (BoneDefinition definition in BoneDefinitions)
            {
                Transform parentTransform = definition.parentBone == HumanBodyBones.LastBone
                    ? actorRoot.transform
                    : boneTransforms[definition.parentBone];

                var boneObject = new GameObject(definition.bone.ToString());
                boneObject.transform.SetParent(parentTransform, false);
                boneObject.transform.localPosition = definition.localOffset;
                boneTransforms[definition.bone] = boneObject.transform;
            }

            // Draw a capsule from each bone to its first child, plus a joint sphere.
            foreach (BoneDefinition definition in BoneDefinitions)
            {
                Transform boneTransform = boneTransforms[definition.bone];
                if (definition.segmentRadius > 0f && TryFindChildOffset(definition.bone, out Vector3 childOffset))
                {
                    CreateSegment(boneTransform, childOffset, definition.segmentRadius, bodyMaterial);
                    CreateSphere(boneTransform, Vector3.zero, definition.segmentRadius * 1.05f, jointMaterial);
                }
            }

            CreateSphere(boneTransforms[HumanBodyBones.Head], new Vector3(0f, 0.11f, 0.01f), HeadRadius, bodyMaterial);
            CreateSphere(boneTransforms[HumanBodyBones.LeftHand], new Vector3(-0.04f, 0f, 0f), HandRadius, jointMaterial);
            CreateSphere(boneTransforms[HumanBodyBones.RightHand], new Vector3(0.04f, 0f, 0f), HandRadius, jointMaterial);

            Animator animator = actorRoot.AddComponent<Animator>();
            animator.avatar = BuildHumanoidAvatar(actorRoot, boneTransforms);

            ActorRig actorRig = actorRoot.AddComponent<ActorRig>();
            actorRig.Initialize(actorId, animator);
            foreach (KeyValuePair<HumanBodyBones, Transform> boneEntry in boneTransforms)
            {
                actorRig.RegisterBone(boneEntry.Key, boneEntry.Value);
            }

            return actorRig;
        }

        private static bool TryFindChildOffset(HumanBodyBones bone, out Vector3 childOffset)
        {
            foreach (BoneDefinition definition in BoneDefinitions)
            {
                if (definition.parentBone == bone)
                {
                    childOffset = definition.localOffset;
                    return true;
                }
            }
            childOffset = Vector3.zero;
            return false;
        }

        private static void CreateSegment(Transform boneTransform, Vector3 localEnd, float radius, Material material)
        {
            GameObject segment = CreateVisualPrimitive(PrimitiveType.Capsule, boneTransform, material);
            float segmentLength = localEnd.magnitude;
            segment.transform.localPosition = localEnd * 0.5f;
            segment.transform.localRotation = Quaternion.FromToRotation(Vector3.up, localEnd.normalized);
            // Unity capsule: height 2, radius 0.5 along Y.
            segment.transform.localScale = new Vector3(radius * 2f, segmentLength * 0.5f, radius * 2f);
        }

        private static void CreateSphere(Transform boneTransform, Vector3 localPosition, float radius, Material material)
        {
            GameObject sphere = CreateVisualPrimitive(PrimitiveType.Sphere, boneTransform, material);
            sphere.transform.localPosition = localPosition;
            sphere.transform.localScale = Vector3.one * (radius * 2f);
        }

        private static GameObject CreateVisualPrimitive(PrimitiveType primitiveType, Transform parentBone, Material material)
        {
            GameObject visual = GameObject.CreatePrimitive(primitiveType);
            visual.name = "Visual_" + primitiveType;
            Object.Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(parentBone, false);
            visual.GetComponent<Renderer>().sharedMaterial = material;
            return visual;
        }

        private static Avatar BuildHumanoidAvatar(GameObject actorRoot, Dictionary<HumanBodyBones, Transform> boneTransforms)
        {
            var humanBones = new List<HumanBone>(boneTransforms.Count);
            var skeletonBones = new List<SkeletonBone>(boneTransforms.Count + 1)
            {
                ToSkeletonBone(actorRoot.transform)
            };

            foreach (BoneDefinition definition in BoneDefinitions)
            {
                Transform boneTransform = boneTransforms[definition.bone];
                skeletonBones.Add(ToSkeletonBone(boneTransform));

                var humanBone = new HumanBone
                {
                    boneName = boneTransform.name,
                    humanName = HumanTrait.BoneName[(int)definition.bone],
                    limit = new HumanLimit { useDefaultValues = true }
                };
                humanBones.Add(humanBone);
            }

            var humanDescription = new HumanDescription
            {
                human = humanBones.ToArray(),
                skeleton = skeletonBones.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };

            Avatar avatar = AvatarBuilder.BuildHumanAvatar(actorRoot, humanDescription);
            avatar.name = actorRoot.name + "_Avatar";
            if (!avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning("[ProceduralMannequinBuilder] Humanoid avatar build failed; bones are still registered on ActorRig.");
            }
            return avatar;
        }

        private static SkeletonBone ToSkeletonBone(Transform boneTransform)
        {
            return new SkeletonBone
            {
                name = boneTransform.name,
                position = boneTransform.localPosition,
                rotation = boneTransform.localRotation,
                scale = boneTransform.localScale
            };
        }
    }
}
