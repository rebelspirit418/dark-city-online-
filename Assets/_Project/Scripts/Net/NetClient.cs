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
        public void SendAttack(string targetId, string moveId, float damage) => Send(new AttackMsg { targetId = targetId, moveId = moveId, damage = damage });

        void Update()
        {
            while (_inbox.TryDequeue(out var line)) Dispatch(line);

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
