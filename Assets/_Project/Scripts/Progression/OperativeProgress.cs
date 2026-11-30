using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DarkCity.Progression
{
    [Serializable]
    public class OperativeSave
    {
        public int level = 1;
        public int xp;
        public int money = 200;
        public string faction = Shared.Faction.None;
        public string lastHardline = "start";
        public List<string> inventory = new List<string>();
        public List<string> equipped = new List<string>();
        public List<string> unlockedAbilities = new List<string>();
        public List<string> completedMissions = new List<string>();
        public List<string> discoveredHardlines = new List<string>();
    }

    /// <summary>
    /// Offline progression (XP, levels, money, inventory). When connected, the server is the authority and
    /// overwrites these values from its messages (see NetClient.Character).
    /// Level curve matches the server: level * 500 XP per level.
    /// </summary>
    public static class OperativeProgress
    {
        public const int XpPerLevel = 500;
        public static event Action<int> LevelUp;
        public static event Action Changed;

        static OperativeSave _data;
        public static OperativeSave Data { get { if (_data == null) Load(); return _data; } }
        static string FilePath => Path.Combine(Application.persistentDataPath, "operative.json");

        public static int XpToNext => Data.level * XpPerLevel;
        public static float Xp01 => Data.xp / (float)XpToNext;

        public static void Load()
        {
            try { _data = File.Exists(FilePath) ? JsonUtility.FromJson<OperativeSave>(File.ReadAllText(FilePath)) : new OperativeSave(); }
            catch { _data = new OperativeSave(); }
        }

        public static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"Save failed: {e.Message}"); }
        }

        public static void AddXp(int amount)
        {
            if (amount <= 0) return;
            var d = Data;
            d.xp += amount;
            while (d.xp >= d.level * XpPerLevel)
            {
                d.xp -= d.level * XpPerLevel;
                d.level++;
                LevelUp?.Invoke(d.level);
            }
            Changed?.Invoke();
        }

        public static void AddMoney(int amount)
        {
            Data.money = Mathf.Max(0, Data.money + amount);
            Changed?.Invoke();
        }

        public static bool TrySpend(int amount)
        {
            if (Data.money < amount) return false;
            AddMoney(-amount);
            return true;
        }

        /// <summary>Apply authoritative progress received from the server.</summary>
        public static void ApplyProgress(Shared.ProgressMsg p)
        {
            if (p == null) return;
            var d = Data;
            d.level = p.level; d.xp = p.xp; d.money = p.money;
            d.unlockedAbilities = new List<string>(p.abilities ?? new string[0]);
            d.discoveredHardlines = new List<string>(p.hardlines ?? new string[0]);
            Changed?.Invoke();
        }

        public static void ApplyInventory(Shared.InventoryMsg inv)
        {
            if (inv == null) return;
            var d = Data;
            d.money = inv.money;
            d.inventory.Clear();
            foreach (var st in inv.items) for (int i = 0; i < st.count; i++) d.inventory.Add(st.itemId);
            d.equipped = new List<string>(inv.equipped ?? new string[0]);
            Changed?.Invoke();
        }

        public static int Count(string itemId) => Data.inventory.FindAll(i => i == itemId).Count;

        /// <summary>Apply authoritative values received from the server.</summary>
        public static void ApplyServer(Shared.CharacterData c)
        {
            if (c == null) return;
            var d = Data;
            d.level = c.level; d.xp = c.xp; d.money = c.money; d.faction = c.faction; d.lastHardline = c.hardline;
            Changed?.Invoke();
        }
    }
}
