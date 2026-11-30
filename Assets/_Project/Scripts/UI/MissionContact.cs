using DarkCity.Missions;
using DarkCity.Progression;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>Faction contact: text-only dialogue (no voice-over, D6), then offers a mission.</summary>
    public class MissionContact : ProximityMenu
    {
        [TextArea(2, 5)] public string[] dialogue = { "You're late. The city noticed you before I did." };
        public MissionDefinition mission;
        int _line;

        protected override void OnOpened() => _line = 0;

        protected override void DrawBody()
        {
            var ms = MissionSystem.Instance;
            var d = OperativeProgress.Data;
            if (_line < dialogue.Length)
            {
                GUILayout.Label(dialogue[_line], UiState.Text);
                if (GUILayout.Button("...", UiState.Button)) _line++;
                return;
            }
            if (!mission) { GUILayout.Label("Nothing for you right now.", UiState.Text); return; }
            GUILayout.Label(mission.title, UiState.Title);
            GUILayout.Label(mission.briefing, UiState.Text);
            GUILayout.Label($"Reward: {mission.rewardXp} XP, ${mission.rewardMoney}", UiState.Text);
            bool wrongFaction = mission.faction != Shared.Faction.None && mission.faction != d.faction;
            if (ms && ms.IsCompleted(mission.missionId)) GUILayout.Label("Done. Come back later.", UiState.Text);
            else if (ms && ms.Active == mission)
            {
                var o = ms.Current;
                GUILayout.Label(o != null ? $"Current: {o.description}" : "", UiState.Text);
            }
            else if (wrongFaction) GUILayout.Label("You are not one of us.", UiState.Text);
            else if (d.level < mission.levelRequired) GUILayout.Label($"Come back at level {mission.levelRequired}.", UiState.Text);
            else if (ms && GUILayout.Button("Accept", UiState.Button)) { ms.Accept(mission, d.level); CloseMenu(); }
        }
    }
}
