using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using DarkCity.Shared;
using UnityEngine;

namespace DarkCity.Net
{
    /// <summary>
    /// TCP client for the Dark City server. JSON lines, background read thread, main-thread dispatch.
    /// Sends own position at sendRate; receives world state for RemotePlayerManager.
    /// </summary>
    public class NetClient : MonoBehaviour
    {
        public static NetClient Instance { get; private set; }

        public string host = "127.0.0.1";
        public int port = Protocol.DefaultPort;
        public float sendRate = 10f;
        public Transform localPlayer;

        public bool Connected => _tcp != null && _tcp.Connected;
        public string PlayerId { get; private set; }
        public CharacterData Character { get; private set; }

        public event Action<LoginOkMsg> LoggedIn;
        public event Action<WorldStateMsg> WorldStateReceived;
        public event Action<string> PlayerLeft;
        public event Action<ChatMsg> ChatReceived;
        public event Action<DamageMsg> DamageReceived;
        public event Action<MissionUpdateMsg> MissionUpdated;
        public event Action<ErrorMsg> ErrorReceived;
        public event Action Disconnected;
        public event Action<InventoryMsg> InventoryReceived;
        public event Action<ProgressMsg> ProgressReceived;
        public event Action<VendorListMsg> VendorListReceived;
        public event Action<LootMsg> LootReceived;
        public event Action<TeleportMsg> TeleportReceived;
        public event Action<NoticeMsg> NoticeReceived;
        public event Action<string> PartyInviteReceived;   // from handle
        public event Action<PartyStateMsg> PartyStateReceived;
        public event Action<string> DuelChallengeReceived; // from handle
        public event Action<DuelStateMsg> DuelStateReceived;
        public event Action<LeaderboardMsg> LeaderboardReceived;
        public event Action<WorldEventMsg> WorldEventReceived;

        public InventoryMsg LastInventory { get; private set; }
        public ProgressMsg LastProgress { get; private set; }
        float _pingTimer;

        TcpClient _tcp;
        StreamWriter _writer;
        Thread _reader;
        readonly ConcurrentQueue<string> _inbox = new ConcurrentQueue<string>();
        float _sendTimer;
        string TokenKey => $"dc_token_{host}_{port}";

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public bool Connect(string handle)
        {
            try
            {
                _tcp = new TcpClient { NoDelay = true };
                _tcp.Connect(host, port);
                var stream = _tcp.GetStream();
                _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                _reader = new Thread(() => ReadLoop(stream)) { IsBackground = true, Name = "DarkCityNetRead" };
                _reader.Start();
                Send(new HelloMsg());
                Send(new LoginMsg { handle = handle, token = PlayerPrefs.GetString(TokenKey, "") });
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Connect failed: {e.Message}");
                Close();
                return false;
            }
        }

        void ReadLoop(NetworkStream stream)
        {
            try
            {
                using var sr = new StreamReader(stream, Encoding.UTF8);
                string line;
                while ((line = sr.ReadLine()) != null) _inbox.Enqueue(line);
            }
            catch (Exception) { /* socket closed */ }
            _inbox.Enqueue("{\"type\":\"__disconnected\"}");
        }

        public void Send(object msg)
        {
            if (_writer == null) return;
            try { _writer.WriteLine(JsonUtility.ToJson(msg)); }
            catch (Exception e) { Debug.LogWarning($"Send failed: {e.Message}"); Close(); }
        }

        public void CreateCharacter(string faction, int bodyPreset, string coatHex) =>
            Send(new CreateCharacterMsg { faction = faction, bodyPreset = bodyPreset, coatColorHex = coatHex });

        public void SendChat(string text, string channel = "area") => Send(new ChatMsg { channel = channel, text = text });
        public void AcceptMission(string id) => Send(new AcceptMissionMsg { missionId = id });
        public void ReportMissionCompleted(string id) => Send(new MissionUpdateMsg { missionId = id, state = "completed" });
        public void ReportObjective(string missionId, int index) => Send(new MissionProgressMsg { missionId = missionId, objectiveIndex = index });
        public void ReportKill(string rank, Vector3 pos) => Send(new ReportKillMsg { rank = rank, x = pos.x, y = pos.y, z = pos.z });
        public void Buy(string vendorId, string itemId, int count = 1) => Send(new ItemRequestMsg { type = MsgType.BuyItem, vendorId = vendorId, itemId = itemId, count = count });
        public void Sell(string itemId, int count = 1) => Send(new ItemRequestMsg { type = MsgType.SellItem, itemId = itemId, count = count });
        public void Equip(string itemId) => Send(new ItemRequestMsg { type = MsgType.EquipItem, itemId = itemId });
        public void Use(string itemId) => Send(new ItemRequestMsg { type = MsgType.UseItem, itemId = itemId });
        public void RequestVendor(string vendorId) => Send(new IdMsg { type = MsgType.VendorList, id = vendorId });
        public void LearnAbility(string id) => Send(new IdMsg { type = MsgType.LearnAbility, id = id });
        public void DiscoverHardline(string id) => Send(new IdMsg { type = MsgType.DiscoverHardline, id = id });
        public void FastTravel(string id) => Send(new IdMsg { type = MsgType.FastTravel, id = id });
        public void InviteToParty(string handle) => Send(new TargetMsg { type = MsgType.PartyInvite, target = handle });
        public void RespondParty(bool accept) => Send(new TargetMsg { type = MsgType.PartyRespond, accept = accept });
        public void LeaveParty() => Send(new IdMsg { type = MsgType.PartyLeave });
        public void ChallengeDuel(string handle) => Send(new TargetMsg { type = MsgType.DuelChallenge, target = handle });
        public void RespondDuel(bool accept) => Send(new TargetMsg { type = MsgType.DuelRespond, accept = accept });
        public void RequestLeaderboard(string sortBy = "level") => Send(new LeaderboardMsg { sortBy = sortBy });
        public void Whisper(string to, string text) => Send(new ChatMsg { channel = ChatChannel.Whisper, to = to, text = text });
        public void SendAttack(string targetId, string moveId, float damage) => Send(new AttackMsg { targetId = targetId, moveId = moveId, damage = damage });

        void Update()
        {
            while (_inbox.TryDequeue(out var line)) Dispatch(line);

            if (Connected)
            {
                _pingTimer += Time.unscaledDeltaTime;
                if (_pingTimer >= Protocol.HeartbeatSeconds) { _pingTimer = 0f; Send(new PingMsg { t = DateTime.UtcNow.Ticks }); }
            }

            if (!Connected || !localPlayer || PlayerId == null) return;
            _sendTimer += Time.unscaledDeltaTime;
            if (_sendTimer < 1f / sendRate) return;
            _sendTimer = 0f;
            var p = localPlayer.position;
            var op = localPlayer.GetComponent<Player.OperativeController>();
            Send(new MoveMsg { x = p.x, y = p.y, z = p.z, yaw = localPlayer.eulerAngles.y, speed = op ? op.CurrentSpeed : 0f, anim = op ? op.AnimState : "idle" });
        }

        void Dispatch(string line)
        {
            Envelope env;
            try { env = JsonUtility.FromJson<Envelope>(line); }
            catch { return; }
            switch (env.type)
            {
                case MsgType.LoginOk:
                    var ok = JsonUtility.FromJson<LoginOkMsg>(line);
                    PlayerId = ok.playerId; Character = ok.character;
                    PlayerPrefs.SetString(TokenKey, ok.token); PlayerPrefs.Save();
                    LoggedIn?.Invoke(ok);
                    break;
                case MsgType.WorldState: WorldStateReceived?.Invoke(JsonUtility.FromJson<WorldStateMsg>(line)); break;
                case MsgType.PlayerLeft: PlayerLeft?.Invoke(JsonUtility.FromJson<PlayerLeftMsg>(line).id); break;
                case MsgType.Chat: ChatReceived?.Invoke(JsonUtility.FromJson<ChatMsg>(line)); break;
                case MsgType.Damage: DamageReceived?.Invoke(JsonUtility.FromJson<DamageMsg>(line)); break;
                case MsgType.MissionUpdate: MissionUpdated?.Invoke(JsonUtility.FromJson<MissionUpdateMsg>(line)); break;
                case MsgType.Error: ErrorReceived?.Invoke(JsonUtility.FromJson<ErrorMsg>(line)); break;
                case MsgType.Inventory: LastInventory = JsonUtility.FromJson<InventoryMsg>(line); InventoryReceived?.Invoke(LastInventory); break;
                case MsgType.Progress: LastProgress = JsonUtility.FromJson<ProgressMsg>(line); ProgressReceived?.Invoke(LastProgress); break;
                case MsgType.VendorList: VendorListReceived?.Invoke(JsonUtility.FromJson<VendorListMsg>(line)); break;
                case MsgType.Loot: LootReceived?.Invoke(JsonUtility.FromJson<LootMsg>(line)); break;
                case MsgType.Teleport: TeleportReceived?.Invoke(JsonUtility.FromJson<TeleportMsg>(line)); break;
                case MsgType.Notice: NoticeReceived?.Invoke(JsonUtility.FromJson<NoticeMsg>(line)); break;
                case MsgType.PartyInvite: PartyInviteReceived?.Invoke(JsonUtility.FromJson<TargetMsg>(line).target); break;
                case MsgType.PartyState: PartyStateReceived?.Invoke(JsonUtility.FromJson<PartyStateMsg>(line)); break;
                case MsgType.DuelChallenge: DuelChallengeReceived?.Invoke(JsonUtility.FromJson<TargetMsg>(line).target); break;
                case MsgType.DuelState: DuelStateReceived?.Invoke(JsonUtility.FromJson<DuelStateMsg>(line)); break;
                case MsgType.Leaderboard: LeaderboardReceived?.Invoke(JsonUtility.FromJson<LeaderboardMsg>(line)); break;
                case MsgType.WorldEvent: WorldEventReceived?.Invoke(JsonUtility.FromJson<WorldEventMsg>(line)); break;
                case MsgType.Pong: break;
                case "__disconnected": Close(); Disconnected?.Invoke(); break;
            }
        }

        public void Close()
        {
            try { _tcp?.Close(); } catch { }
            _tcp = null; _writer = null; PlayerId = null;
        }

        void OnApplicationQuit() => Close();
    }
}
