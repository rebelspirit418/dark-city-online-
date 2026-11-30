using System.Linq;
using DarkCity.Data;
using DarkCity.Net;
using DarkCity.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkCity.UI
{
    /// <summary>I: inventory. Equip wearables/weapons, use consumables, see money and level. Online goes through the server.</summary>
    public class InventoryMenu : MonoBehaviour
    {
        public Combat.Health playerHealth;
        Vector2 _scroll;
        bool _open;

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.iKey.wasPressedThisFrame && !_open && UiState.TryOpen(this)) _open = true;
            else if (_open && (k.iKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) { _open = false; UiState.Close(this); }
        }

        void OnGUI()
        {
            if (!_open) return;
            UiState.EnsureStyles();
            var d = OperativeProgress.Data;
            var net = NetClient.Instance;
            bool online = net && net.Connected;
            var r = new Rect(Screen.width / 2f - 260, 80, 520, Screen.height - 160);
            GUI.Box(r, GUIContent.none, UiState.Panel);
            GUILayout.BeginArea(new Rect(r.x + 16, r.y + 12, r.width - 32, r.height - 24));
            GUILayout.Label("INVENTORY", UiState.Title);
            GUILayout.Label($"Level {d.level}   XP {d.xp}/{OperativeProgress.XpToNext}   ${d.money}{(online ? "" : "   (offline)")}", UiState.Text);
            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (var group in d.inventory.GroupBy(i => i))
            {
                var item = GameData.Item(group.Key);
                bool equipped = d.equipped.Contains(group.Key);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{GameData.ItemName(group.Key)}  x{group.Count()}{(equipped ? "  [equipped]" : "")}", UiState.Text, GUILayout.Width(300));
                if (item != null && !string.IsNullOrEmpty(item.slot) && GUILayout.Button(equipped ? "Unequip" : "Equip", UiState.Button, GUILayout.Width(90)))
                {
                    if (online) net.Equip(item.itemId);
                    else { if (equipped) d.equipped.Remove(item.itemId); else { d.equipped.RemoveAll(e => GameData.Item(e)?.slot == item.slot); d.equipped.Add(item.itemId); } OperativeProgress.Save(); }
                }
                if (item != null && item.kind == "consumable" && GUILayout.Button("Use", UiState.Button, GUILayout.Width(70)))
                {
                    if (online) net.Use(item.itemId);
                    else UseOffline(item);
                }
                GUILayout.EndHorizontal();
            }
            if (d.inventory.Count == 0) GUILayout.Label("Empty. Defeat enemies or visit vendors.", UiState.Text);
            GUILayout.EndScrollView();
            GUILayout.Label("[I] or [Esc] close", UiState.Text);
            GUILayout.EndArea();
        }

        void UseOffline(ItemData item)
        {
            var d = OperativeProgress.Data;
            if (!d.inventory.Remove(item.itemId)) return;
            if (item.effect == "heal" && playerHealth) playerHealth.Heal(item.value);
            if (item.effect == "xp") OperativeProgress.AddXp(item.value);
            OperativeProgress.Save();
        }
    }
}
