using UnityEngine;

namespace DarkCity.Animation
{
    /// <summary>Scene object that holds the skinned human prefab (Mixamo character + animator) for runtime spawners.</summary>
    public class HumanoidLibrary : MonoBehaviour
    {
        public static HumanoidLibrary Instance { get; private set; }
        public GameObject humanPrefab;
        public RuntimeAnimatorController fighterController;   // guard-up idle for enemies

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
