using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>Account record: handle + hashed login token + character + everything the server is authoritative for.</summary>
public class Account
{
    public string handle;
    public string tokenHash;
    public CharacterData character;
    public Dictionary<string, int> factionStanding = new();
    public Dictionary<string, int> inventory = new();
    public List<string> equipped = new();
    public List<string> abilities = new();
    public List<string> hardlines = new();
    public List<string> completedMissions = new();
    public string activeMission;
    public int activeObjective;
    public DateTime objectiveStartedAt = DateTime.UtcNow;
    public int kills;
    public bool banned;
    public DateTime created = DateTime.UtcNow;
    public DateTime lastSeen = DateTime.UtcNow;
}

/// <summary>
/// File-based persistence (one JSON per account, atomic writes). Good for a few hundred players; swap for a DB later.
/// Handles are case-insensitive and unique. Login uses a random token issued on first login.
/// </summary>
public class CharacterStore
{
    readonly string _dir;
    readonly ConcurrentDictionary<string, Account> _cache = new(StringComparer.OrdinalIgnoreCase);
    readonly object _ioLock = new();

    public CharacterStore(string dir)
    {
        _dir = dir;
        Directory.CreateDirectory(_dir);
        foreach (var f in Directory.GetFiles(_dir, "*.json"))
        {
            try
            {
                var a = JsonSerializer.Deserialize<Account>(File.ReadAllText(f), Json.Options);
                if (a?.handle == null) continue;
                a.factionStanding ??= new(); a.inventory ??= new(); a.equipped ??= new();
                a.abilities ??= new(); a.hardlines ??= new(); a.completedMissions ??= new();
                _cache[a.handle] = a;
            }
            catch (Exception e) { Log.Warn($"Skipping corrupt account file {Path.GetFileName(f)}: {e.Message}"); }
        }
        Log.Info($"Loaded {_cache.Count} accounts.");
    }

    public IEnumerable<Account> All => _cache.Values;

    public Account Find(string handle) => handle != null && _cache.TryGetValue(handle, out var a) ? a : null;

    public static bool IsValidHandle(string h) =>
        !string.IsNullOrWhiteSpace(h) && h.Length >= Protocol.HandleMinLength && h.Length <= Protocol.HandleMaxLength &&
        h.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-');

    /// <summary>Returns the account and a fresh token for new accounts; null if the handle is taken and the token is wrong.</summary>
    public (Account account, string newToken) Login(string handle, string token)
    {
        if (_cache.TryGetValue(handle, out var existing))
        {
            if (string.IsNullOrEmpty(token) || Hash(token) != existing.tokenHash) return (null, null);
            existing.lastSeen = DateTime.UtcNow;
            return (existing, token);
        }

        string fresh = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var acc = new Account { handle = handle, tokenHash = Hash(fresh) };
        if (!_cache.TryAdd(handle, acc)) return (null, null);
        Save(acc);
        return (acc, fresh);
    }

    public void Save(Account a)
    {
        string path = Path.Combine(_dir, a.handle.ToLowerInvariant() + ".json");
        string tmp = path + ".tmp";
        lock (_ioLock)
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(a, Json.Pretty));
            File.Move(tmp, path, true);
        }
    }

    public void SaveAll()
    {
        foreach (var a in _cache.Values)
        {
            try { Save(a); } catch (Exception e) { Log.Error($"Save failed for {a.handle}: {e.Message}"); }
        }
    }

    static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
