using System;
using DarkCity.Core;
using DarkCity.Net;
using DarkCity.Shared;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>
    /// D6: character creation before the first entry into the simulation.
    /// Narration is typewriter text on a dark screen, never voice-over.
    /// Steps: intro text -> body -> clothing -> coat color -> eyewear -> faction -> ability tree -> confirm -> jack-in text.
    /// Prototype UI with OnGUI; the preview model reacts through the events.
    /// </summary>
    public class CharacterCreator : MonoBehaviour
    {
        [Serializable] public class NarrationPage { [TextArea(2, 6)] public string text; public float holdSeconds = 1.5f; }

        public NarrationPage[] intro =
        {
            new NarrationPage { text = "You have always felt it. A flicker at the edge of the world." },
            new NarrationPage { text = "The streets repeat. The rain falls the same way twice." },
            new NarrationPage { text = "Tonight, a phone rings that should not exist." },
            new NarrationPage { text = "Before you answer, decide who you will be on the other side." },
        };
        public NarrationPage[] outro =
        {
            new NarrationPage { text = "Signal locked." },
            new NarrationPage { text = "Jacking in." },
        };

        public string[] bodyPresets = { "Lean", "Athletic", "Heavy", "Tall", "Short", "Wiry" };
        public string[] clothing = { "Long coat", "Leather jacket", "Suit", "Hoodie", "Tactical vest", "Monk robe" };
        public string[] eyewear = { "None", "Narrow shades", "Round shades", "Visor", "Mirror lenses" };
        public Color[] coatColors = { Color.black, new Color(0.15f, 0.15f, 0.17f), new Color(0.25f, 0.05f, 0.05f), new Color(0.05f, 0.12f, 0.08f), new Color(0.85f, 0.85f, 0.82f) };
        public string[] abilityTrees = { "Martial", "Hacker", "Infiltrator", "Support" };

        public event Action<int, int, int, Color> PreviewChanged; // body, clothing, eyewear, coat
        public event Action<CharacterChoice> Finished;

        [Serializable]
        public class CharacterChoice
        {
            public int body, clothing, eyewear, coatIndex, abilityTree;
            public string faction;
            public string coatHex;
        }

        enum Step { Intro, Body, Clothing, Coat, Eyewear, Faction, Tree, Confirm, Outro, Done }
        Step _step = Step.Intro;
        readonly CharacterChoice _c = new CharacterChoice { faction = Faction.FreeSignal };

        int _page;
        float _chars, _hold;
        GUIStyle _narr, _btn, _title;

        void Update()
        {
            if (_step != Step.Intro && _step != Step.Outro) return;
            var pages = _step == Step.Intro ? intro : outro;
            if (_page >= pages.Length) { Advance(); return; }
            var p = pages[_page];
            if (_chars < p.text.Length) _chars += WorldRules.TypewriterCharsPerSecond * Time.unscaledDeltaTime;
            else if ((_hold += Time.unscaledDeltaTime) >= p.holdSeconds) { _page++; _chars = 0; _hold = 0; }
            if (InputReader.InteractPressed || InputReader.JumpPressed)
            {
                if (_chars < p.text.Length) _chars = p.text.Length; else { _page++; _chars = 0; _hold = 0; }
            }
        }

        void Advance()
        {
            _page = 0; _chars = 0; _hold = 0;
            _step++;
            if (_step == Step.Done)
            {
                _c.coatHex = "#" + ColorUtility.ToHtmlStringRGB(coatColors[_c.coatIndex]);
                if (NetClient.Instance && NetClient.Instance.Connected)
                    NetClient.Instance.CreateCharacter(_c.faction, _c.body, _c.coatHex);
                Finished?.Invoke(_c);
                enabled = false;
            }
        }

        void OnGUI()
        {
            if (_narr == null)
            {
                _narr = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                _narr.normal.textColor = new Color(0.55f, 1f, 0.65f);
                _title = new GUIStyle(_narr) { fontSize = 22, alignment = TextAnchor.UpperCenter };
                _btn = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            }
            float w = Screen.width, h = Screen.height;

            if (_step == Step.Intro || _step == Step.Outro)
            {
                GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
                var pages = _step == Step.Intro ? intro : outro;
                if (_page < pages.Length)
                {
                    string t = pages[_page].text;
                    string shown = t.Substring(0, Mathf.Min(t.Length, (int)_chars));
                    bool cursor = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
                    GUI.Label(new Rect(w * 0.15f, h * 0.35f, w * 0.7f, h * 0.3f), shown + (cursor ? "_" : " "), _narr);
                }
                return;
            }

            var panel = new Rect(40, 60, 420, h - 120);
            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 16, panel.y + 16, panel.width - 32, panel.height - 32));
            switch (_step)
            {
                case Step.Body: Pick("BODY", bodyPresets, ref _c.body); break;
                case Step.Clothing: Pick("CLOTHING", clothing, ref _c.clothing); break;
                case Step.Eyewear: Pick("EYEWEAR", eyewear, ref _c.eyewear); break;
                case Step.Tree: Pick("FIRST ABILITY TREE", abilityTrees, ref _c.abilityTree); break;
                case Step.Coat:
                    GUILayout.Label("COAT COLOR", _title);
                    for (int i = 0; i < coatColors.Length; i++)
                    {
                        GUI.backgroundColor = coatColors[i];
                        if (GUILayout.Button(i == _c.coatIndex ? "[ selected ]" : " ", _btn, GUILayout.Height(40))) { _c.coatIndex = i; Preview(); }
                    }
                    GUI.backgroundColor = Color.white;
                    break;
                case Step.Faction:
                    GUILayout.Label("ALLEGIANCE", _title);
                    FactionButton(Faction.Wardens, "Wardens - keep the system stable");
                    FactionButton(Faction.FreeSignal, "Free Signal - wake people up");
                    FactionButton(Faction.Brokers, "Brokers - profit from both sides");
                    break;
                case Step.Confirm:
                    GUILayout.Label("CONFIRM", _title);
                    GUILayout.Label($"{bodyPresets[_c.body]}, {clothing[_c.clothing]}, {eyewear[_c.eyewear]}");
                    GUILayout.Label($"Faction: {_c.faction}   Tree: {abilityTrees[_c.abilityTree]}");
                    break;
            }
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (_step > Step.Body && GUILayout.Button("Back", _btn)) _step--;
            if (GUILayout.Button(_step == Step.Confirm ? "Answer the phone" : "Next", _btn)) Advance();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void Pick(string title, string[] options, ref int value)
        {
            GUILayout.Label(title, _title);
            for (int i = 0; i < options.Length; i++)
                if (GUILayout.Toggle(value == i, options[i], _btn)) { if (value != i) { value = i; Preview(); } }
        }

        void FactionButton(string id, string label)
        {
            if (GUILayout.Toggle(_c.faction == id, label, _btn)) _c.faction = id;
        }

        void Preview() => PreviewChanged?.Invoke(_c.body, _c.clothing, _c.eyewear, coatColors[_c.coatIndex]);
    }
}
