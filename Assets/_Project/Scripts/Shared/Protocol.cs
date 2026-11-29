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

    [Serializable] public class ChatMsg { public string type = MsgType.Chat; public string channel = "area"; public string from; public string text; }

    [Serializable] public class AcceptMissionMsg { public string type = MsgType.AcceptMission; public string missionId; }

    [Serializable] public class MissionUpdateMsg { public string type = MsgType.MissionUpdate; public string missionId; public string state; public int objectiveIndex; public int rewardXp; public int rewardMoney; }

    [Serializable] public class AttackMsg { public string type = MsgType.Attack; public string targetId; public string moveId; public float damage; }

    [Serializable] public class DamageMsg { public string type = MsgType.Damage; public string targetId; public string sourceId; public float amount; public float healthLeft; }

    [Serializable] public class PingMsg { public string type = MsgType.Ping; public long t; }

    public static class Protocol
    {
        public const int Version = 1;
        public const int DefaultPort = 27850;
        public const int MaxLineBytes = 16 * 1024;
        public const float AreaOfInterest = 150f;   // players further away are not sent
        public const float MaxMoveSpeed = 25f;      // m/s, anti-teleport check (abilities included)
        public const int HandleMinLength = 3;
        public const int HandleMaxLength = 16;
    }
}
