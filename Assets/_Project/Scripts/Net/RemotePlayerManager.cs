using System.Collections.Generic;
using DarkCity.Shared;
using UnityEngine;

namespace DarkCity.Net
{
    /// <summary>Spawns and smoothly interpolates other players from server world state.</summary>
    public class RemotePlayerManager : MonoBehaviour
    {
        public GameObject remotePlayerPrefab;
        public float interpolationSharpness = 12f;

        class Remote { public GameObject go; public Vector3 target; public float yaw; public Animator anim; public float speed; }
        readonly Dictionary<string, Remote> _remotes = new Dictionary<string, Remote>();

        void OnEnable()
        {
            if (!NetClient.Instance) return;
            NetClient.Instance.WorldStateReceived += OnWorld;
            NetClient.Instance.PlayerLeft += OnLeft;
        }

        void OnDisable()
        {
            if (!NetClient.Instance) return;
            NetClient.Instance.WorldStateReceived -= OnWorld;
            NetClient.Instance.PlayerLeft -= OnLeft;
        }

        void OnWorld(WorldStateMsg w)
        {
            foreach (var p in w.players)
            {
                if (p.id == NetClient.Instance.PlayerId) continue;
                if (!_remotes.TryGetValue(p.id, out var r))
                {
                    var go = Instantiate(remotePlayerPrefab, new Vector3(p.x, p.y, p.z), Quaternion.Euler(0, p.yaw, 0));
                    go.name = $"Remote_{p.handle}";
                    r = new Remote { go = go, anim = go.GetComponentInChildren<Animator>() };
                    _remotes[p.id] = r;
                }
                r.target = new Vector3(p.x, p.y, p.z);
                r.yaw = p.yaw;
                r.speed = p.speed;
            }
        }

        void OnLeft(string id)
        {
            if (_remotes.TryGetValue(id, out var r)) { Destroy(r.go); _remotes.Remove(id); }
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-interpolationSharpness * Time.deltaTime);
            foreach (var r in _remotes.Values)
            {
                if (!r.go) continue;
                var t = r.go.transform;
                t.position = Vector3.Lerp(t.position, r.target, k);
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, r.yaw, 0), k);
                if (r.anim) r.anim.SetFloat("Speed", r.speed / 9f);
            }
        }
    }
}
