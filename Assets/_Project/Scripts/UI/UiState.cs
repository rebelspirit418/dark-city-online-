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

        public static GUIStyle Panel, Title, Text, Button, Big, Small, Mono;
        public static Font HeadFont, BodyFont;
        public static Color Accent = new Color(0.35f, 1f, 0.55f);
        public static Color Ink = new Color(0.82f, 0.95f, 0.86f);

        /// <summary>
        /// 2000s menu look: dark translucent panels with an accent edge, condensed body font, heavy italic headings,
        /// buttons that light up in the accent colour on hover. Fonts are OFL (Assets/ThirdParty/Fonts/Resources).
        /// </summary>
        public static void EnsureStyles()
        {
            if (Panel != null) return;
            HeadFont = Resources.Load<Font>("Fonts/ShareTechMono-Regular");
            BodyFont = Resources.Load<Font>("Fonts/ShareTechMono-Regular");

            Panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 16, 16), border = new RectOffset(6, 2, 2, 2) };
            Panel.normal.background = Edge(new Color(0.02f, 0.02f, 0.03f, 0.88f), Accent, 4);

            Title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.BoldAndItalic, font = HeadFont };
            Title.normal.textColor = Accent;
            Text = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, font = BodyFont };
            Text.normal.textColor = Ink;
            Big = new GUIStyle(Title) { fontSize = 60 };
            Big.normal.textColor = Color.white;
            Small = new GUIStyle(Text) { fontSize = 17, wordWrap = false };
            Mono = new GUIStyle(Small) { font = HeadFont };

            Button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20, alignment = TextAnchor.MiddleLeft, font = BodyFont,
                padding = new RectOffset(18, 12, 8, 8), border = new RectOffset(6, 2, 2, 2), margin = new RectOffset(0, 0, 3, 3)
            };
            Button.normal.background = Edge(new Color(0.05f, 0.05f, 0.07f, 0.72f), new Color(1f, 1f, 1f, 0.12f), 3);
            Button.normal.textColor = Ink;
            Button.hover.background = Edge(new Color(Accent.r * 0.35f, Accent.g * 0.35f, Accent.b * 0.35f, 0.9f), Accent, 6);
            Button.hover.textColor = Color.white;
            Button.active.background = Edge(Accent * 0.8f, Color.white, 6);
            Button.active.textColor = Color.black;
            Button.focused = Button.hover;
            Button.onNormal = Button.hover;
        }

        /// <summary>Panel texture: flat fill with a solid accent strip on the left edge.</summary>
        public static Texture2D Edge(Color fill, Color edge, int edgePx)
        {
            var t = new Texture2D(16, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
            for (int x = 0; x < 16; x++)
                for (int y = 0; y < 4; y++)
                    t.SetPixel(x, y, x < Mathf.Min(edgePx, 6) ? edge : fill);
            t.Apply();
            return t;
        }

        /// <summary>Solid rectangle in a colour (HUD bars, segments).</summary>
        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Text with a hard 2px drop shadow, readable over bright neon.</summary>
        public static void Shadowed(Rect r, string text, GUIStyle style, Color color)
        {
            var c = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = c;
        }
    }
}
