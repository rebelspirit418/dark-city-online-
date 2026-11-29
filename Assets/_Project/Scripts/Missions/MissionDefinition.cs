using System;
using UnityEngine;

namespace DarkCity.Missions
{
    public enum ObjectiveType { GoTo, Defeat, Interact, Escape, Survive }

    [Serializable]
    public class Objective
    {
        public ObjectiveType type;
        [TextArea] public string description;
        public string targetId;        // marker id, enemy group id or interactable id
        public int count = 1;          // enemies to defeat
        public float seconds;          // survive / escape duration
    }

    [CreateAssetMenu(menuName = "Dark City/Mission")]
    public class MissionDefinition : ScriptableObject
    {
        public string missionId;
        public string title;
        [TextArea] public string briefing;
        public string faction = Shared.Faction.None;   // none = available to everyone
        public string contactId;
        public int levelRequired = 1;
        public Objective[] objectives;
        public int rewardXp = 100;
        public int rewardMoney = 250;
        public int factionStanding = 10;
    }
}
