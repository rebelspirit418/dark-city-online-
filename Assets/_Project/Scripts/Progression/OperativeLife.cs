using System.Collections;
using DarkCity.Combat;
using DarkCity.Player;
using DarkCity.World;
using UnityEngine;

namespace DarkCity.Progression
{
    /// <summary>
    /// Ties the operative to the rule set: raises system alert on fights and gunshots, saves at hardlines,
    /// and on death "flatlines" and re-enters at the last hardline with an XP penalty-free respawn.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(OperativeController))]
    public class OperativeLife : MonoBehaviour
    {
        public float alertPerHitLanded = 2f;
        public float alertPerShot = 3f;
        public Transform fallbackSpawn;
        public float respawnDelay = 2.5f;

        Health _hp;
        OperativeController _move;
        Hardline _lastHardline;
        bool _dead;

        void Awake()
        {
            _hp = GetComponent<Health>();
            _move = GetComponent<OperativeController>();
            _hp.Died += () => { if (!_dead) StartCoroutine(Flatline()); };
            var mc = GetComponent<MartialCombat>();
            if (mc) mc.OnHit += (_, __, ___) => { if (SystemAlert.Instance) SystemAlert.Instance.Raise(alertPerHitLanded); };
            Hardline.Entered += OnHardline;
        }

        void OnDestroy() => Hardline.Entered -= OnHardline;

        void OnHardline(Hardline h)
        {
            _lastHardline = h;
            OperativeProgress.Data.lastHardline = h.hardlineId;
            if (!OperativeProgress.Data.discoveredHardlines.Contains(h.hardlineId)) OperativeProgress.Data.discoveredHardlines.Add(h.hardlineId);
            OperativeProgress.Save();
            if (SystemAlert.Instance) SystemAlert.Instance.Lower(30f); // jacking out cools the system
        }

        /// <summary>Called by Gunplay each shot.</summary>
        public void OnShotFired() { if (SystemAlert.Instance) SystemAlert.Instance.Raise(alertPerShot); }

        IEnumerator Flatline()
        {
            _dead = true;
            _move.MovementLocked = true;
            yield return new WaitForSecondsRealtime(respawnDelay);
            Vector3 pos = _lastHardline ? _lastHardline.SpawnPosition : fallbackSpawn ? fallbackSpawn.position : transform.position;
            float yaw = _lastHardline ? _lastHardline.SpawnYaw : fallbackSpawn ? fallbackSpawn.eulerAngles.y : transform.eulerAngles.y;
            _move.Teleport(pos, yaw);
            _hp.Revive();
            _move.MovementLocked = false;
            if (SystemAlert.Instance) SystemAlert.Instance.Lower(1000f);
            _dead = false;
        }
    }
}
