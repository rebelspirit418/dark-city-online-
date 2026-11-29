using DarkCity.Core;
using UnityEngine;

namespace DarkCity.World
{
    /// <summary>
    /// Enforces rule D1: the sky is always night. No sun. Moonlight, cold ambient, fog, and weather variation
    /// (rain/fog/clear night) instead of a day cycle.
    /// </summary>
    [ExecuteAlways]
    public class NightSky : MonoBehaviour
    {
        public Light moon;
        [Range(0f, 1f)] public float moonIntensity = 0.22f;
        public Color moonColor = new Color(0.62f, 0.75f, 0.85f);
        public Color ambient = new Color(0.04f, 0.07f, 0.06f);   // slight green tint
        public Color fogColor = new Color(0.03f, 0.06f, 0.05f);
        [Range(0f, 0.05f)] public float fogDensity = 0.012f;
        [Range(0f, 1f)] public float rain;
        public Material nightSkybox;
        public Vector3 moonDirection = new Vector3(35f, 210f, 0f);

        static readonly int RainId = Shader.PropertyToID("_GlobalRain");
        static readonly int WetId = Shader.PropertyToID("_GlobalWetness");

        void Update()
        {
            // Turn off any other directional "sun" someone adds to the scene.
            if (WorldRules.AlwaysNight)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l != moon && l.type == LightType.Directional && l.intensity > WorldRules.MaxMoonIntensity)
                        l.intensity = WorldRules.MaxMoonIntensity;

            if (moon)
            {
                moon.transform.rotation = Quaternion.Euler(moonDirection);
                moon.intensity = Mathf.Min(moonIntensity * (1f - rain * 0.6f), WorldRules.MaxMoonIntensity);
                moon.color = moonColor;
                RenderSettings.sun = moon;
            }
            if (nightSkybox) RenderSettings.skybox = nightSkybox;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity * (1f + rain);
            Shader.SetGlobalFloat(RainId, rain);
            Shader.SetGlobalFloat(WetId, Mathf.Max(0.35f, rain));
        }
    }
}
