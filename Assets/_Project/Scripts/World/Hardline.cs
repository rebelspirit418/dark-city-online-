using DarkCity.Abilities;
using UnityEngine;

namespace DarkCity.World
{
    /// <summary>
    /// Hardline: secure exit/entry point (often a ringing payphone). Spawn point, fast travel node,
    /// the only place where the ability loadout can be changed, and where progress is saved.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Hardline : MonoBehaviour
    {
        public string hardlineId = "start";
        public string displayName = "Hardline";
        public Transform spawnPoint;
        public AudioSource ringSound;
        public string playerTag = "Player";

        public static event System.Action<Hardline> Entered;
        public static event System.Action<Hardline> Exited;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        public Vector3 SpawnPosition => spawnPoint ? spawnPoint.position : transform.position + transform.forward;
        public float SpawnYaw => (spawnPoint ? spawnPoint : transform).eulerAngles.y;

        void OnTriggerEnter(Collider other)
        {
            if (!other.transform.root.CompareTag(playerTag)) return;
            var loadout = other.GetComponentInParent<AbilityLoadout>();
            if (loadout) loadout.AtHardline = true;
            if (ringSound && !ringSound.isPlaying) ringSound.Play();
            Entered?.Invoke(this);
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.transform.root.CompareTag(playerTag)) return;
            var loadout = other.GetComponentInParent<AbilityLoadout>();
            if (loadout) loadout.AtHardline = false;
            if (ringSound) ringSound.Stop();
            Exited?.Invoke(this);
        }
    }
}
