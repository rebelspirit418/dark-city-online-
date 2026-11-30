using DarkCity.Net;
using DarkCity.Progression;
using DarkCity.Shared;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>
    /// Title screen: play offline or jack into a server (host + handle; the login token is remembered per server).
    /// New online characters go through the CharacterCreator; offline uses the local save.
    /// </summary>
    public class ConnectScreen : MonoBehaviour
    {
        public CharacterCreator creator;
        public GameObject[] enableWhenPlaying;

        string _host = "127.0.0.1", _port = Protocol.DefaultPort.ToString(), _handle = "", _status = "";
        bool _visible = true, _waiting;

        void Start()
        {
            _handle = PlayerPrefs.GetString("dc_handle", "");
            _host = PlayerPrefs.GetString("dc_host", _host);
            SetPlaying(false);
            UiState.TryOpen(this);
            if (creator) creator.enabled = false;
            var n = NetClient.Instance;
            if (n)
            {
                n.LoggedIn += OnLoggedIn;
                n.ErrorReceived += e => { if (_visible) { _status = e.message; _waiting = false; } };
            }
        }

        void SetPlaying(bool playing)
        {
            if (enableWhenPlaying == null) return;
            foreach (var g in enableWhenPlaying) if (g) g.SetActive(playing);
        }

        void OnLoggedIn(LoginOkMsg ok)
        {
            _waiting = false;
            if (ok.needsCharacter && creator)
            {
                _visible = false;
                UiState.Close(this);
                creator.enabled = true;
                creator.Finished += _ => SetPlaying(true);
            }
            else Begin();
        }

        void Begin()
        {
            _visible = false;
            UiState.Close(this);
            SetPlaying(true);
        }

        void PlayOffline()
        {
            if (OperativeProgress.Data.faction == Faction.None && creator)
            {
                _visible = false;
                UiState.Close(this);
                creator.enabled = true;
                creator.Finished += c => { OperativeProgress.Data.faction = c.faction; OperativeProgress.Save(); SetPlaying(true); };
            }
            else Begin();
        }

        void OnGUI()
        {
            if (!_visible) return;
            UiState.EnsureStyles();
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var r = new Rect(Screen.width / 2f - 220, Screen.height / 2f - 190, 440, 380);
            GUILayout.BeginArea(r);
            GUILayout.Label("DARK CITY ONLINE", UiState.Title);
            GUILayout.Space(10);
            if (GUILayout.Button("Play offline", UiState.Button, GUILayout.Height(40))) PlayOffline();
            GUILayout.Space(16);
            GUILayout.Label("Server", UiState.Text);
            GUILayout.BeginHorizontal();
            _host = GUILayout.TextField(_host, 64, GUILayout.Width(300));
            _port = GUILayout.TextField(_port, 6, GUILayout.Width(80));
            GUILayout.EndHorizontal();
            GUILayout.Label("Handle", UiState.Text);
            _handle = GUILayout.TextField(_handle, Protocol.HandleMaxLength);
            GUI.enabled = !_waiting && _handle.Length >= Protocol.HandleMinLength;
            if (GUILayout.Button(_waiting ? "Connecting..." : "Jack in", UiState.Button, GUILayout.Height(40))) Connect();
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(_status)) GUILayout.Label(_status, UiState.Text);
            if (GUILayout.Button("Quit", UiState.Button)) Application.Quit();
            GUILayout.EndArea();
        }

        void Connect()
        {
            var n = NetClient.Instance;
            if (!n) { _status = "Network component missing."; return; }
            n.host = _host.Trim();
            n.port = int.TryParse(_port, out var p) ? p : Protocol.DefaultPort;
            PlayerPrefs.SetString("dc_handle", _handle);
            PlayerPrefs.SetString("dc_host", n.host);
            _waiting = true;
            _status = "";
            if (!n.Connect(_handle.Trim())) { _waiting = false; _status = "Could not reach the server."; }
        }
    }
}
