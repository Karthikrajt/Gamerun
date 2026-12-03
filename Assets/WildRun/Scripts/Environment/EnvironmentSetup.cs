using UnityEngine;
using UnityEngine.Rendering;

namespace WildRun
{
    /// <summary>Sun, ambient light and fog for Jungle Kingdom. Fog hides spawning in the distance.</summary>
    public static class EnvironmentSetup
    {
        public static readonly Color FogColor = new Color(0.58f, 0.70f, 0.56f);

        public static Light Apply(Transform parent)
        {
            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(parent, false);
            sunObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.80f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.70f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.48f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.19f, 0.13f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 145f;
            return sun;
        }
    }
}
