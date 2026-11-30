using DarkCity.Shared;

namespace DarkCity.Server;

/// <summary>Slash commands for everyone (/help, /who, /w, /party, /duel, /stuck) and admins (/kick, /ban, /give, /money, /event, /tp, /save).</summary>
public partial class GameServer
{
    void HandleCommand(Session s, string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string cmd = parts[0].ToLowerInvariant();
        string Arg(int i) => parts.Length > i ? parts[i] : null;
        void Say(string t) => s.Send(new NoticeMsg { text = t });

        switch (cmd)
        {
            case "/help":
                Say("/who  /w <handle> <text>  /g <text>  /f <text>  /p <text>  /invite <handle>  /leave  /duel <handle>  /top [level|kills|missions]  /stuck");
                if (s.IsAdmin) Say("admin: /kick /ban /give <h> <item> [n] /money <h> <n> /event <seconds> <text> /tp <h> /save");
                return;
            case "/who":
                Say($"{OnlineCount} online: " + string.Join(", ", InWorld.Take(40).Select(o => $"{o.Account.handle}({o.Account.character.level})")));
                return;
            case "/w":
                if (parts.Length < 3) { Say("Usage: /w <handle> <text>"); return; }
                HandleChatRaw(s, ChatChannel.Whisper, string.Join(' ', parts.Skip(2)), Arg(1));
                return;
            case "/g": HandleChatRaw(s, ChatChannel.Global, string.Join(' ', parts.Skip(1)), null); return;
            case "/f": HandleChatRaw(s, ChatChannel.Faction, string.Join(' ', parts.Skip(1)), null); return;
            case "/p": HandleChatRaw(s, ChatChannel.Party, string.Join(' ', parts.Skip(1)), null); return;
            case "/invite": HandlePartyInvite(s, new TargetMsg { target = Arg(1) }); return;
            case "/leave": LeaveParty(s, silent: false); return;
            case "/duel": HandleDuelChallenge(s, new TargetMsg { target = Arg(1) }); return;
            case "/top": HandleLeaderboard(s, new LeaderboardMsg { sortBy = Arg(1) ?? "level" }); return;
            case "/stuck":
                var hl = s.Account.character.hardline;
                if (hl != null && _cat.Hardlines.TryGetValue(hl, out var h))
                {
                    s.X = h.x; s.Y = h.y; s.Z = h.z; s.LastMoveAt = DateTime.UtcNow;
                    s.Send(new TeleportMsg { x = h.x, y = h.y, z = h.z, yaw = h.yaw, reason = "stuck" });
                }
                return;
        }

        if (!s.IsAdmin) { Say("Unknown command. /help"); return; }
        var target = Arg(1) != null ? FindOnline(Arg(1)) : null;
        switch (cmd)
        {
            case "/kick":
                if (target == null) { Say("Not online."); return; }
                target.Send(new ErrorMsg { code = "kicked", message = "Disconnected by an admin." });
                target.Kick();
                return;
            case "/ban":
                var acc = _store.Find(Arg(1));
                if (acc == null) { Say("No such handle."); return; }
                acc.banned = true; _store.Save(acc);
                target?.Kick();
                Say($"{acc.handle} banned.");
                return;
            case "/give":
                if (target == null || Arg(2) == null) { Say("Usage: /give <handle> <item> [count]"); return; }
                int n = int.TryParse(Arg(3), out var cnt) ? cnt : 1;
                Say(GrantItem(target, Arg(2), n, "admin") ? "Given." : "Unknown or unstackable item.");
                SendInventory(target);
                return;
            case "/money":
                if (target == null || !int.TryParse(Arg(2), out var amount)) { Say("Usage: /money <handle> <amount>"); return; }
                target.Account.character.money = Math.Max(0, target.Account.character.money + amount);
                SendInventory(target); SendProgress(target);
                return;
            case "/event":
                float secs = float.TryParse(Arg(1), out var sec) ? sec : 120f;
                string evText = string.Join(' ', parts.Skip(2));
                StartWorldEvent("admin_event", string.IsNullOrWhiteSpace(evText) ? "System lockdown in progress." : evText, s.X, s.Z, 200f, secs);
                return;
            case "/tp":
                if (target == null) { Say("Not online."); return; }
                s.X = target.X; s.Y = target.Y; s.Z = target.Z; s.LastMoveAt = DateTime.UtcNow;
                s.Send(new TeleportMsg { x = target.X, y = target.Y, z = target.Z, yaw = target.Yaw, reason = "admin" });
                return;
            case "/save":
                _store.SaveAll(); Say("Saved.");
                return;
            default:
                Say("Unknown command. /help");
                return;
        }
    }

    void HandleChatRaw(Session s, string channel, string text, string to)
    {
        s.LastChatAt = DateTime.MinValue;
        HandleChat(s, new ChatMsg { channel = channel, text = text, to = to });
    }

    /// <summary>Broadcast a world event (e.g. lockdown zone). Clients raise their local system alert inside the radius.</summary>
    public void StartWorldEvent(string id, string text, float x, float z, float radius, float seconds)
    {
        Broadcast(new WorldEventMsg { eventId = id, text = text, x = x, z = z, radius = radius, seconds = seconds });
        Log.Info($"World event {id}: {text}");
    }
}
