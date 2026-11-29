using System.Text.Json;
using DarkCity.Shared;

namespace DarkCity.Server;

public class ServerMission
{
    public string missionId;
    public string title;
    public string faction = Faction.None;
    public int levelRequired = 1;
    public int rewardXp = 100;
    public int rewardMoney = 250;
    public int factionStanding = 10;
}

/// <summary>Server-side copy of mission rules so rewards cannot be faked by the client.</summary>
public class MissionCatalog
{
    readonly Dictionary<string, ServerMission> _byId;

    MissionCatalog(IEnumerable<ServerMission> missions) =>
        _byId = missions.Where(m => !string.IsNullOrEmpty(m.missionId)).ToDictionary(m => m.missionId);

    public static MissionCatalog Load(string path)
    {
        if (!File.Exists(path))
        {
            Log.Warn($"No missions file at {path}; mission rewards disabled.");
            return new MissionCatalog(Array.Empty<ServerMission>());
        }
        var list = JsonSerializer.Deserialize<List<ServerMission>>(File.ReadAllText(path), Json.Options) ?? new();
        Log.Info($"Loaded {list.Count} missions.");
        return new MissionCatalog(list);
    }

    public ServerMission Get(string id) => id != null && _byId.TryGetValue(id, out var m) ? m : null;
}
