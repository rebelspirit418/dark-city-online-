using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DarkCity.Data
{
    [Serializable] public class ItemData { public string itemId, name, kind, slot, faction = "none", effect; public int price, levelRequired = 1, standingRequired, value, maxStack = 1; public bool stackable; public string[] vendors = new string[0]; }
    [Serializable] public class AbilityData { public string abilityId, tree, requires; public int levelRequired = 1, cost = 100; }
    [Serializable] public class HardlineData { public string hardlineId, name; public float x, y, z, yaw; public int travelCost; }
    [Serializable] public class MissionData { public string missionId, title, faction = "none", rewardItem, requiresMission; public int levelRequired = 1, objectives = 1, rewardXp, rewardMoney, factionStanding; }

    [Serializable] class ItemList { public ItemData[] items = new ItemData[0]; }
    [Serializable] class AbilityList { public AbilityData[] abilities = new AbilityData[0]; }
    [Serializable] class HardlineList { public HardlineData[] hardlines = new HardlineData[0]; }
    [Serializable] class MissionList { public MissionData[] missions = new MissionData[0]; }

    /// <summary>
    /// Client copy of the server's rule data (StreamingAssets/Data/*.json, generated from Server/*.json).
    /// Used for display and for offline play; online, the server stays authoritative.
    /// </summary>
    public static class GameData
    {
        static Dictionary<string, ItemData> _items;
        static Dictionary<string, AbilityData> _abilities;
        static Dictionary<string, HardlineData> _hardlines;
        static Dictionary<string, MissionData> _missions;

        public static IReadOnlyDictionary<string, ItemData> Items { get { Load(); return _items; } }
        public static IReadOnlyDictionary<string, AbilityData> Abilities { get { Load(); return _abilities; } }
        public static IReadOnlyDictionary<string, HardlineData> Hardlines { get { Load(); return _hardlines; } }
        public static IReadOnlyDictionary<string, MissionData> Missions { get { Load(); return _missions; } }

        public static ItemData Item(string id) => id != null && Items.TryGetValue(id, out var i) ? i : null;
        public static string ItemName(string id) => Item(id)?.name ?? id;

        static void Load()
        {
            if (_items != null) return;
            _items = new Dictionary<string, ItemData>();
            _abilities = new Dictionary<string, AbilityData>();
            _hardlines = new Dictionary<string, HardlineData>();
            _missions = new Dictionary<string, MissionData>();
            foreach (var i in Read<ItemList>("items")?.items ?? new ItemData[0]) _items[i.itemId] = i;
            foreach (var a in Read<AbilityList>("abilities")?.abilities ?? new AbilityData[0]) _abilities[a.abilityId] = a;
            foreach (var h in Read<HardlineList>("hardlines")?.hardlines ?? new HardlineData[0]) _hardlines[h.hardlineId] = h;
            foreach (var m in Read<MissionList>("missions")?.missions ?? new MissionData[0]) _missions[m.missionId] = m;
        }

        static T Read<T>(string name) where T : class
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", name + ".json");
            try { return File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null; }
            catch (Exception e) { Debug.LogWarning($"GameData {name}: {e.Message}"); return null; }
        }
    }
}
