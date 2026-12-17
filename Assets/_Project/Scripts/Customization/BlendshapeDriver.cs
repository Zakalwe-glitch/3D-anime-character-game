using System.Collections.Generic;
using AnimeStudio.Core.Actors;
using AnimeStudio.Data;
using UnityEngine;

namespace AnimeStudio.Customization
{
    /// <summary>
    /// Drives blendshape weights on every SkinnedMeshRenderer of an actor from
    /// the face sliders (through a <see cref="BlendshapeMapSO"/>) and from raw
    /// <see cref="BlendshapeEntry"/> values in the profile. Shapes this driver
    /// stops using are put back to the weight they had when bound.
    /// </summary>
    public sealed class BlendshapeDriver
    {
        private readonly struct BlendshapeTarget
        {
            public readonly SkinnedMeshRenderer meshRenderer;
            public readonly int blendshapeIndex;
            public readonly float initialWeight;

            public BlendshapeTarget(SkinnedMeshRenderer meshRenderer, int blendshapeIndex, float initialWeight)
            {
                this.meshRenderer = meshRenderer;
                this.blendshapeIndex = blendshapeIndex;
                this.initialWeight = initialWeight;
            }
        }

        private readonly Dictionary<string, List<BlendshapeTarget>> targetsByName =
            new Dictionary<string, List<BlendshapeTarget>>();
        private readonly Dictionary<string, float> pendingWeights = new Dictionary<string, float>();
        private readonly HashSet<string> drivenNames = new HashSet<string>();
        private readonly List<string> releasedNames = new List<string>();

        public int BlendshapeCount => targetsByName.Count;

        /// <summary>Indexes every blendshape on the actor by name. Call again after equipment changes.</summary>
        public void Bind(ActorRig rig)
        {
            RestoreDrivenShapes();
            targetsByName.Clear();
            drivenNames.Clear();

            SkinnedMeshRenderer[] meshRenderers = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer meshRenderer in meshRenderers)
            {
                Mesh sharedMesh = meshRenderer.sharedMesh;
                if (sharedMesh == null) continue;

                for (int shapeIndex = 0; shapeIndex < sharedMesh.blendShapeCount; shapeIndex++)
                {
                    string shapeName = sharedMesh.GetBlendShapeName(shapeIndex);
                    if (!targetsByName.TryGetValue(shapeName, out List<BlendshapeTarget> targets))
                    {
                        targets = new List<BlendshapeTarget>(1);
                        targetsByName.Add(shapeName, targets);
                    }
                    targets.Add(new BlendshapeTarget(meshRenderer, shapeIndex, meshRenderer.GetBlendShapeWeight(shapeIndex)));
                }
            }
        }

        public void Apply(CharacterProfileData profile, BlendshapeMapSO blendshapeMap)
        {
            pendingWeights.Clear();

            if (blendshapeMap != null)
            {
                IReadOnlyList<BlendshapeMapSO.FaceBlendshapeBinding> bindings = blendshapeMap.Bindings;
                for (int bindingIndex = 0; bindingIndex < bindings.Count; bindingIndex++)
                {
                    BlendshapeMapSO.FaceBlendshapeBinding binding = bindings[bindingIndex];
                    float sliderValue = profile.faceProportions.GetValue(binding.faceProportion);
                    float decreaseWeight = Mathf.Clamp01((0.5f - sliderValue) * 2f) * binding.maxWeight;
                    float increaseWeight = Mathf.Clamp01((sliderValue - 0.5f) * 2f) * binding.maxWeight;
                    AddPendingWeight(binding.decreaseBlendshape, decreaseWeight);
                    AddPendingWeight(binding.increaseBlendshape, increaseWeight);
                }
            }

            // Raw entries (e.g. from cards) override slider-derived weights for the same shape.
            for (int entryIndex = 0; entryIndex < profile.blendshapes.Count; entryIndex++)
            {
                BlendshapeEntry entry = profile.blendshapes[entryIndex];
                if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
                pendingWeights[entry.key] = Mathf.Clamp(entry.weight, 0f, 100f);
            }

            // Shapes driven last time but not now go back to their initial weight.
            releasedNames.Clear();
            foreach (string drivenName in drivenNames)
            {
                if (!pendingWeights.ContainsKey(drivenName)) releasedNames.Add(drivenName);
            }
            foreach (string releasedName in releasedNames)
            {
                RestoreShape(releasedName);
                drivenNames.Remove(releasedName);
            }

            foreach (KeyValuePair<string, float> pendingWeight in pendingWeights)
            {
                if (!targetsByName.TryGetValue(pendingWeight.Key, out List<BlendshapeTarget> targets)) continue;
                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                {
                    BlendshapeTarget target = targets[targetIndex];
                    if (target.meshRenderer != null)
                    {
                        target.meshRenderer.SetBlendShapeWeight(target.blendshapeIndex, pendingWeight.Value);
                    }
                }
                drivenNames.Add(pendingWeight.Key);
            }
        }

        private void AddPendingWeight(string shapeName, float weight)
        {
            if (string.IsNullOrEmpty(shapeName)) return;
            pendingWeights.TryGetValue(shapeName, out float existingWeight);
            pendingWeights[shapeName] = Mathf.Min(100f, existingWeight + weight);
        }

        private void RestoreDrivenShapes()
        {
            foreach (string drivenName in drivenNames)
            {
                RestoreShape(drivenName);
            }
        }

        private void RestoreShape(string shapeName)
        {
            if (!targetsByName.TryGetValue(shapeName, out List<BlendshapeTarget> targets)) return;
            for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
            {
                BlendshapeTarget target = targets[targetIndex];
                if (target.meshRenderer != null)
                {
                    target.meshRenderer.SetBlendShapeWeight(target.blendshapeIndex, target.initialWeight);
                }
            }
        }
    }
}
