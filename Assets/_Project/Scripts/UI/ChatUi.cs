using System.Collections.Generic;
using DarkCity.Net;
using DarkCity.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkCity.UI
{
    /// <summary>
    /// Chat box: Enter to type, Enter to send, Esc to cancel. Prefixes: /g global, /f faction, /p party,
    /// /w name text whisper; other slash commands go to the server (/help).
    /// Also shows server notices and loot.
    /// </summary>
    public class ChatUi : MonoBehaviour
    {
        public int visibleLines = 9;
        readonly List<string> _lines = new List<string>();
        string _input = "";
        bool _typing, _focusNext;
        int _openedFrame;

        void OnEnable()
        {
            var n = NetClient.Instance;
            if (!n) return;
            n.ChatReceived += OnChat;
            n.NoticeReceived += OnNotice;
            n.LootReceived += OnLoot;
            n.ErrorReceived += OnError;
            n.WorldEventReceived += OnEvent;
        }

        void OnDisable()
        {
            var n = NetClient.Instance;
            if (!n) return;
            n.ChatReceived -= OnChat;
            n.NoticeReceived -= OnNotice;
            n.LootReceived -= OnLoot;
            n.ErrorReceived -= OnError;
            n.WorldEventReceived -= OnEvent;
        }

        public void Add(string line)
        {
            _lines.Add(line);
            if (_lines.Count > 50) _lines.RemoveAt(0);
        }

        void OnChat(ChatMsg m) => Add(m.channel == ChatChannel.Whisper ? $"[w] {m.from} -> {m.to}: {m.text}" : $"[{m.channel}] {m.from}: {m.text}");
        void OnNotice(NoticeMsg m) => Add($"* {m.text}");
        void OnLoot(LootMsg m) => Add($"+ {Data.GameData.ItemName(m.itemId)} x{m.count}");
        void OnError(ErrorMsg m) => Add($"! {m.message}");
        void OnEvent(WorldEventMsg m) => Add($"SYSTEM: {m.text}");

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (!_typing && k.enterKey.wasPressedThisFrame && UiState.TryOpen(this)) { _typing = true; _focusNext = true; _input = ""; _openedFrame = Time.frameCount; }
        }

        void OnGUI()
        {
            UiState.EnsureStyles();
            float y = Screen.height - 60 - visibleLines * 22;
            int start = Mathf.Max(0, _lines.Count - visibleLines);
            for (int i = start; i < _lines.Count; i++, y += 22)
                GUI.Label(new Rect(20, y, 700, 22), _lines[i], UiState.Text);

            if (!_typing) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                if (Time.frameCount != _openedFrame) Submit();
                e.Use();
                return;
            }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Stop(); e.Use(); return; }
            GUI.SetNextControlName("chat");
            _input = GUI.TextField(new Rect(20, Screen.height - 50, 700, 28), _input, 240);
            if (_focusNext) { GUI.FocusControl("chat"); _focusNext = false; }
        }

        void Submit()
        {
            string t = _input.Trim();
            var n = NetClient.Instance;
            if (t.Length > 0)
            {
                if (n && n.Connected)
                {
                    string channel = ChatChannel.Area;
                    if (t.StartsWith("/g ")) { channel = ChatChannel.Global; t = t.Substring(3); }
                    else if (t.StartsWith("/f ")) { channel = ChatChannel.Faction; t = t.Substring(3); }
                    else if (t.StartsWith("/p ")) { channel = ChatChannel.Party; t = t.Substring(3); }
                    n.SendChat(t, channel);
                }
                else Add($"(offline) {t}");
            }
            Stop();
        }

        void Stop()
        {
            _typing = false;
            UiState.Close(this);
        }
    }
}
