using DarkCity.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkCity.UI
{
    /// <summary>
    /// Base for "walk up and press F" menus (vendors, trainers, mission contacts, hardline travel).
    /// Needs a trigger collider. Draws a prompt while the player is near and a panel while open.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class ProximityMenu : MonoBehaviour
    {
        public string displayName = "Contact";
        public string playerTag = "Player";
        public Key openKey = Key.F;

        protected bool Near { get; private set; }
        protected bool Open { get; private set; }
        protected Vector2 Scroll;

        void Reset() => GetComponent<Collider>().isTrigger = true;
        void OnTriggerEnter(Collider o) { if (o.transform.root.CompareTag(playerTag)) Near = true; }
        void OnTriggerExit(Collider o) { if (o.transform.root.CompareTag(playerTag)) { Near = false; CloseMenu(); } }

        protected virtual void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (Open && k.escapeKey.wasPressedThisFrame) { CloseMenu(); return; }
            if (Near && !Open && k[openKey].wasPressedThisFrame && UiState.TryOpen(this)) { Open = true; OnOpened(); }
        }

        protected void CloseMenu()
        {
            if (!Open) return;
            Open = false;
            UiState.Close(this);
        }

        protected virtual void OnOpened() { }
        protected abstract void DrawBody();

        void OnGUI()
        {
            UiState.EnsureStyles();
            if (Near && !Open && !UiState.AnyOpen)
                GUI.Label(new Rect(Screen.width / 2f - 150, Screen.height * 0.72f, 300, 28), $"[{openKey}] {displayName}", UiState.Text);
            if (!Open) return;
            var r = new Rect(Screen.width / 2f - 280, 70, 560, Screen.height - 140);
            GUI.Box(r, GUIContent.none, UiState.Panel);
            GUILayout.BeginArea(new Rect(r.x + 16, r.y + 12, r.width - 32, r.height - 24));
            GUILayout.Label(displayName.ToUpperInvariant(), UiState.Title);
            Scroll = GUILayout.BeginScrollView(Scroll);
            DrawBody();
            GUILayout.EndScrollView();
            if (GUILayout.Button("Close  [Esc]", UiState.Button)) CloseMenu();
            GUILayout.EndArea();
        }
    }
}
