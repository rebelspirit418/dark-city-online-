using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>PvE kill rewards (rate-limited), mission chains with timed objectives, abilities, hardline discovery and travel.</summary>
public partial class GameServer
{
    static readonly string[] Ranks = { "Thug", "Security", "Operative", "Agent" };

    void SendProgress(Session s)
    {
        var a = s.Account; var c = a.character;
        s.Send(new ProgressMsg
        {
            level = c.level, xp = c.xp, xpToNext = c.level * XpPerLevel, money = c.money,
            standing = a.factionStanding.Select(kv => new StandingEntry { faction = kv.Key, value = kv.Value }).ToArray(),
            abilities = a.abilities.ToArray(),
            hardlines = a.hardlines.ToArray(),
            activeMission = a.activeMission,
            activeObjective = a.activeObjective
        });
    }

    void HandleKill(Session s, ReportKillMsg m)
    {
        if (!s.InWorld || !Ranks.Contains(m.rank)) return;
        var now = DateTime.UtcNow;
        while (s.RecentKills.Count > 0 && (now - s.RecentKills.Peek()).TotalSeconds > 60) s.RecentKills.Dequeue();
        if (s.RecentKills.Count >= _cat.Config.maxKillsPerMinute) { Strike(s, "kill rate"); return; }
        float dx = m.x - s.X, dz = m.z - s.Z;
        if (dx * dx + dz * dz > 60f * 60f) { Strike(s, "kill too far"); return; }
        s.RecentKills.Enqueue(now);

        int xp = _cat.KillXp(m.rank);
        int share = s.Party != null ? Math.Max(1, s.Party.Members.Count(p => DistSq(p, s) < 80f * 80f)) : 1;
        if (s.Party != null && share > 1)
        {
            foreach (var p in s.Party.Members.Where(p => DistSq(p, s) < 80f * 80f))
            {
                AddXp(p, (int)(xp * 1.2f / share));       // small party bonus
                SendProgress(p);
            }
        }
        else AddXp(s, xp);
        s.Account.character.money += _cat.KillMoney(m.rank);
        s.Account.kills++;
        RollLoot(s, m.rank);
        SendProgress(s);
        SendInventory(s);
    }

    void HandleAcceptMission(Session s, AcceptMissionMsg m)
    {
        var mission = _cat.Missions.Get(m.missionId);
        var a = s.Account; var c = a.character;
        if (mission == null) { s.Send(new ErrorMsg { code = "mission", message = "Unknown mission." }); return; }
        if (mission.faction != Faction.None && mission.faction != c.faction) { s.Send(new ErrorMsg { code = "mission", message = "Wrong faction." }); return; }
        if (c.level < mission.levelRequired) { s.Send(new ErrorMsg { code = "mission", message = "Level too low." }); return; }
        if (!string.IsNullOrEmpty(mission.requiresMission) && !a.completedMissions.Contains(mission.requiresMission))
        { s.Send(new ErrorMsg { code = "mission", message = "Not available yet." }); return; }
        a.activeMission = mission.missionId;
        a.activeObjective = 0;
        a.objectiveStartedAt = DateTime.UtcNow;
        s.Send(new MissionUpdateMsg { missionId = mission.missionId, state = "active", objectiveIndex = 0 });
        if (s.Party != null)
            foreach (var p in s.Party.Members.Where(p => p != s))
                p.Send(new NoticeMsg { text = $"{a.handle} started mission: {mission.title}" });
    }

    void HandleMissionProgress(Session s, MissionProgressMsg m)
    {
        var a = s.Account;
        if (a.activeMission != m.missionId || m.objectiveIndex != a.activeObjective) return;
        var mission = _cat.Missions.Get(m.missionId);
        if (mission == null) return;
        if ((DateTime.UtcNow - a.objectiveStartedAt).TotalSeconds < mission.minSecondsPerObjective) { Strike(s, "objective too fast"); return; }

        a.activeObjective++;
        a.objectiveStartedAt = DateTime.UtcNow;
        if (a.activeObjective < mission.objectives)
        {
            s.Send(new MissionUpdateMsg { missionId = mission.missionId, state = "active", objectiveIndex = a.activeObjective });
            return;
        }
        CompleteMission(s, mission);
        if (s.Party != null)
            foreach (var p in s.Party.Members.Where(p => p != s && p.Account.activeMission == mission.missionId && DistSq(p, s) < 100f * 100f))
                CompleteMission(p, mission);
    }

    void CompleteMission(Session s, ServerMission mission)
    {
        var a = s.Account; var c = a.character;
        bool repeat = a.completedMissions.Contains(mission.missionId);
        int xp = repeat ? mission.rewardXp / 4 : mission.rewardXp;
        int money = repeat ? mission.rewardMoney / 4 : mission.rewardMoney;
        AddXp(s, xp);
        c.money += money;
        if (mission.faction != Faction.None)
            a.factionStanding[mission.faction] = a.factionStanding.GetValueOrDefault(mission.faction) + mission.factionStanding;
        if (!repeat)
        {
            a.completedMissions.Add(mission.missionId);
            if (!string.IsNullOrEmpty(mission.rewardItem)) GrantItem(s, mission.rewardItem, 1, "mission");
        }
        a.activeMission = null;
        a.activeObjective = 0;
        _store.Save(a);
        s.Send(new MissionUpdateMsg { missionId = mission.missionId, state = "rewarded", rewardXp = xp, rewardMoney = money });
        SendProgress(s);
        SendInventory(s);
    }

    void HandleLearnAbility(Session s, IdMsg m)
    {
        var a = s.Account;
        if (m.id == null || !_cat.Abilities.TryGetValue(m.id, out var ab)) { s.Send(new ErrorMsg { code = "ability", message = "Unknown ability." }); return; }
        if (a.abilities.Contains(ab.abilityId)) return;
        if (a.character.level < ab.levelRequired) { s.Send(new ErrorMsg { code = "ability", message = $"Requires level {ab.levelRequired}." }); return; }
        if (!string.IsNullOrEmpty(ab.requires) && !a.abilities.Contains(ab.requires)) { s.Send(new ErrorMsg { code = "ability", message = "Learn the previous code first." }); return; }
        if (a.character.money < ab.cost) { s.Send(new ErrorMsg { code = "ability", message = "Not enough money." }); return; }
        a.character.money -= ab.cost;
        a.abilities.Add(ab.abilityId);
        a.character.abilities = a.abilities.ToArray();
        _store.Save(a);
        SendProgress(s);
    }

    void HandleDiscoverHardline(Session s, IdMsg m)
    {
        if (m.id == null || !_cat.Hardlines.TryGetValue(m.id, out var h)) return;
        float dx = h.x - s.X, dz = h.z - s.Z;
        if (dx * dx + dz * dz > 15f * 15f) { Strike(s, "hardline too far"); return; }
        var a = s.Account;
        a.character.hardline = h.hardlineId;
        if (!a.hardlines.Contains(h.hardlineId))
        {
            a.hardlines.Add(h.hardlineId);
            AddXp(s, 50);
            s.Send(new NoticeMsg { text = $"Hardline found: {h.name}" });
        }
        _store.Save(a);
        SendProgress(s);
    }

    void HandleFastTravel(Session s, IdMsg m)
    {
        var a = s.Account;
        if (m.id == null || !_cat.Hardlines.TryGetValue(m.id, out var h) || !a.hardlines.Contains(h.hardlineId))
        { s.Send(new ErrorMsg { code = "travel", message = "Unknown hardline." }); return; }
        if (s.DuelWith != null) { s.Send(new ErrorMsg { code = "travel", message = "Not during a duel." }); return; }
        if (a.character.money < h.travelCost) { s.Send(new ErrorMsg { code = "travel", message = "Not enough money." }); return; }
        a.character.money -= h.travelCost;
        a.character.hardline = h.hardlineId;
        s.X = h.x; s.Y = h.y; s.Z = h.z; s.Yaw = h.yaw;
        s.LastMoveAt = DateTime.UtcNow;
        s.Send(new TeleportMsg { x = h.x, y = h.y, z = h.z, yaw = h.yaw, reason = "fast_travel" });
        SendProgress(s);
    }
}
