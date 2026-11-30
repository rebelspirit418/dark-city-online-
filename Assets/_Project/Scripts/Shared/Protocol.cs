// Shared between the Unity client and the standalone server (linked into Server/DarkCity.Server.csproj).
// Wire format: one JSON object per line (UTF-8, '\n' terminated). Every message has a "type" field.
// Only plain public fields are used so both Unity JsonUtility and System.Text.Json (IncludeFields) can read them.
using System;

namespace DarkCity.Shared
{
    public static class MsgType
    {
        public const string Hello = "hello";             // C->S  protocol version
        public const string Login = "login";             // C->S  handle (+ token for returning players)
        public const string LoginOk = "login_ok";        // S->C  player id, token, character
        public const string Error = "error";             // S->C
        public const string CreateCharacter = "create_character"; // C->S
        public const string Move = "move";               // C->S  own transform, ~10 Hz
        public const string WorldState = "world_state";  // S->C  nearby players, ~10 Hz
        public const string PlayerLeft = "player_left";  // S->C
        public const string Chat = "chat";               // C<->S
        public const string AcceptMission = "accept_mission";   // C->S
        public const string MissionUpdate = "mission_update";   // S->C
        public const string Attack = "attack";           // C->S  PvP or duel hit claim
        public const string Damage = "damage";           // S->C
        public const string Ping = "ping";
        public const string Pong = "pong";

        // v2: economy
        public const string Inventory = "inventory";           // S->C  full inventory, equipped, money
        public const string BuyItem = "buy_item";              // C->S
        public const string SellItem = "sell_item";            // C->S
        public const string EquipItem = "equip_item";          // C->S
        public const string UseItem = "use_item";              // C->S  consumables
        public const string VendorList = "vendor_list";        // C->S request / S->C items of a vendor
        public const string Loot = "loot";                     // S->C  item granted
        // v2: progression
        public const string ReportKill = "report_kill";        // C->S  PvE kill claim (rate limited)
        public const string MissionProgress = "mission_progress"; // C->S objective completed
        public const string Progress = "progress";             // S->C  level, xp, money, standing, abilities
        public const string LearnAbility = "learn_ability";    // C->S
        public const string DiscoverHardline = "discover_hardline"; // C->S
        public const string FastTravel = "fast_travel";        // C->S
        public const string Teleport = "teleport";             // S->C
        // v2: social
        public const string PartyInvite = "party_invite";      // C->S target handle / S->C from handle
        public const string PartyRespond = "party_respond";    // C->S accept/decline
        public const string PartyLeave = "party_leave";        // C->S
        public const string PartyState = "party_state";        // S->C members
        public const string DuelChallenge = "duel_challenge";  // C->S target handle / S->C from handle
        public const string DuelRespond = "duel_respond";      // C->S
        public const string DuelState = "duel_state";          // S->C started / ended
        public const string Leaderboard = "leaderboard";       // C->S request / S->C rows
        public const string WorldEvent = "world_event";        // S->C broadcast
        public const string Notice = "notice";                 // S->C system text
    }

    public static class ChatChannel
    {
        public const string Area = "area";
        public const string Faction = "faction";
        public const string Global = "global";
        public const string Party = "party";
        public const string Whisper = "whisper";
    }

    public static class Faction
    {
        public const string None = "none";
        public const string Wardens = "wardens";
        public const string FreeSignal = "free_signal";
        public const string Brokers = "brokers";
        public static readonly string[] All = { Wardens, FreeSignal, Brokers };
    }

    [Serializable] public class Envelope { public string type; }

    [Serializable] public class HelloMsg { public string type = MsgType.Hello; public int version = Protocol.Version; }

    [Serializable] public class LoginMsg { public string type = MsgType.Login; public string handle; public string token; }

    [Serializable]
    public class CharacterData
    {
        public string handle;
        public string faction = Faction.None;
        public int level = 1;
        public int xp;
        public int money;
        public int bodyPreset;
        public string coatColorHex = "#101010";
        public string[] abilities = new string[0];
        public float x, y, z, yaw;
        public string hardline = "start";
    }

    [Serializable] public class LoginOkMsg { public string type = MsgType.LoginOk; public string playerId; public string token; public bool needsCharacter; public CharacterData character; }

    [Serializable] public class CreateCharacterMsg { public string type = MsgType.CreateCharacter; public string faction; public int bodyPreset; public string coatColorHex; }

    [Serializable] public class ErrorMsg { public string type = MsgType.Error; public string code; public string message; }

    [Serializable] public class MoveMsg { public string type = MsgType.Move; public float x, y, z, yaw; public float speed; public string anim; }

    [Serializable]
    public class PlayerSnapshot
    {
        public string id;
        public string handle;
        public string faction;
        public int level;
        public float x, y, z, yaw, speed;
        public string anim;
        public float health;
    }

    [Serializable] public class WorldStateMsg { public string type = MsgType.WorldState; public long tick; public PlayerSnapshot[] players = new PlayerSnapshot[0]; }

    [Serializable] public class PlayerLeftMsg { public string type = MsgType.PlayerLeft; public string id; }

    [Serializable] public class ChatMsg { public string type = MsgType.Chat; public string channel = "area"; public string from; public string to; public string text; }

    [Serializable] public class AcceptMissionMsg { public string type = MsgType.AcceptMission; public string missionId; }

    [Serializable] public class MissionUpdateMsg { public string type = MsgType.MissionUpdate; public string missionId; public string state; public int objectiveIndex; public int rewardXp; public int rewardMoney; }

    [Serializable] public class AttackMsg { public string type = MsgType.Attack; public string targetId; public string moveId; public float damage; }

    [Serializable] public class DamageMsg { public string type = MsgType.Damage; public string targetId; public string sourceId; public float amount; public float healthLeft; }

    [Serializable] public class PingMsg { public string type = MsgType.Ping; public long t; }

    // ----- v2 messages -----

    [Serializable] public class ItemStack { public string itemId; public int count = 1; }

    [Serializable] public class InventoryMsg { public string type = MsgType.Inventory; public int money; public ItemStack[] items = new ItemStack[0]; public string[] equipped = new string[0]; }

    [Serializable] public class ItemRequestMsg { public string type; public string itemId; public string vendorId; public int count = 1; }

    [Serializable] public class VendorItem { public string itemId; public string name; public string kind; public int price; public int levelRequired; public string faction; }

    [Serializable] public class VendorListMsg { public string type = MsgType.VendorList; public string vendorId; public VendorItem[] items = new VendorItem[0]; }

    [Serializable] public class LootMsg { public string type = MsgType.Loot; public string itemId; public int count = 1; public string source; }

    [Serializable] public class ReportKillMsg { public string type = MsgType.ReportKill; public string rank; public float x, y, z; }

    [Serializable] public class MissionProgressMsg { public string type = MsgType.MissionProgress; public string missionId; public int objectiveIndex; }

    [Serializable] public class StandingEntry { public string faction; public int value; }

    [Serializable]
    public class ProgressMsg
    {
        public string type = MsgType.Progress;
        public int level, xp, xpToNext, money;
        public StandingEntry[] standing = new StandingEntry[0];
        public string[] abilities = new string[0];
        public string[] hardlines = new string[0];
        public string activeMission;
        public int activeObjective;
    }

    [Serializable] public class IdMsg { public string type; public string id; }

    [Serializable] public class TeleportMsg { public string type = MsgType.Teleport; public float x, y, z, yaw; public string reason; }

    [Serializable] public class TargetMsg { public string type; public string target; public bool accept; }

    [Serializable] public class PartyMember { public string id; public string handle; public int level; public float health; }

    [Serializable] public class PartyStateMsg { public string type = MsgType.PartyState; public string leader; public PartyMember[] members = new PartyMember[0]; }

    [Serializable] public class DuelStateMsg { public string type = MsgType.DuelState; public string state; public string opponentId; public string opponentHandle; public string winner; }

    [Serializable] public class LeaderboardRow { public string handle; public string faction; public int level; public int kills; public int missions; }

    [Serializable] public class LeaderboardMsg { public string type = MsgType.Leaderboard; public string sortBy = "level"; public LeaderboardRow[] rows = new LeaderboardRow[0]; }

    [Serializable] public class WorldEventMsg { public string type = MsgType.WorldEvent; public string eventId; public string text; public float x, z, radius; public float seconds; }

    [Serializable] public class NoticeMsg { public string type = MsgType.Notice; public string text; public string level = "info"; }

    public static class Protocol
    {
        public const int Version = 2;
        public const int DefaultPort = 27850;
        public const int MaxLineBytes = 16 * 1024;
        public const float AreaOfInterest = 150f;   // players further away are not sent
        public const float MaxMoveSpeed = 25f;      // m/s, anti-teleport check (abilities included)
        public const int HandleMinLength = 3;
        public const int HandleMaxLength = 16;
        public const int MaxPartySize = 4;
        public const float HeartbeatSeconds = 15f;
        public const float TimeoutSeconds = 60f;
        public const int MaxMessagesPerSecond = 40;
        public const float DuelRange = 30f;
    }
}
