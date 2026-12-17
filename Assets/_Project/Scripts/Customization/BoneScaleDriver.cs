using System;
using System.Collections.Generic;
using AnimeStudio.Core.Actors;
using AnimeStudio.Data;
using UnityEngine;

namespace AnimeStudio.Customization
{
    /// <summary>
    /// Turns body sliders (and the bone-driven part of the face sliders) into
    /// bone position and scale changes on an <see cref="ActorRig"/>.
    ///
    /// Lengths (neck, arms, legs, shoulder width) move child bones along their
    /// rest offset, which is safe under any later pose. Widths (chest, waist,
    /// hips, face) scale a torso bone in actor-aligned axes and counter-scale its
    /// humanoid children so the effect stays local. Rotations are never touched,
    /// so posing (step 4) composes with customization.
    ///
    /// Works on the rest values captured at <see cref="Bind"/>; every Apply
    /// starts from them, so applying twice gives the same result.
    /// </summary>
    public sealed class BoneScaleDriver
    {
        private const int BoneCount = (int)HumanBodyBones.LastBone;
        private const int NoParentBone = -1;

        // Face bone fallback ranges (used when the model has eye / jaw bones).
        private const float MinEyeScale = 0.7f;
        private const float MaxEyeScale = 1.3f;
        private const float MaxEyeSpacingOffset = 0.012f;
        private const float MaxEyeHeightOffset = 0.01f;
        private const float MinFaceWidth = 0.92f;
        private const float MaxFaceWidth = 1.08f;
        private const float MinJawWidth = 0.85f;
        private const float MaxJawWidth = 1.15f;

        private readonly Transform[] boneTransforms = new Transform[BoneCount];
        private readonly Vector3[] restLocalPositions = new Vector3[BoneCount];
        private readonly Vector3[] restLocalScales = new Vector3[BoneCount];
        private readonly int[] parentBoneIndices = new int[BoneCount];
        private readonly Vector3[] ownScaleFactors = new Vector3[BoneCount];
        private readonly bool[] compensatesChildren = new bool[BoneCount];

        private ActorRig actorRig;
        private Vector3 restRootScale = Vector3.one;
        private float restLegLength;

        public bool IsBound => actorRig != null;

        /// <summary>Captures the rest pose. Call once per actor, before any customization.</summary>
        public void Bind(ActorRig rig)
        {
            actorRig = rig;
            restRootScale = rig.transform.localScale;

            for (int boneIndex = 0; boneIndex < BoneCount; boneIndex++)
            {
                Transform boneTransform = rig.GetBone((HumanBodyBones)boneIndex);
                boneTransforms[boneIndex] = boneTransform;
                parentBoneIndices[boneIndex] = NoParentBone;
                compensatesChildren[boneIndex] = false;
                if (boneTransform == null) continue;

                restLocalPositions[boneIndex] = boneTransform.localPosition;
                restLocalScales[boneIndex] = boneTransform.localScale;
            }

            for (int boneIndex = 0; boneIndex < BoneCount; boneIndex++)
            {
                if (boneTransforms[boneIndex] == null) continue;
                parentBoneIndices[boneIndex] = FindBoneIndex(boneTransforms[boneIndex].parent);
            }

            // Torso width changes must not leak into limbs and head.
            compensatesChildren[(int)HumanBodyBones.Hips] = true;
            compensatesChildren[(int)HumanBodyBones.Spine] = true;
            compensatesChildren[(int)HumanBodyBones.Chest] = true;
            compensatesChildren[(int)HumanBodyBones.UpperChest] = true;

            restLegLength = MeasureLegLength();
        }

        public void Apply(CharacterProfileData profile)
        {
            if (actorRig == null) return;

            BodyProportionData body = profile.bodyProportions;
            FaceProportionData face = profile.faceProportions;

            RestoreRestPose();

            actorRig.transform.localScale = restRootScale * body.heightScale;

            // Lengths: move child bones along their rest offsets.
            ScaleOffset(HumanBodyBones.Head, body.neckLength);
            ScaleOffset(HumanBodyBones.LeftUpperArm, body.shoulderWidth);
            ScaleOffset(HumanBodyBones.RightUpperArm, body.shoulderWidth);
            ScaleOffset(HumanBodyBones.LeftLowerArm, body.armLength);
            ScaleOffset(HumanBodyBones.LeftHand, body.armLength);
            ScaleOffset(HumanBodyBones.RightLowerArm, body.armLength);
            ScaleOffset(HumanBodyBones.RightHand, body.armLength);
            ScaleOffset(HumanBodyBones.LeftLowerLeg, body.legLength);
            ScaleOffset(HumanBodyBones.LeftFoot, body.legLength);
            ScaleOffset(HumanBodyBones.RightLowerLeg, body.legLength);
            ScaleOffset(HumanBodyBones.RightFoot, body.legLength);

            // Widths: actor-aligned (width, height, depth) factors per bone.
            float faceWidthFactor = Mathf.Lerp(MinFaceWidth, MaxFaceWidth, face.faceWidth);
            SetOwnScale(HumanBodyBones.Head, new Vector3(body.headScale * faceWidthFactor, body.headScale, body.headScale));
            SetOwnScale(HumanBodyBones.Hips, new Vector3(body.hipWidth, 1f, Mathf.Lerp(1f, body.hipWidth, 0.5f)));
            SetOwnScale(HumanBodyBones.Spine, new Vector3(body.waistWidth, 1f, Mathf.Lerp(1f, body.waistWidth, 0.5f)));
            HumanBodyBones chestBone = boneTransforms[(int)HumanBodyBones.UpperChest] != null
                ? HumanBodyBones.UpperChest
                : HumanBodyBones.Chest;
            SetOwnScale(chestBone, new Vector3(Mathf.Lerp(1f, body.chestScale, 0.6f), 1f, body.chestScale));

            float jawWidthFactor = Mathf.Lerp(MinJawWidth, MaxJawWidth, face.jawWidth);
            SetOwnScale(HumanBodyBones.Jaw, new Vector3(jawWidthFactor, 1f, 1f));

            float eyeScale = Mathf.Lerp(MinEyeScale, MaxEyeScale, face.eyeSize);
            SetOwnScale(HumanBodyBones.LeftEye, new Vector3(eyeScale, eyeScale, eyeScale));
            SetOwnScale(HumanBodyBones.RightEye, new Vector3(eyeScale, eyeScale, eyeScale));

            float spacingOffset = (face.eyeSpacing - 0.5f) * 2f * MaxEyeSpacingOffset;
            float heightOffset = (face.eyeHeight - 0.5f) * 2f * MaxEyeHeightOffset;
            OffsetInActorAxes(HumanBodyBones.LeftEye, new Vector3(-spacingOffset, heightOffset, 0f));
            OffsetInActorAxes(HumanBodyBones.RightEye, new Vector3(spacingOffset, heightOffset, 0f));

            ApplyBoneOverrides(profile.boneOverrides);
            WriteScales();
            KeepFeetGrounded(body.legLength);

            actorRig.NotifyProportionsChanged();
        }

        private void RestoreRestPose()
        {
            for (int boneIndex = 0; boneIndex < BoneCount; boneIndex++)
            {
                ownScaleFactors[boneIndex] = Vector3.one;
                Transform boneTransform = boneTransforms[boneIndex];
                if (boneTransform == null) continue;
                boneTransform.localPosition = restLocalPositions[boneIndex];
                boneTransform.localScale = restLocalScales[boneIndex];
            }
        }

        private void ScaleOffset(HumanBodyBones bone, float lengthFactor)
        {
            Transform boneTransform = boneTransforms[(int)bone];
            if (boneTransform == null) return;
            boneTransform.localPosition = restLocalPositions[(int)bone] * lengthFactor;
        }

        private void SetOwnScale(HumanBodyBones bone, Vector3 actorAxisFactors)
        {
            if (boneTransforms[(int)bone] == null) return;
            Vector3 localFactors = ActorAxisFactorsToLocal(actorRig.GetRestAlignment(bone), actorAxisFactors);
            ownScaleFactors[(int)bone] = Vector3.Scale(ownScaleFactors[(int)bone], localFactors);
        }

        /// <summary>Adds an offset given in actor axes (metres at rest scale) to a bone's local position.</summary>
        private void OffsetInActorAxes(HumanBodyBones bone, Vector3 actorAxisOffset)
        {
            Transform boneTransform = boneTransforms[(int)bone];
            if (boneTransform == null || actorAxisOffset == Vector3.zero) return;

            int parentIndex = parentBoneIndices[(int)bone];
            Vector3 parentLocalOffset;
            if (parentIndex != NoParentBone)
            {
                // Pose-independent: use the parent's rest alignment, then undo its rest scale.
                Vector3 alignedOffset = actorRig.GetRestAlignment((HumanBodyBones)parentIndex) * actorAxisOffset;
                parentLocalOffset = DivideSafe(alignedOffset, restLocalScales[parentIndex]);
            }
            else
            {
                Vector3 worldOffset = actorRig.transform.TransformVector(actorAxisOffset);
                parentLocalOffset = boneTransform.parent.InverseTransformVector(worldOffset);
            }
            boneTransform.localPosition += parentLocalOffset;
        }

        private void ApplyBoneOverrides(List<BoneOverrideEntry> boneOverrides)
        {
            if (boneOverrides == null) return;
            for (int overrideIndex = 0; overrideIndex < boneOverrides.Count; overrideIndex++)
            {
                BoneOverrideEntry boneOverride = boneOverrides[overrideIndex];
                if (boneOverride == null || string.IsNullOrEmpty(boneOverride.boneName)) continue;
                if (!Enum.TryParse(boneOverride.boneName, out HumanBodyBones bone) || bone == HumanBodyBones.LastBone) continue;
                if (boneTransforms[(int)bone] == null) continue;

                SetOwnScale(bone, boneOverride.scale);
                OffsetInActorAxes(bone, boneOverride.positionOffset);
            }
        }

        /// <summary>localScale = rest × own factors ÷ parent's factors (for torso bones that compensate).</summary>
        private void WriteScales()
        {
            for (int boneIndex = 0; boneIndex < BoneCount; boneIndex++)
            {
                Transform boneTransform = boneTransforms[boneIndex];
                if (boneTransform == null) continue;

                Vector3 finalScale = Vector3.Scale(restLocalScales[boneIndex], ownScaleFactors[boneIndex]);

                int parentIndex = parentBoneIndices[boneIndex];
                if (parentIndex != NoParentBone && compensatesChildren[parentIndex] &&
                    ownScaleFactors[parentIndex] != Vector3.one)
                {
                    Vector3 parentFactorsInChildAxes =
                        ParentFactorsToChildAxes(boneTransform.localRotation, ownScaleFactors[parentIndex]);
                    finalScale = DivideSafe(finalScale, parentFactorsInChildAxes);
                }

                boneTransform.localScale = finalScale;
            }
        }

        /// <summary>Raises the hips so longer or shorter legs keep the feet on the floor.</summary>
        private void KeepFeetGrounded(float legLengthFactor)
        {
            Transform hips = boneTransforms[(int)HumanBodyBones.Hips];
            if (hips == null || restLegLength <= 0f) return;

            float heightDelta = restLegLength * (legLengthFactor - 1f);
            if (Mathf.Approximately(heightDelta, 0f)) return;

            Vector3 worldDelta = actorRig.transform.TransformVector(Vector3.up * heightDelta);
            hips.position += worldDelta;
        }

        /// <summary>Leg length (hip joint to ankle) in actor-local units, from the rest pose.</summary>
        private float MeasureLegLength()
        {
            Transform upperLeg = boneTransforms[(int)HumanBodyBones.LeftUpperLeg];
            Transform lowerLeg = boneTransforms[(int)HumanBodyBones.LeftLowerLeg];
            Transform foot = boneTransforms[(int)HumanBodyBones.LeftFoot];
            if (upperLeg == null || lowerLeg == null || foot == null) return 0f;

            float worldLength = Vector3.Distance(upperLeg.position, lowerLeg.position) +
                                Vector3.Distance(lowerLeg.position, foot.position);
            float rootScale = actorRig.transform.lossyScale.y;
            return rootScale > 1e-5f ? worldLength / rootScale : worldLength;
        }

        private int FindBoneIndex(Transform candidate)
        {
            if (candidate == null) return NoParentBone;
            for (int boneIndex = 0; boneIndex < BoneCount; boneIndex++)
            {
                if (boneTransforms[boneIndex] == candidate) return boneIndex;
            }
            return NoParentBone;
        }

        /// <summary>
        /// Converts per-actor-axis factors into per-local-axis factors. Each local axis
        /// takes a weighted mix of the actor axes it lines up with (weights sum to 1),
        /// which is exact for axis-aligned bones and a smooth approximation otherwise.
        /// </summary>
        private static Vector3 ActorAxisFactorsToLocal(Quaternion restAlignment, Vector3 actorAxisFactors)
        {
            Vector3 actorRightInLocal = restAlignment * Vector3.right;
            Vector3 actorUpInLocal = restAlignment * Vector3.up;
            Vector3 actorForwardInLocal = restAlignment * Vector3.forward;

            return new Vector3(
                MixFactors(actorRightInLocal.x, actorUpInLocal.x, actorForwardInLocal.x, actorAxisFactors),
                MixFactors(actorRightInLocal.y, actorUpInLocal.y, actorForwardInLocal.y, actorAxisFactors),
                MixFactors(actorRightInLocal.z, actorUpInLocal.z, actorForwardInLocal.z, actorAxisFactors));
        }

        private static Vector3 ParentFactorsToChildAxes(Quaternion childLocalRotation, Vector3 parentFactors)
        {
            Vector3 childXInParent = childLocalRotation * Vector3.right;
            Vector3 childYInParent = childLocalRotation * Vector3.up;
            Vector3 childZInParent = childLocalRotation * Vector3.forward;

            return new Vector3(
                MixFactors(childXInParent.x, childXInParent.y, childXInParent.z, parentFactors),
                MixFactors(childYInParent.x, childYInParent.y, childYInParent.z, parentFactors),
                MixFactors(childZInParent.x, childZInParent.y, childZInParent.z, parentFactors));
        }

        private static float MixFactors(float weightX, float weightY, float weightZ, Vector3 factors)
        {
            return weightX * weightX * factors.x + weightY * weightY * factors.y + weightZ * weightZ * factors.z;
        }

        private static Vector3 DivideSafe(Vector3 numerator, Vector3 denominator)
        {
            return new Vector3(
                Mathf.Abs(denominator.x) > 1e-5f ? numerator.x / denominator.x : numerator.x,
                Mathf.Abs(denominator.y) > 1e-5f ? numerator.y / denominator.y : numerator.y,
                Mathf.Abs(denominator.z) > 1e-5f ? numerator.z / denominator.z : numerator.z);
        }
    }
}
