using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>
/// Authoritative server core: connections, login, character creation, movement validation, world state,
/// heartbeats/timeouts, rate limiting, autosave. Feature areas live in partial files:
/// Economy (inventory, vendors, loot), Progress (kills, missions, abilities, hardlines),
/// Social (chat, parties, duels, PvP, leaderboard), Admin (commands, world events).
/// </summary>
public partial class GameServer
{
    const int TickRate = 10;
    const int XpPerLevel = 500;

    readonly int _port;
    readonly CharacterStore _store;
    readonly Catalogs _cat;
    readonly ConcurrentDictionary<string, Session> _sessions = new();
    long _tick;

    public GameServer(int port, CharacterStore store, Catalogs catalogs)
    {
        _port = port; _store = store; _cat = catalogs;
    }

    public int OnlineCount => _sessions.Count;
    IEnumerable<Session> InWorld => _sessions.Values.Where(s => s.InWorld);

    public async Task RunAsync(CancellationToken ct)
    {
        var listener = new TcpListener(IPAddress.Any, _port);
        listener.Start();
        var loops = new[] { TickLoop(ct), SaveLoop(ct), HousekeepingLoop(ct) };
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var tcp = await listener.AcceptTcpClientAsync(ct);
                if (_sessions.Count >= _cat.Config.maxPlayers) { tcp.Close(); continue; }
                var s = new Session(tcp);
                _sessions[s.Id] = s;
                Log.Info($"Connect {s.Id} from {s.Remote} ({OnlineCount} online)");
                _ = Task.Run(() => HandleSession(s, ct), ct);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            listener.Stop();
            foreach (var s in _sessions.Values) s.Kick();
            try { await Task.WhenAll(loops); } catch (OperationCanceledException) { }
        }
    }

    async Task HandleSession(Session s, CancellationToken ct)
    {
        try { await s.RunAsync(OnLine, ct); }
        catch (Exception e) when (e is not OperationCanceledException) { Log.Warn($"Session {s.Id} error: {e.Message}"); }
        finally
        {
            _sessions.TryRemove(s.Id, out _);
            if (s.Account != null)
            {
                LeaveParty(s, silent: true);
                EndDuel(s, forfeit: true);
                SavePosition(s);
                _store.Save(s.Account);
                Broadcast(new PlayerLeftMsg { id = s.Id });
            }
            Log.Info($"Disconnect {s.Id} ({OnlineCount} online)");
        }
    }

    Task OnLine(Session s, string line)
    {
        s.LastSeen = DateTime.UtcNow;
        if (!RateOk(s)) return Strike(s, "rate limit");

        Envelope env;
        try { env = Json.Read<Envelope>(line); }
        catch { return Strike(s, "bad json"); }
        if (env?.type == null) return Strike(s, "no type");

        if (env.type == MsgType.Ping) { s.SendRaw(line.Replace("\"ping\"", "\"pong\"")); return Task.CompletedTask; }
        if (env.type == MsgType.Hello)
        {
            var h = Json.Read<HelloMsg>(line);
            if (h.version != Protocol.Version) { s.Send(new ErrorMsg { code = "version", message = $"Server protocol {Protocol.Version}, client {h.version}. Update the game." }); s.Kick(); }
            else s.HelloOk = true;
            return Task.CompletedTask;
        }
        if (!s.HelloOk) return Strike(s, "hello first");

        if (s.Account == null)
        {
            if (env.type != MsgType.Login) return Strike(s, "login first");
            HandleLogin(s, Json.Read<LoginMsg>(line));
            return Task.CompletedTask;
        }

        try
        {
            switch (env.type)
            {
                case MsgType.CreateCharacter: HandleCreate(s, Json.Read<CreateCharacterMsg>(line)); break;
                case MsgType.Move: HandleMove(s, Json.Read<MoveMsg>(line)); break;
                case MsgType.Chat: HandleChat(s, Json.Read<ChatMsg>(line)); break;
                case MsgType.Attack: HandleAttack(s, Json.Read<AttackMsg>(line)); break;
                // Economy
                case MsgType.BuyItem: HandleBuy(s, Json.Read<ItemRequestMsg>(line)); break;
                case MsgType.SellItem: HandleSell(s, Json.Read<ItemRequestMsg>(line)); break;
                case MsgType.EquipItem: HandleEquip(s, Json.Read<ItemRequestMsg>(line)); break;
                case MsgType.UseItem: HandleUse(s, Json.Read<ItemRequestMsg>(line)); break;
                case MsgType.VendorList: HandleVendorList(s, Json.Read<IdMsg>(line)); break;
                case MsgType.Inventory: SendInventory(s); break;
                // Progress
                case MsgType.ReportKill: HandleKill(s, Json.Read<ReportKillMsg>(line)); break;
                case MsgType.AcceptMission: HandleAcceptMission(s, Json.Read<AcceptMissionMsg>(line)); break;
                case MsgType.MissionProgress: HandleMissionProgress(s, Json.Read<MissionProgressMsg>(line)); break;
                case MsgType.LearnAbility: HandleLearnAbility(s, Json.Read<IdMsg>(line)); break;
                case MsgType.DiscoverHardline: HandleDiscoverHardline(s, Json.Read<IdMsg>(line)); break;
                case MsgType.FastTravel: HandleFastTravel(s, Json.Read<IdMsg>(line)); break;
                case MsgType.Progress: SendProgress(s); break;
                // Social
                case MsgType.PartyInvite: HandlePartyInvite(s, Json.Read<TargetMsg>(line)); break;
                case MsgType.PartyRespond: HandlePartyRespond(s, Json.Read<TargetMsg>(line)); break;
                case MsgType.PartyLeave: LeaveParty(s, silent: false); break;
                case MsgType.DuelChallenge: HandleDuelChallenge(s, Json.Read<TargetMsg>(line)); break;
                case MsgType.DuelRespond: HandleDuelRespond(s, Json.Read<TargetMsg>(line)); break;
                case MsgType.Leaderboard: HandleLeaderboard(s, Json.Read<LeaderboardMsg>(line)); break;
                default: return Strike(s, $"unknown type {env.type}");
            }
        }
        catch (Exception e)
        {
            Log.Warn($"{s.Id} {env.type} failed: {e.Message}");
            return Strike(s, "handler error");
        }
        return Task.CompletedTask;
    }

    static bool RateOk(Session s)
    {
        long sec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (sec != s.MsgSecond) { s.MsgSecond = sec; s.MsgThisSecond = 0; }
        return ++s.MsgThisSecond <= Protocol.MaxMessagesPerSecond;
    }

    Task Strike(Session s, string why)
    {
        s.Strikes++;
        Log.Warn($"{s.Id}: {why} (strike {s.Strikes})");
        if (s.Strikes >= 20) s.Kick();
        return Task.CompletedTask;
    }

    void HandleLogin(Session s, LoginMsg m)
    {
        if (!CharacterStore.IsValidHandle(m.handle))
        {
            s.Send(new ErrorMsg { code = "handle", message = $"Handle must be {Protocol.HandleMinLength}-{Protocol.HandleMaxLength} letters, digits, _ or -" });
            return;
        }
        if (FindOnline(m.handle) is { } other && other != s)
        {
            s.Send(new ErrorMsg { code = "online", message = "This handle is already jacked in." });
            return;
        }
        var (acc, token) = _store.Login(m.handle, m.token);
        if (acc == null) { s.Send(new ErrorMsg { code = "auth", message = "Handle taken or wrong token." }); return; }
        if (acc.banned) { s.Send(new ErrorMsg { code = "banned", message = "Access denied." }); s.Kick(); return; }

        s.Account = acc;
        s.IsAdmin = _cat.Config.admins.Any(a => string.Equals(a, acc.handle, StringComparison.OrdinalIgnoreCase));
        acc.character ??= new CharacterData { handle = acc.handle };
        var c = acc.character;
        s.X = c.x; s.Y = c.y; s.Z = c.z; s.Yaw = c.yaw;
        s.Send(new LoginOkMsg { playerId = s.Id, token = token, needsCharacter = c.faction == Faction.None, character = c });
        s.Send(new NoticeMsg { text = _cat.Config.motd });
        SendInventory(s);
        SendProgress(s);
        Log.Info($"{s.Id} logged in as {acc.handle}{(s.IsAdmin ? " (admin)" : "")}");
    }

    void HandleCreate(Session s, CreateCharacterMsg m)
    {
        var c = s.Account.character;
        if (c.faction != Faction.None) { s.Send(new ErrorMsg { code = "exists", message = "Character already created." }); return; }
        if (!Faction.All.Contains(m.faction)) { s.Send(new ErrorMsg { code = "faction", message = "Unknown faction." }); return; }
        c.faction = m.faction;
        c.bodyPreset = Math.Clamp(m.bodyPreset, 0, 15);
        c.coatColorHex = IsHexColor(m.coatColorHex) ? m.coatColorHex : "#101010";
        c.money = Math.Max(c.money, 200);
        if (_cat.Hardlines.ContainsKey("start") && !s.Account.hardlines.Contains("start")) s.Account.hardlines.Add("start");
        GrantItem(s, "starter_pistol", 1, "starter kit");
        GrantItem(s, "medkit", 2, "starter kit");
        _store.Save(s.Account);
        s.Send(new LoginOkMsg { playerId = s.Id, token = null, needsCharacter = false, character = c });
        SendProgress(s);
    }

    void HandleMove(Session s, MoveMsg m)
    {
        if (!s.InWorld) return;
        if (float.IsNaN(m.x) || float.IsNaN(m.y) || float.IsNaN(m.z) || float.IsInfinity(m.x) || float.IsInfinity(m.z)) return;
        var now = DateTime.UtcNow;
        float dt = (float)Math.Max(0.05, (now - s.LastMoveAt).TotalSeconds);
        float dx = m.x - s.X, dz = m.z - s.Z;
        float dist = MathF.Sqrt(dx * dx + dz * dz);
        bool firstMove = s.X == 0 && s.Z == 0;
        if (!firstMove && dist / dt > Protocol.MaxMoveSpeed * 1.5f && dist > 2f)
        {
            s.Send(new TeleportMsg { x = s.X, y = s.Y, z = s.Z, yaw = s.Yaw, reason = "correction" });
            Strike(s, $"speed {dist / dt:0.0} m/s");
            return;
        }
        s.X = m.x; s.Y = m.y; s.Z = m.z; s.Yaw = m.yaw; s.Speed = m.speed;
        s.Anim = string.IsNullOrEmpty(m.anim) || m.anim.Length > 16 ? "idle" : m.anim;
        s.LastMoveAt = now;
    }

    async Task TickLoop(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1000 / TickRate));
        while (await timer.WaitForNextTickAsync(ct))
        {
            _tick++;
            var all = InWorld.ToArray();
            float aoi = Protocol.AreaOfInterest * Protocol.AreaOfInterest;
            foreach (var viewer in all)
            {
                var nearby = all.Where(o => DistSq(viewer, o) <= aoi).Select(o => new PlayerSnapshot
                {
                    id = o.Id, handle = o.Account.handle, faction = o.Account.character.faction, level = o.Account.character.level,
                    x = o.X, y = o.Y, z = o.Z, yaw = o.Yaw, speed = o.Speed, anim = o.Anim, health = o.Health
                }).ToArray();
                viewer.Send(new WorldStateMsg { tick = _tick, players = nearby });
            }
        }
    }

    async Task SaveLoop(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(ct))
        {
            foreach (var s in _sessions.Values.Where(x => x.Account != null)) SavePosition(s);
            _store.SaveAll();
        }
    }

    /// <summary>Drops dead connections and expires stale invites.</summary>
    async Task HousekeepingLoop(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(ct))
        {
            var now = DateTime.UtcNow;
            foreach (var s in _sessions.Values)
                if ((now - s.LastSeen).TotalSeconds > Protocol.TimeoutSeconds) { Log.Info($"{s.Id} timed out"); s.Kick(); }
        }
    }

    // ---------- helpers ----------

    Session FindOnline(string handle) =>
        _sessions.Values.FirstOrDefault(o => o.Account != null && string.Equals(o.Account.handle, handle, StringComparison.OrdinalIgnoreCase));

    static void SavePosition(Session s)
    {
        var c = s.Account?.character;
        if (c == null) return;
        c.x = s.X; c.y = s.Y; c.z = s.Z; c.yaw = s.Yaw;
    }

    void Broadcast<T>(T msg) { foreach (var s in _sessions.Values) if (s.Account != null) s.Send(msg); }

    static float DistSq(Session a, Session b)
    {
        float dx = a.X - b.X, dz = a.Z - b.Z;
        return dx * dx + dz * dz;
    }

    static bool IsHexColor(string s) => s != null && s.Length == 7 && s[0] == '#' && s.Skip(1).All(Uri.IsHexDigit);

    void AddXp(Session s, int xp)
    {
        var c = s.Account.character;
        c.xp += Math.Max(0, xp);
        int before = c.level;
        while (c.xp >= c.level * XpPerLevel) { c.xp -= c.level * XpPerLevel; c.level++; }
        if (c.level > before) s.Send(new NoticeMsg { text = $"Level {c.level}.", level = "levelup" });
    }
}
