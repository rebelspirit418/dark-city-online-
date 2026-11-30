using System.Collections.Generic;
using UnityEngine;

namespace DarkCity.World
{
    /// <summary>
    /// Ambient traffic on the downtown street grid: kinematic cars drive the right-hand lane between
    /// intersections, pick a new direction at each crossing (never a U-turn), brake for anything in front
    /// (operatives, pedestrians, other cars) and spin their wheels. No physics, so it costs almost nothing.
    /// </summary>
    public class CityTraffic : MonoBehaviour
    {
        public GameObject[] carPrefabs;
        public int count = 18;
        public float[] lines = { -140f, -100f, -60f, -20f, 20f, 60f, 100f, 140f };
        public float laneOffset = 2.0f;
        public float cruiseSpeed = 11f;
        public float brakeDistance = 8f;

        class Car
        {
            public Transform t;
            public int ix, iz;             // current intersection
            public Vector2Int dir;         // heading on the grid
            public float speed, maxSpeed;
            public Transform[] wheels;
        }

        readonly List<Car> _cars = new List<Car>();
        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        void Start()
        {
            if (carPrefabs == null || carPrefabs.Length == 0) return;
            var rng = new System.Random(4242);
            for (int i = 0; i < count; i++)
            {
                var c = new Car
                {
                    ix = rng.Next(lines.Length), iz = rng.Next(lines.Length),
                    maxSpeed = cruiseSpeed * (0.8f + (float)rng.NextDouble() * 0.4f),
                };
                c.dir = PickDir(c, rng, Vector2Int.zero);
                var go = Instantiate(carPrefabs[i % carPrefabs.Length], transform);
                go.name = "Traffic Car";
                c.t = go.transform;
                c.t.position = Lane(c, NodePos(c.ix, c.iz)) + Dir3(c.dir) * (float)rng.NextDouble() * 30f;
                c.t.rotation = Quaternion.LookRotation(Dir3(c.dir));
                var w = new List<Transform>();
                foreach (Transform ch in go.GetComponentsInChildren<Transform>())
                    if (ch.name.StartsWith("WheelVisual_")) w.Add(ch);
                c.wheels = w.ToArray();
                _cars.Add(c);
            }
        }

        Vector3 NodePos(int ix, int iz) => new Vector3(lines[ix], 0f, lines[iz]);
        static Vector3 Dir3(Vector2Int d) => new Vector3(d.x, 0f, d.y);
        Vector3 Lane(Car c, Vector3 p) => p + Vector3.Cross(Vector3.up, Dir3(c.dir)) * laneOffset;

        Vector2Int PickDir(Car c, System.Random rng, Vector2Int from)
        {
            var options = new List<Vector2Int>();
            foreach (var d in Dirs)
            {
                if (d == -from && from != Vector2Int.zero) continue;   // no U-turns
                int nx = c.ix + d.x, nz = c.iz + d.y;
                if (nx < 0 || nz < 0 || nx >= lines.Length || nz >= lines.Length) continue;
                options.Add(d);
            }
            if (options.Count == 0) return -from;
            // Prefer going straight for longer, calmer runs.
            if (options.Contains(from) && rng.NextDouble() < 0.55) return from;
            return options[rng.Next(options.Count)];
        }

        readonly System.Random _rng = new System.Random(77);

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var c in _cars)
            {
                if (!c.t) continue;
                Vector3 fwd = Dir3(c.dir);
                Vector3 target = Lane(c, NodePos(c.ix + c.dir.x, c.iz + c.dir.y));

                // Brake for whatever is ahead.
                bool blocked = Physics.SphereCast(c.t.position + Vector3.up * 1.0f + fwd * 2.6f, 0.85f, fwd, out var hit, brakeDistance, ~0, QueryTriggerInteraction.Ignore)
                               && !hit.transform.IsChildOf(c.t);
                c.speed = Mathf.MoveTowards(c.speed, blocked ? 0f : c.maxSpeed, (blocked ? 18f : 4f) * dt);

                Vector3 to = target - c.t.position; to.y = 0f;
                float step = c.speed * dt;
                if (to.magnitude <= step + 0.05f)
                {
                    // Arrived: take the corner and choose the next street.
                    c.ix += c.dir.x; c.iz += c.dir.y;
                    var from = c.dir;
                    c.dir = PickDir(c, _rng, from);
                    c.t.position = Lane(c, NodePos(c.ix, c.iz));
                }
                else c.t.position += to.normalized * step;

                var want = Quaternion.LookRotation(Dir3(c.dir));
                c.t.rotation = Quaternion.RotateTowards(c.t.rotation, want, 160f * dt);
                float spin = c.speed * dt / 0.34f * Mathf.Rad2Deg;
                foreach (var w in c.wheels) w.Rotate(spin, 0f, 0f, Space.Self);
            }
        }
    }
}
