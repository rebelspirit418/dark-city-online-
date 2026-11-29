using UnityEngine;

namespace DarkCity.Missions
{
    /// <summary>Trigger area for GoTo objectives.</summary>
    [RequireComponent(typeof(Collider))]
    public class MissionMarker : MonoBehaviour
    {
        public string markerId;
        public string playerTag = "Player";

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (other.transform.root.CompareTag(playerTag) && MissionSystem.Instance)
                MissionSystem.Instance.ReportReached(markerId);
        }
    }
}
