using DarkCity.Core;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>Tracks which prototype menu is open, blocks gameplay input and frees the cursor while one is.</summary>
    public static class UiState
    {
        static object _owner;
        public static bool AnyOpen => _owner != null;
        public static bool IsOpen(object owner) => _owner == owner;

        public static bool TryOpen(object owner)
        {
            if (_owner != null && _owner != owner) return false;
            _owner = owner;
            InputReader.Blocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return true;
        }

        public static void Close(object owner)
        {
            if (_owner != owner) return;
            _owner = null;
            InputReader.Blocked = false;
        }

        public static GUIStyle Panel, Title, Text, Button;

        public static void EnsureStyles()
        {
            if (Panel != null) return;
            var green = new Color(0.6f, 1f, 0.7f);
            Panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(16, 16, 14, 14) };
            Title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            Title.normal.textColor = green;
            Text = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            Text.normal.textColor = new Color(0.85f, 0.95f, 0.88f);
            Button = new GUIStyle(GUI.skin.button) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
        }
    }
}
