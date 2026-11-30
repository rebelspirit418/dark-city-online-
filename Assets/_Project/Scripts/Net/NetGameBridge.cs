using DarkCity.Combat;
using DarkCity.Missions;
using DarkCity.Player;
using DarkCity.Progression;
using DarkCity.Shared;
using DarkCity.World;
using UnityEngine;

namespace DarkCity.Net
{
    /// <summary>
    /// Connects local gameplay to the server when online: kills, mission objectives, hardline discovery,
    /// server teleports, PvP damage, world events, authoritative progress and inventory.
    /// Offline, it does nothing and local progression stays in charge.
    /// </summary>
    public class NetGameBridge : MonoBehaviour
    {
        public OperativeController player;
        public Health playerHealth;

        NetClient Net => NetClient.Instance;
        bool Online => Net && Net.Connected && Net.PlayerId != null;

        void OnEnable()
        {
            AgentAI.Killed += OnKilled;
            Hardline.Entered += OnHardline;
            if (MissionSystem.Instance)
            {
                MissionSystem.Instance.Accepted += OnAccepted;
                MissionSystem.Instance.ObjectiveAdvanced += OnObjective;
                MissionSystem.Instance.Completed += OnCompleted;
            }
            if (Net)
            {
                Net.TeleportReceived += OnTeleport;
                Net.ProgressReceived += OperativeProgress.ApplyProgress;
                Net.InventoryReceived += OperativeProgress.ApplyInventory;
                Net.DamageReceived += OnDamage;
                Net.WorldEventReceived += OnWorldEvent;
                Net.LoggedIn += OnLoggedIn;
            }
        }

        void OnDisable()
        {
            AgentAI.Killed -= OnKilled;
            Hardline.Entered -= OnHardline;
            if (MissionSystem.Instance)
            {
                MissionSystem.Instance.Accepted -= OnAccepted;
                MissionSystem.Instance.ObjectiveAdvanced -= OnObjective;
                MissionSystem.Instance.Completed -= OnCompleted;
            }
            if (Net)
            {
                Net.TeleportReceived -= OnTeleport;
                Net.ProgressReceived -= OperativeProgress.ApplyProgress;
                Net.InventoryReceived -= OperativeProgress.ApplyInventory;
                Net.DamageReceived -= OnDamage;
                Net.WorldEventReceived -= OnWorldEvent;
                Net.LoggedIn -= OnLoggedIn;
            }
        }

        void OnLoggedIn(LoginOkMsg ok)
        {
            if (player && ok.character != null && !ok.needsCharacter && (ok.character.x != 0 || ok.character.z != 0))
                player.Teleport(new Vector3(ok.character.x, ok.character.y + 0.5f, ok.character.z), ok.character.yaw);
            var focus = player ? player.GetComponent<FocusMeter>() : null;
            if (focus) focus.affectTimeScale = false; // no world slow-mo in shared worlds
        }

        void OnKilled(AgentAI a)
        {
            if (MissionSystem.Instance) MissionSystem.Instance.ReportDefeated("");
            if (Online) Net.ReportKill(a.rank.ToString(), a.transform.position);
        }
        void OnHardline(Hardline h) { if (Online) Net.DiscoverHardline(h.hardlineId); }
        void OnAccepted(MissionDefinition m) { if (Online) Net.AcceptMission(m.missionId); }
        void OnObjective(MissionDefinition m, int newIndex) { if (Online) Net.ReportObjective(m.missionId, newIndex - 1); }
        void OnCompleted(MissionDefinition m)
        {
            if (Online) { Net.ReportObjective(m.missionId, m.objectives.Length - 1); return; }
            // Offline rewards (online the server grants them).
            var d = OperativeProgress.Data;
            bool repeat = d.completedMissions.Contains(m.missionId);
            OperativeProgress.AddXp(repeat ? m.rewardXp / 4 : m.rewardXp);
            OperativeProgress.AddMoney(repeat ? m.rewardMoney / 4 : m.rewardMoney);
            if (!repeat) d.completedMissions.Add(m.missionId);
            OperativeProgress.Save();
        }

        void OnTeleport(TeleportMsg t)
        {
            if (player) player.Teleport(new Vector3(t.x, t.y + 0.5f, t.z), t.yaw);
        }

        void OnDamage(DamageMsg d)
        {
            if (!playerHealth || d.targetId != Net.PlayerId) return;
            float diff = playerHealth.Current - d.healthLeft;
            if (diff > 0f) playerHealth.TakeDamage(diff, null);
        }

        void OnWorldEvent(WorldEventMsg e)
        {
            if (!player || !SystemAlert.Instance) return;
            Vector3 p = player.transform.position;
            float dx = p.x - e.x, dz = p.z - e.z;
            if (dx * dx + dz * dz <= e.radius * e.radius) SystemAlert.Instance.Raise(100f);
        }
    }
}
