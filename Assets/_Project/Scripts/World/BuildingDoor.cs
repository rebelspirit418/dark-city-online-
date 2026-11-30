using System.Collections;
using DarkCity.Core;
using DarkCity.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkCity.World
{
    /// <summary>
    /// Enterable buildings (D2). The door loads an interior scene additively and moves the player to the
    /// matching spawn. Interiors stay unloaded until used so the city stays light. Add interior scenes to Build Profiles.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BuildingDoor : MonoBehaviour
    {
        public string doorId;                    // must match an InteriorSpawn.doorId inside the interior scene
        public string interiorScene;             // empty = this door is the exit inside an interior
        public Transform outsideSpawn;           // where the player appears when leaving
        public Transform target;                 // same-scene door: teleport straight here (in-scene interiors)
        public string playerTag = "Player";
        public string prompt = "Enter";

        bool _playerNear;
        GameObject _player;
        static bool _busy;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider o) { if (o.transform.root.CompareTag(playerTag)) { _playerNear = true; _player = o.transform.root.gameObject; } }
        void OnTriggerExit(Collider o) { if (o.transform.root.CompareTag(playerTag)) _playerNear = false; }

        void Update()
        {
            if (_playerNear && !_busy && InputReader.InteractPressed) StartCoroutine(Use());
        }

        IEnumerator Use()
        {
            _busy = true;
            var op = _player.GetComponent<OperativeController>();
            if (target)
            {
                if (op) op.Teleport(target.position, target.eulerAngles.y);
                yield return new WaitForSeconds(0.3f);
                _playerNear = false;
            }
            else if (!string.IsNullOrEmpty(interiorScene))
            {
                if (!SceneManager.GetSceneByName(interiorScene).isLoaded)
                    yield return SceneManager.LoadSceneAsync(interiorScene, LoadSceneMode.Additive);
                var spawn = InteriorSpawn.Find(doorId);
                if (spawn && op) op.Teleport(spawn.transform.position, spawn.transform.eulerAngles.y);
            }
            else
            {
                // Exit: go back to the street door with the same id, then unload this interior.
                var street = FindStreetDoor(doorId);
                if (street && op)
                {
                    var t = street.outsideSpawn ? street.outsideSpawn : street.transform;
                    op.Teleport(t.position, t.eulerAngles.y);
                }
                var scene = gameObject.scene;
                yield return null;
                if (scene.isLoaded && scene != SceneManager.GetActiveScene()) yield return SceneManager.UnloadSceneAsync(scene);
            }
            _busy = false;
        }

        static BuildingDoor FindStreetDoor(string id)
        {
            foreach (var d in FindObjectsByType<BuildingDoor>(FindObjectsSortMode.None))
                if (d.doorId == id && !string.IsNullOrEmpty(d.interiorScene)) return d;
            return null;
        }

        void OnGUI()
        {
            if (_playerNear && !_busy) GUI.Label(new Rect(Screen.width / 2f - 80, Screen.height * 0.7f, 160, 30), $"[F] {prompt}");
        }
    }
}
