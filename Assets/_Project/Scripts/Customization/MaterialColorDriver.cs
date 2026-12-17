using System.Collections.Generic;
using AnimeStudio.Data;
using UnityEngine;

namespace AnimeStudio.Customization
{
    /// <summary>
    /// Applies profile colour slots to renderers through MaterialPropertyBlocks,
    /// so shared materials are never modified and nothing leaks between actors.
    /// Supports URP Lit, MToon (VRM) and lilToon-style property names; only the
    /// properties a material actually has are written.
    /// Slots with no entry in the profile are left at the model's own colours.
    /// </summary>
    public sealed class MaterialColorDriver
    {
        private readonly struct ColorTarget
        {
            public readonly Renderer targetRenderer;
            public readonly int materialIndex;
            public readonly string slotKey;
            public readonly Material sharedMaterial;

            public ColorTarget(Renderer targetRenderer, int materialIndex, string slotKey, Material sharedMaterial)
            {
                this.targetRenderer = targetRenderer;
                this.materialIndex = materialIndex;
                this.slotKey = slotKey;
                this.sharedMaterial = sharedMaterial;
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ShadeColorId = Shader.PropertyToID("_ShadeColor");
        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        private readonly List<ColorTarget> baseModelTargets = new List<ColorTarget>();
        private readonly List<ColorTarget> equipmentTargets = new List<ColorTarget>();
        private MaterialPropertyBlock propertyBlock;

        /// <summary>
        /// Assigns base-model renderers to colour slots by material name keywords.
        /// Call before any equipment is spawned so equipment isn't matched by name.
        /// </summary>
        public void BindBaseModel(GameObject actorRoot, CustomizationCatalogSO catalog)
        {
            baseModelTargets.Clear();
            equipmentTargets.Clear();
            if (catalog == null) return;

            Renderer[] renderers = actorRoot.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer targetRenderer in renderers)
            {
                Material[] sharedMaterials = targetRenderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < sharedMaterials.Length; materialIndex++)
                {
                    Material sharedMaterial = sharedMaterials[materialIndex];
                    if (sharedMaterial == null) continue;

                    ColorSlotDefinitionSO colorSlot = FindSlotForMaterial(catalog, sharedMaterial.name);
                    if (colorSlot != null)
                    {
                        baseModelTargets.Add(new ColorTarget(targetRenderer, materialIndex, colorSlot.SlotKey, sharedMaterial));
                    }
                }
            }
        }

        /// <summary>Registers every material of the given renderers under one colour slot.</summary>
        public void RegisterEquipmentRenderers(string slotKey, IReadOnlyList<Renderer> renderers)
        {
            if (string.IsNullOrEmpty(slotKey)) return;
            for (int rendererIndex = 0; rendererIndex < renderers.Count; rendererIndex++)
            {
                Renderer targetRenderer = renderers[rendererIndex];
                if (targetRenderer == null) continue;
                Material[] sharedMaterials = targetRenderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < sharedMaterials.Length; materialIndex++)
                {
                    equipmentTargets.Add(new ColorTarget(targetRenderer, materialIndex, slotKey, sharedMaterials[materialIndex]));
                }
            }
        }

        /// <summary>Forgets the given renderers (called before an item is unequipped).</summary>
        public void UnregisterRenderers(IReadOnlyList<Renderer> renderers)
        {
            for (int targetIndex = equipmentTargets.Count - 1; targetIndex >= 0; targetIndex--)
            {
                Renderer targetRenderer = equipmentTargets[targetIndex].targetRenderer;
                if (targetRenderer == null || Contains(renderers, targetRenderer)) equipmentTargets.RemoveAt(targetIndex);
            }
        }

        private static bool Contains(IReadOnlyList<Renderer> renderers, Renderer candidate)
        {
            for (int rendererIndex = 0; rendererIndex < renderers.Count; rendererIndex++)
            {
                if (renderers[rendererIndex] == candidate) return true;
            }
            return false;
        }

        public void Apply(CharacterProfileData profile)
        {
            ApplyTargets(baseModelTargets, profile);
            ApplyTargets(equipmentTargets, profile);
        }

        private void ApplyTargets(List<ColorTarget> targets, CharacterProfileData profile)
        {
            for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
            {
                ColorTarget target = targets[targetIndex];
                if (target.targetRenderer == null) continue;

                MaterialColorEntry colorEntry = profile.FindMaterialColor(target.slotKey);
                if (colorEntry == null)
                {
                    target.targetRenderer.SetPropertyBlock(null, target.materialIndex);
                    continue;
                }

                propertyBlock ??= new MaterialPropertyBlock();
                propertyBlock.Clear();
                Material material = target.sharedMaterial;
                if (material != null)
                {
                    if (material.HasProperty(BaseColorId)) propertyBlock.SetColor(BaseColorId, colorEntry.mainColor);
                    if (material.HasProperty(ColorId)) propertyBlock.SetColor(ColorId, colorEntry.mainColor);
                    if (material.HasProperty(ShadeColorId)) propertyBlock.SetColor(ShadeColorId, colorEntry.shadowColor);
                    if (material.HasProperty(ShadowColorId)) propertyBlock.SetColor(ShadowColorId, colorEntry.shadowColor);
                    if (material.HasProperty(RimColorId)) propertyBlock.SetColor(RimColorId, colorEntry.rimColor);
                }
                target.targetRenderer.SetPropertyBlock(propertyBlock, target.materialIndex);
            }
        }

        private static ColorSlotDefinitionSO FindSlotForMaterial(CustomizationCatalogSO catalog, string materialName)
        {
            IReadOnlyList<ColorSlotDefinitionSO> colorSlots = catalog.ColorSlots;
            for (int slotIndex = 0; slotIndex < colorSlots.Count; slotIndex++)
            {
                ColorSlotDefinitionSO colorSlot = colorSlots[slotIndex];
                if (colorSlot != null && colorSlot.MatchesMaterialName(materialName)) return colorSlot;
            }
            return null;
        }
    }
}
