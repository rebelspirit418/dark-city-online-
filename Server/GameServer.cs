using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>
/// Authoritative-lite server: validates logins, movement speed, chat rate, attack range and mission rewards.
/// Broadcasts area-of-interest world state at 10 Hz. Autosaves every minute.
/// </summary>
public class GameServer
{
    const int TickRate = 10;
    const float AttackRange = 3f;
    const float MaxAttackDamage = 60f;
    const int XpPerLevel = 500;

    readonly int _port;
    readonly CharacterStore _store;
    readonly MissionCatalog _missions;
    readonly ConcurrentDictionary<string, Session> _sessions = new();
    long _tick;

    public GameServer(int port, CharacterStore store, MissionCatalog missions)
    {
        _port = port; _store = store; _missions = missions;
    }

    public int OnlineCount => _sessions.Count;

    public async Task RunAsync(CancellationToken ct)
    {
        var listener = new TcpListener(IPAddress.Any, _port);
        listener.Start();
        var tick = TickLoop(ct);
        var save = SaveLoop(ct);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var tcp = await listener.AcceptTcpClientAsync(ct);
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
            try { await Task.WhenAll(tick, save); } catch (OperationCanceledException) { }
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
                SavePosition(s);
                _store.Save(s.Account);
                Broadcast(new PlayerLeftMsg { id = s.Id });
            }
            Log.Info($"Disconnect {s.Id} ({OnlineCount} online)");
        }
    }

    Task OnLine(Session s, string line)
    {
        Envelope env;
        try { env = Json.Read<Envelope>(line); }
        catch { return Strike(s, "bad json"); }
        if (env?.type == null) return Strike(s, "no type");

        if (env.type == MsgType.Ping) { s.SendRaw(line.Replace("\"ping\"", "\"pong\"")); return Task.CompletedTask; }
        if (env.type == MsgType.Hello)
        {
            var h = Json.Read<HelloMsg>(line);
            if (h.version != Protocol.Version) { s.Send(new ErrorMsg { code = "version", message = $"Server protocol {Protocol.Version}, client {h.version}" }); s.Kick(); }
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

        switch (env.type)
        {
            case MsgType.CreateCharacter: HandleCreate(s, Json.Read<CreateCharacterMsg>(line)); break;
            case MsgType.Move: HandleMove(s, Json.Read<MoveMsg>(line)); break;
            case MsgType.Chat: HandleChat(s, Json.Read<ChatMsg>(line)); break;
            case MsgType.AcceptMission: HandleAcceptMission(s, Json.Read<AcceptMissionMsg>(line)); break;
            case MsgType.MissionUpdate: HandleMissionReport(s, Json.Read<MissionUpdateMsg>(line)); break;
            case MsgType.Attack: HandleAttack(s, Json.Read<AttackMsg>(line)); break;
            default: return Strike(s, $"unknown type {env.type}");
        }
        return Task.CompletedTask;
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
        if (_sessions.Values.Any(o => o != s && o.Account != null && string.Equals(o.Account.handle, m.handle, StringComparison.OrdinalIgnoreCase)))
        {
            s.Send(new ErrorMsg { code = "online", message = "This handle is already jacked in." });
            return;
        }
        var (acc, token) = _store.Login(m.handle, m.token);
        if (acc == null) { s.Send(new ErrorMsg { code = "auth", message = "Handle taken or wrong token." }); return; }

        s.Account = acc;
        acc.character ??= new CharacterData { handle = acc.handle };
        var c = acc.character;
        s.X = c.x; s.Y = c.y; s.Z = c.z; s.Yaw = c.yaw;
        s.Send(new LoginOkMsg { playerId = s.Id, token = token, needsCharacter = c.faction == Faction.None, character = c });
        Log.Info($"{s.Id} logged in as {acc.handle}");
    }

    void HandleCreate(Session s, CreateCharacterMsg m)
    {
        var c = s.Account.character;
        if (c.faction != Faction.None) { s.Send(new ErrorMsg { code = "exists", message = "Character already created." }); return; }
        if (!Faction.All.Contains(m.faction)) { s.Send(new ErrorMsg { code = "faction", message = "Unknown faction." }); return; }
        c.faction = m.faction;
        c.bodyPreset = Math.Clamp(m.bodyPreset, 0, 15);
        c.coatColorHex = IsHexColor(m.coatColorHex) ? m.coatColorHex : "#101010";
        _store.Save(s.Account);
        s.Send(new LoginOkMsg { playerId = s.Id, token = null, needsCharacter = false, character = c });
    }

    void HandleMove(Session s, MoveMsg m)
    {
        if (!s.InWorld) return;
        var now = DateTime.UtcNow;
        float dt = (float)Math.Max(0.05, (now - s.LastMoveAt).TotalSeconds);
        float dx = m.x - s.X, dy = m.y - s.Y, dz = m.z - s.Z;
        float dist = MathF.Sqrt(dx * dx + dz * dz);
        bool firstMove = s.X == 0 && s.Z == 0;
        if (!firstMove && dist / dt > Protocol.MaxMoveSpeed * 1.5f && dist > 2f)
        {
            // Too fast: snap the client back to the last known good position.
            s.Send(new ErrorMsg { code = "move", message = $"{s.X:0.##},{s.Y:0.##},{s.Z:0.##}" });
            Strike(s, $"speed {dist / dt:0.0} m/s");
            return;
        }
        if (float.IsNaN(m.x) || float.IsNaN(m.y) || float.IsNaN(m.z)) return;
        s.X = m.x; s.Y = m.y; s.Z = m.z; s.Yaw = m.yaw; s.Speed = m.speed;
        s.Anim = string.IsNullOrEmpty(m.anim) || m.anim.Length > 16 ? "idle" : m.anim;
        s.LastMoveAt = now;
    }

    void HandleChat(Session s, ChatMsg m)
    {
        if (!s.InWorld || string.IsNullOrWhiteSpace(m.text)) return;
        var now = DateTime.UtcNow;
        if ((now - s.LastChatAt).TotalSeconds < 1.0) return;
        s.LastChatAt = now;
        string text = m.text.Length > 200 ? m.text[..200] : m.text;
        var outMsg = new ChatMsg { channel = m.channel == "faction" ? "faction" : "area", from = s.Account.handle, text = text };
        foreach (var o in _sessions.Values)
        {
            if (!o.InWorld) continue;
            if (outMsg.channel == "faction" && o.Account.character.faction != s.Account.character.faction) continue;
            if (outMsg.channel == "area" && DistSq(s, o) > Protocol.AreaOfInterest * Protocol.AreaOfInterest) continue;
            o.Send(outMsg);
        }
    }

    void HandleAcceptMission(Session s, AcceptMissionMsg m)
    {
        var mission = _missions.Get(m.missionId);
        var c = s.Account.character;
        if (mission == null) { s.Send(new ErrorMsg { code = "mission", message = "Unknown mission." }); return; }
        if (mission.faction != Faction.None && mission.faction != c.faction) { s.Send(new ErrorMsg { code = "mission", message = "Wrong faction." }); return; }
        if (c.level < mission.levelRequired) { s.Send(new ErrorMsg { code = "mission", message = "Level too low." }); return; }
        s.Account.activeMission = mission.missionId;
        s.Send(new MissionUpdateMsg { missionId = mission.missionId, state = "active" });
    }

    /// <summary>Client reports completion; server grants rewards from its own catalog.</summary>
    void HandleMissionReport(Session s, MissionUpdateMsg m)
    {
        if (m.state != "completed" || s.Account.activeMission != m.missionId) return;
        var mission = _missions.Get(m.missionId);
        if (mission == null) return;
        var acc = s.Account; var c = acc.character;
        bool repeat = acc.completedMissions.Contains(mission.missionId);
        int xp = repeat ? mission.rewardXp / 4 : mission.rewardXp;
        int money = repeat ? mission.rewardMoney / 4 : mission.rewardMoney;
        c.xp += xp; c.money += money;
        while (c.xp >= c.level * XpPerLevel) { c.xp -= c.level * XpPerLevel; c.level++; }
        if (mission.faction != Faction.None)
            acc.factionStanding[mission.faction] = acc.factionStanding.GetValueOrDefault(mission.faction) + mission.factionStanding;
        if (!repeat) acc.completedMissions.Add(mission.missionId);
        acc.activeMission = null;
        _store.Save(acc);
        s.Send(new MissionUpdateMsg { missionId = mission.missionId, state = "rewarded", rewardXp = xp, rewardMoney = money });
    }

    void HandleAttack(Session s, AttackMsg m)
    {
        if (!s.InWorld || m.targetId == null || !_sessions.TryGetValue(m.targetId, out var target) || !target.InWorld) return;
        var now = DateTime.UtcNow;
        if ((now - s.LastAttackAt).TotalSeconds < 0.15) return;
        s.LastAttackAt = now;
        if (DistSq(s, target) > AttackRange * AttackRange) return;
        // PvP only between different factions.
        if (target.Account.character.faction == s.Account.character.faction) return;
        float dmg = Math.Clamp(m.damage, 0f, MaxAttackDamage);
        target.Health = Math.Max(0f, target.Health - dmg);
        var dm = new DamageMsg { targetId = target.Id, sourceId = s.Id, amount = dmg, healthLeft = target.Health };
        target.Send(dm); s.Send(dm);
        if (target.Health <= 0f) target.Health = 100f; // client respawns at its hardline
    }

    async Task TickLoop(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1000 / TickRate));
        while (await timer.WaitForNextTickAsync(ct))
        {
            _tick++;
            var all = _sessions.Values.Where(x => x.InWorld).ToArray();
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

    static void SavePosition(Session s)
    {
        var c = s.Account?.character;
        if (c == null) return;
        c.x = s.X; c.y = s.Y; c.z = s.Z; c.yaw = s.Yaw;
    }

    void Broadcast<T>(T msg) { foreach (var s in _sessions.Values) s.Send(msg); }

    static float DistSq(Session a, Session b)
    {
        float dx = a.X - b.X, dz = a.Z - b.Z;
        return dx * dx + dz * dz;
    }

    static bool IsHexColor(string s) =>
        s != null && s.Length == 7 && s[0] == '#' && s.Skip(1).All(Uri.IsHexDigit);
}
