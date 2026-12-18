using UnityEngine;

namespace AnimeStudio.Core
{
    /// <summary>
    /// Creates materials for placeholder geometry. CreateToon uses UniVRM's MToon10
    /// (cel shading, rim light, outline) when available; CreateLit is a plain URP Lit
    /// material and the fallback. Real character materials come from model assets.
    /// </summary>
    public static class RuntimeMaterialFactory
    {
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
        private const string BuiltInLitShaderName = "Standard";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

        private const string MToonShaderName = "VRM10/Universal Render Pipeline/MToon10";
        private const string OutlineWorldKeyword = "_MTOON_OUTLINE_WORLD";
        private static readonly int ShadeColorId = Shader.PropertyToID("_ShadeColor");
        private static readonly int ShadingToonyId = Shader.PropertyToID("_ShadingToonyFactor");
        private static readonly int ShadingShiftId = Shader.PropertyToID("_ShadingShiftFactor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int RimFresnelPowerId = Shader.PropertyToID("_RimFresnelPower");
        private static readonly int RimLiftId = Shader.PropertyToID("_RimLift");
        private static readonly int OutlineWidthModeId = Shader.PropertyToID("_OutlineWidthMode");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineLightingMixId = Shader.PropertyToID("_OutlineLightingMix");

        /// <summary>
        /// Anime-style cel-shaded material: two-tone shading, a soft rim light and a thin
        /// world-space outline. Outlines need the MToon outline renderer feature, which
        /// AnimeStudio > 1. Configure Project adds. Falls back to CreateLit without UniVRM.
        /// </summary>
        public static Material CreateToon(Color baseColor, float outlineWidth = 0.0015f)
        {
            Shader shader = Shader.Find(MToonShaderName);
            if (shader == null) return CreateLit(baseColor);

            var material = new Material(shader);
            material.SetColor(ColorId, baseColor);
            material.SetColor(ShadeColorId, DeriveShade(baseColor));
            material.SetFloat(ShadingToonyId, 0.9f);
            material.SetFloat(ShadingShiftId, -0.1f);
            material.SetColor(RimColorId, new Color(0.35f, 0.35f, 0.4f, 1f));
            material.SetFloat(RimFresnelPowerId, 4f);
            material.SetFloat(RimLiftId, 0.05f);

            if (outlineWidth > 0f)
            {
                material.SetInteger(OutlineWidthModeId, 1); // world coordinates
                material.SetFloat(OutlineWidthId, outlineWidth);
                material.SetColor(OutlineColorId, Color.Lerp(baseColor, Color.black, 0.75f));
                material.SetFloat(OutlineLightingMixId, 0.5f);
                material.EnableKeyword(OutlineWorldKeyword);
            }
            return material;
        }

        /// <summary>Shadow tone for cel shading: darker, slightly more saturated, nudged toward warm.</summary>
        public static Color DeriveShade(Color baseColor)
        {
            Color.RGBToHSV(baseColor, out float hue, out float saturation, out float value);
            Color shade = Color.HSVToRGB(hue, Mathf.Clamp01(saturation * 1.25f + 0.08f), value * 0.68f);
            shade = Color.Lerp(shade, new Color(0.55f, 0.35f, 0.45f), 0.12f);
            shade.a = baseColor.a;
            return shade;
        }

        public static Material CreateLit(Color baseColor, float smoothness = 0.2f)
        {
            Shader shader = Shader.Find(UrpLitShaderName);
            if (shader == null)
            {
                shader = Shader.Find(BuiltInLitShaderName);
            }

            var material = new Material(shader);
            if (material.HasProperty(BaseColorId)) material.SetColor(BaseColorId, baseColor);
            if (material.HasProperty(ColorId)) material.SetColor(ColorId, baseColor);
            if (material.HasProperty(SmoothnessId)) material.SetFloat(SmoothnessId, smoothness);
            if (material.HasProperty(GlossinessId)) material.SetFloat(GlossinessId, smoothness);
            return material;
        }
    }
}
