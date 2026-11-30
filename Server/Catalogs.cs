using System.Text.Json;
using DarkCity.Shared;

namespace DarkCity.Server;

public class ServerItem
{
    public string itemId;
    public string name;
    public string kind = "misc";          // weapon, coat, eyewear, consumable, ammo, chip, misc
    public string slot;                   // equip slot for wearables/weapons: weapon, coat, eyewear, chip
    public int price;
    public int sellPrice = -1;            // -1 = price / 4
    public int levelRequired = 1;
    public string faction = Faction.None; // faction-locked gear
    public int standingRequired;
    public string[] vendors = Array.Empty<string>();
    public bool stackable;
    public int maxStack = 1;
    public string effect;                 // heal, ammo, xp_boost ...
    public int value;
    public float dropChance;              // chance per PvE kill, 0..1
}

public class ServerAbility
{
    public string abilityId;
    public string tree;
    public int levelRequired = 1;
    public int cost = 100;
    public string requires;               // prerequisite ability id
}

public class ServerHardline
{
    public string hardlineId;
    public string name;
    public float x, y, z, yaw;
    public int travelCost = 25;
}

public class ServerConfig
{
    public string motd = "Welcome to the dark city. Stay out of sight.";
    public string[] admins = Array.Empty<string>();
    public int maxPlayers = 200;
    public int killXpThug = 20, killXpSecurity = 40, killXpOperative = 90, killXpAgent = 400;
    public int maxKillsPerMinute = 20;
}

/// <summary>Loads all server-side rule data. Missing files fall back to safe built-in defaults.</summary>
public class Catalogs
{
    public Dictionary<string, ServerItem> Items { get; private set; } = new();
    public Dictionary<string, ServerAbility> Abilities { get; private set; } = new();
    public Dictionary<string, ServerHardline> Hardlines { get; private set; } = new();
    public ServerConfig Config { get; private set; } = new();
    public MissionCatalog Missions { get; private set; }

    public static Catalogs Load(string dir)
    {
        var c = new Catalogs
        {
            Items = LoadList<ServerItem>(Path.Combine(dir, "items.json")).Where(i => !string.IsNullOrEmpty(i.itemId)).ToDictionary(i => i.itemId),
            Abilities = LoadList<ServerAbility>(Path.Combine(dir, "abilities.json")).Where(a => !string.IsNullOrEmpty(a.abilityId)).ToDictionary(a => a.abilityId),
            Hardlines = LoadList<ServerHardline>(Path.Combine(dir, "hardlines.json")).Where(h => !string.IsNullOrEmpty(h.hardlineId)).ToDictionary(h => h.hardlineId),
            Missions = MissionCatalog.Load(Path.Combine(dir, "missions.json")),
        };
        string cfg = Path.Combine(dir, "server.json");
        if (File.Exists(cfg)) c.Config = JsonSerializer.Deserialize<ServerConfig>(File.ReadAllText(cfg), Json.Options) ?? new ServerConfig();
        Log.Info($"Catalogs: {c.Items.Count} items, {c.Abilities.Count} abilities, {c.Hardlines.Count} hardlines.");
        return c;
    }

    static List<T> LoadList<T>(string path)
    {
        if (!File.Exists(path)) { Log.Warn($"Missing {Path.GetFileName(path)}"); return new List<T>(); }
        try { return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), Json.Options) ?? new List<T>(); }
        catch (Exception e) { Log.Error($"Bad {Path.GetFileName(path)}: {e.Message}"); return new List<T>(); }
    }

    public int SellPrice(ServerItem i) => i.sellPrice >= 0 ? i.sellPrice : i.price / 4;

    public int KillXp(string rank) => rank switch
    {
        "Thug" => Config.killXpThug,
        "Security" => Config.killXpSecurity,
        "Operative" => Config.killXpOperative,
        "Agent" => Config.killXpAgent,
        _ => 0
    };

    public int KillMoney(string rank) => KillXp(rank) * 5 / 4;
}
