using System.Collections.Generic;
using UnityEngine;

namespace DarkCity.World
{
    /// <summary>Spawn point inside an interior scene, matched to a street BuildingDoor by doorId.</summary>
    public class InteriorSpawn : MonoBehaviour
    {
        public string doorId;
        static readonly List<InteriorSpawn> All = new List<InteriorSpawn>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static InteriorSpawn Find(string id) => All.Find(s => s.doorId == id);
    }
}
