using UnityEngine;

namespace AnimeStudio.Core
{
    /// <summary>
    /// Builds a minimal neutral stage: floor disc, key light, fill light and
    /// ambient colour. Used by the test scene until a proper stage prefab exists.
    /// </summary>
    public static class StageEnvironmentBuilder
    {
        public static GameObject Build(Transform parent)
        {
            var stageRoot = new GameObject("Stage");
            stageRoot.transform.SetParent(parent, false);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "StageFloor";
            floor.transform.SetParent(stageRoot.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            floor.transform.localScale = new Vector3(6f, 0.025f, 6f);
            floor.GetComponent<Renderer>().sharedMaterial =
                RuntimeMaterialFactory.CreateLit(new Color(0.78f, 0.80f, 0.84f), 0.1f);

            var keyLightObject = new GameObject("KeyLight");
            keyLightObject.transform.SetParent(stageRoot.transform, false);
            keyLightObject.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            Light keyLight = keyLightObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.1f;
            keyLight.color = new Color(1f, 0.97f, 0.92f);
            keyLight.shadows = LightShadows.Soft;

            var fillLightObject = new GameObject("FillLight");
            fillLightObject.transform.SetParent(stageRoot.transform, false);
            fillLightObject.transform.rotation = Quaternion.Euler(20f, 150f, 0f);
            Light fillLight = fillLightObject.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.35f;
            fillLight.color = new Color(0.80f, 0.86f, 1f);
            fillLight.shadows = LightShadows.None;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.48f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.24f, 0.24f);

            return stageRoot;
        }
    }
}
