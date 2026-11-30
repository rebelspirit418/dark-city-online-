using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>Chat channels and commands, parties, duels, PvP rules, leaderboards.</summary>
public partial class GameServer
{
    const float AttackRange = 3f;
    const float MaxAttackDamage = 60f;

    void HandleChat(Session s, ChatMsg m)
    {
        if (!s.InWorld || string.IsNullOrWhiteSpace(m.text)) return;
        var now = DateTime.UtcNow;
        if ((now - s.LastChatAt).TotalSeconds < 0.8) return;
        s.LastChatAt = now;
        string text = m.text.Trim();
        if (text.Length > 240) text = text[..240];
        if (text.StartsWith("/")) { HandleCommand(s, text); return; }

        string channel = m.channel switch
        {
            ChatChannel.Faction or ChatChannel.Global or ChatChannel.Party or ChatChannel.Whisper => m.channel,
            _ => ChatChannel.Area
        };
        var outMsg = new ChatMsg { channel = channel, from = s.Account.handle, text = text };
        switch (channel)
        {
            case ChatChannel.Whisper:
                var target = FindOnline(m.to);
                if (target == null) { s.Send(new NoticeMsg { text = $"{m.to} is not jacked in." }); return; }
                outMsg.to = target.Account.handle;
                target.Send(outMsg); s.Send(outMsg);
                return;
            case ChatChannel.Party:
                if (s.Party == null) { s.Send(new NoticeMsg { text = "You are not in a party." }); return; }
                foreach (var p in s.Party.Members) p.Send(outMsg);
                return;
            case ChatChannel.Global:
                foreach (var o in InWorld) o.Send(outMsg);
                return;
            case ChatChannel.Faction:
                foreach (var o in InWorld.Where(o => o.Account.character.faction == s.Account.character.faction)) o.Send(outMsg);
                return;
            default:
                float aoi = Protocol.AreaOfInterest * Protocol.AreaOfInterest;
                foreach (var o in InWorld.Where(o => DistSq(s, o) <= aoi)) o.Send(outMsg);
                return;
        }
    }

    // ---------- parties ----------

    void HandlePartyInvite(Session s, TargetMsg m)
    {
        var target = FindOnline(m.target);
        if (target == null || target == s || !target.InWorld) { s.Send(new NoticeMsg { text = "Player not found." }); return; }
        if (target.Party != null) { s.Send(new NoticeMsg { text = $"{target.Account.handle} is already in a party." }); return; }
        if (s.Party != null && s.Party.LeaderId != s.Id) { s.Send(new NoticeMsg { text = "Only the leader can invite." }); return; }
        if (s.Party != null && s.Party.Members.Count >= Protocol.MaxPartySize) { s.Send(new NoticeMsg { text = "Party is full." }); return; }
        target.PendingPartyFrom = s.Id;
        target.Send(new TargetMsg { type = MsgType.PartyInvite, target = s.Account.handle });
        s.Send(new NoticeMsg { text = $"Invite sent to {target.Account.handle}." });
    }

    void HandlePartyRespond(Session s, TargetMsg m)
    {
        var fromId = s.PendingPartyFrom;
        s.PendingPartyFrom = null;
        if (fromId == null || !_sessions.TryGetValue(fromId, out var leader)) return;
        if (!m.accept) { leader.Send(new NoticeMsg { text = $"{s.Account.handle} declined." }); return; }
        if (s.Party != null) return;
        leader.Party ??= new Party { LeaderId = leader.Id, Members = { leader } };
        if (leader.Party.Members.Count >= Protocol.MaxPartySize) { s.Send(new NoticeMsg { text = "Party is full." }); return; }
        leader.Party.Members.Add(s);
        s.Party = leader.Party;
        SendPartyState(s.Party);
    }

    void LeaveParty(Session s, bool silent)
    {
        var party = s.Party;
        if (party == null) return;
        party.Members.Remove(s);
        s.Party = null;
        if (!silent) s.Send(new PartyStateMsg());
        if (party.Members.Count <= 1)
        {
            foreach (var m in party.Members) { m.Party = null; m.Send(new PartyStateMsg()); }
            party.Members.Clear();
            return;
        }
        if (party.LeaderId == s.Id) party.LeaderId = party.Members[0].Id;
        SendPartyState(party);
    }

    void SendPartyState(Party party)
    {
        var msg = new PartyStateMsg
        {
            leader = party.LeaderId,
            members = party.Members.Select(m => new PartyMember { id = m.Id, handle = m.Account.handle, level = m.Account.character.level, health = m.Health }).ToArray()
        };
        foreach (var m in party.Members) m.Send(msg);
    }

    // ---------- duels ----------

    void HandleDuelChallenge(Session s, TargetMsg m)
    {
        var target = FindOnline(m.target);
        if (target == null || target == s || !target.InWorld) { s.Send(new NoticeMsg { text = "Player not found." }); return; }
        if (s.DuelWith != null || target.DuelWith != null) { s.Send(new NoticeMsg { text = "Someone is already in a duel." }); return; }
        if (DistSq(s, target) > Protocol.DuelRange * Protocol.DuelRange) { s.Send(new NoticeMsg { text = "Get closer to challenge." }); return; }
        target.PendingDuelFrom = s.Id;
        target.Send(new TargetMsg { type = MsgType.DuelChallenge, target = s.Account.handle });
        s.Send(new NoticeMsg { text = $"Challenge sent to {target.Account.handle}." });
    }

    void HandleDuelRespond(Session s, TargetMsg m)
    {
        var fromId = s.PendingDuelFrom;
        s.PendingDuelFrom = null;
        if (fromId == null || !_sessions.TryGetValue(fromId, out var challenger)) return;
        if (!m.accept) { challenger.Send(new NoticeMsg { text = $"{s.Account.handle} declined the duel." }); return; }
        if (challenger.DuelWith != null || s.DuelWith != null) return;
        challenger.DuelWith = s.Id; s.DuelWith = challenger.Id;
        challenger.Health = 100f; s.Health = 100f;
        challenger.Send(new DuelStateMsg { state = "started", opponentId = s.Id, opponentHandle = s.Account.handle });
        s.Send(new DuelStateMsg { state = "started", opponentId = challenger.Id, opponentHandle = challenger.Account.handle });
    }

    void EndDuel(Session loser, bool forfeit)
    {
        if (loser.DuelWith == null) return;
        _sessions.TryGetValue(loser.DuelWith, out var winner);
        loser.DuelWith = null;
        loser.Health = 100f;
        var msg = new DuelStateMsg { state = forfeit ? "forfeit" : "ended", winner = winner?.Account.handle };
        loser.Send(msg);
        if (winner != null)
        {
            winner.DuelWith = null;
            winner.Health = 100f;
            winner.Send(msg);
            AddXp(winner, 75);
            SendProgress(winner);
        }
    }

    /// <summary>PvP: allowed inside a duel, or between different factions outside parties. Never between party members.</summary>
    void HandleAttack(Session s, AttackMsg m)
    {
        if (!s.InWorld || m.targetId == null || !_sessions.TryGetValue(m.targetId, out var target) || !target.InWorld) return;
        var now = DateTime.UtcNow;
        if ((now - s.LastAttackAt).TotalSeconds < 0.15) return;
        s.LastAttackAt = now;
        if (DistSq(s, target) > AttackRange * AttackRange) return;

        bool inDuel = s.DuelWith == target.Id;
        bool sameParty = s.Party != null && s.Party == target.Party;
        bool rivalFactions = target.Account.character.faction != s.Account.character.faction;
        if (!inDuel && (sameParty || !rivalFactions || target.DuelWith != null)) return;

        float dmg = Math.Clamp(m.damage, 0f, MaxAttackDamage);
        target.Health = Math.Max(0f, target.Health - dmg);
        var dm = new DamageMsg { targetId = target.Id, sourceId = s.Id, amount = dmg, healthLeft = target.Health };
        target.Send(dm); s.Send(dm);
        if (target.Health > 0f) return;

        if (inDuel) EndDuel(target, forfeit: false);
        else
        {
            target.Health = 100f; // client respawns at its hardline
            AddXp(s, 40);
            s.Account.kills++;
            SendProgress(s);
        }
    }

    void HandleLeaderboard(Session s, LeaderboardMsg m)
    {
        string sortBy = m.sortBy is "kills" or "missions" ? m.sortBy : "level";
        var rows = _store.All.Where(a => a.character != null && a.character.faction != Faction.None)
            .Select(a => new LeaderboardRow { handle = a.handle, faction = a.character.faction, level = a.character.level, kills = a.kills, missions = a.completedMissions.Count });
        rows = sortBy switch
        {
            "kills" => rows.OrderByDescending(r => r.kills),
            "missions" => rows.OrderByDescending(r => r.missions),
            _ => rows.OrderByDescending(r => r.level)
        };
        s.Send(new LeaderboardMsg { sortBy = sortBy, rows = rows.Take(20).ToArray() });
    }
}
