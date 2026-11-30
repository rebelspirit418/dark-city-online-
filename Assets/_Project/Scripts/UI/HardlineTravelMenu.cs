using DarkCity.Data;
using DarkCity.Net;
using DarkCity.Player;
using DarkCity.Progression;
using DarkCity.World;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>At a hardline: travel to any discovered hardline (costs a little; free offline).</summary>
    [RequireComponent(typeof(Hardline))]
    public class HardlineTravelMenu : ProximityMenu
    {
        protected override void Update()
        {
            openKey = UnityEngine.InputSystem.Key.T;
            base.Update();
        }

        protected override void DrawBody()
        {
            var d = OperativeProgress.Data;
            var net = NetClient.Instance;
            bool online = net && net.Connected;
            if (d.discoveredHardlines.Count == 0) GUILayout.Label("No other hardlines found yet.", UiState.Text);
            foreach (var id in d.discoveredHardlines)
            {
                GameData.Hardlines.TryGetValue(id, out var data);
                string label = data != null ? $"{data.name}  ${data.travelCost}" : id;
                if (GUILayout.Button(label, UiState.Button))
                {
                    if (online) net.FastTravel(id);
                    else TravelOffline(id);
                    CloseMenu();
                }
            }
        }

        void TravelOffline(string id)
        {
            foreach (var h in FindObjectsByType<Hardline>(FindObjectsSortMode.None))
            {
                if (h.hardlineId != id) continue;
                var p = GameObject.FindGameObjectWithTag(playerTag);
                var op = p ? p.GetComponent<OperativeController>() : null;
                if (op) op.Teleport(h.SpawnPosition, h.SpawnYaw);
                return;
            }
        }
    }
}
