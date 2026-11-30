using System.Collections.Generic;
using UnityEngine;

namespace DarkCity.World
{
    /// <summary>Blinks every rooftop aircraft beacon under this object, each on its own slow phase.</summary>
    public class BeaconBlinker : MonoBehaviour
    {
        public float period = 1.6f;
        readonly List<Renderer> _beacons = new List<Renderer>();
        readonly List<float> _phase = new List<float>();

        void Start()
        {
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.gameObject.name == "Beacon") { _beacons.Add(r); _phase.Add(Random.value); }
        }

        void Update()
        {
            float t = Time.time / period;
            for (int i = 0; i < _beacons.Count; i++)
                if (_beacons[i]) _beacons[i].enabled = Mathf.Repeat(t + _phase[i], 1f) < 0.45f;
        }
    }
}
