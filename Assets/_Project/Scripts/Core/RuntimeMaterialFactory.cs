using UnityEngine;

namespace AnimeStudio.Core
{
    /// <summary>
    /// Creates simple lit materials for placeholder geometry. Works under URP
    /// and falls back to the built-in pipeline if URP is not configured yet.
    /// Real character materials (lilToon / MToon) come from model assets, not here.
    /// </summary>
    public static class RuntimeMaterialFactory
    {
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
        private const string BuiltInLitShaderName = "Standard";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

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
