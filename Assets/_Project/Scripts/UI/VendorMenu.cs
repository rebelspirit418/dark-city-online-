using System.Linq;
using DarkCity.Data;
using DarkCity.Net;
using DarkCity.Progression;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>Vendor NPC (arms_dealer, tailor, code_broker). Buy and sell; online purchases are validated by the server.</summary>
    public class VendorMenu : ProximityMenu
    {
        public string vendorId = "arms_dealer";
        string _status;

        protected override void OnOpened()
        {
            _status = null;
            var n = NetClient.Instance;
            if (n && n.Connected) n.RequestVendor(vendorId);
        }

        protected override void DrawBody()
        {
            var d = OperativeProgress.Data;
            var net = NetClient.Instance;
            bool online = net && net.Connected;
            GUILayout.Label($"Money: ${d.money}", UiState.Text);
            foreach (var item in GameData.Items.Values.Where(i => i.vendors.Contains(vendorId)))
            {
                bool locked = d.level < item.levelRequired || (item.faction != "none" && item.faction != d.faction);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{item.name}  ${item.price}{(item.levelRequired > 1 ? $"  (lv {item.levelRequired})" : "")}{(item.faction != "none" ? $"  [{item.faction}]" : "")}", UiState.Text, GUILayout.Width(360));
                GUI.enabled = !locked && d.money >= item.price;
                if (GUILayout.Button("Buy", UiState.Button, GUILayout.Width(70)))
                {
                    if (online) { net.Buy(vendorId, item.itemId); _status = "Purchase sent."; }
                    else BuyOffline(item);
                }
                GUI.enabled = OperativeProgress.Count(item.itemId) > 0;
                if (GUILayout.Button("Sell", UiState.Button, GUILayout.Width(70)))
                {
                    if (online) net.Sell(item.itemId);
                    else { d.inventory.Remove(item.itemId); d.equipped.Remove(item.itemId); OperativeProgress.AddMoney(item.price / 4); OperativeProgress.Save(); }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (_status != null) GUILayout.Label(_status, UiState.Text);
        }

        void BuyOffline(ItemData item)
        {
            var d = OperativeProgress.Data;
            if (!item.stackable && d.inventory.Contains(item.itemId)) { _status = "Already owned."; return; }
            if (!OperativeProgress.TrySpend(item.price)) { _status = "Not enough money."; return; }
            d.inventory.Add(item.itemId);
            OperativeProgress.Save();
            _status = $"Bought {item.name}.";
        }
    }
}
