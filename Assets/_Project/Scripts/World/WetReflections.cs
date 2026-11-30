using UnityEngine;
using UnityEngine.Rendering;

namespace DarkCity.World
{
    /// <summary>
    /// One realtime reflection probe that follows the camera and re-renders a face at a time, so neon,
    /// street lights and headlights reflect in wet asphalt, glass and car paint without baking.
    /// </summary>
    public class WetReflections : MonoBehaviour
    {
        public float size = 260f;
        public int resolution = 128;
        public float refreshInterval = 0.08f;

        ReflectionProbe _probe;
        float _t;
        int _renderId = -1;

        void Start()
        {
            _probe = gameObject.AddComponent<ReflectionProbe>();
            _probe.mode = ReflectionProbeMode.Realtime;
            _probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            _probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            _probe.resolution = resolution;
            _probe.size = Vector3.one * size;
            _probe.boxProjection = false;
            _probe.importance = 10;
            _probe.hdr = true;
            _probe.nearClipPlane = 0.5f;
            _probe.farClipPlane = 600f;
            _probe.shadowDistance = 0f;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam) transform.position = cam.transform.position + Vector3.up * 1.5f;
            _t += Time.unscaledDeltaTime;
            if (_t < refreshInterval) return;
            if (_renderId != -1 && !_probe.IsFinishedRendering(_renderId)) return;
            _t = 0f;
            _renderId = _probe.RenderProbe();
        }
    }
}
