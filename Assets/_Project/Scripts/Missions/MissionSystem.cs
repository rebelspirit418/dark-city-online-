using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkCity.Missions
{
    /// <summary>
    /// Tracks the active mission and its objectives. Game code reports events
    /// (ReportReached / ReportDefeated / ReportInteracted / ReportEscaped). Works offline;
    /// when online, NetClient mirrors accept/complete to the server.
    /// </summary>
    public class MissionSystem : MonoBehaviour
    {
        public static MissionSystem Instance { get; private set; }

        public MissionDefinition Active { get; private set; }
        public int ObjectiveIndex { get; private set; }
        public Objective Current => Active && ObjectiveIndex < Active.objectives.Length ? Active.objectives[ObjectiveIndex] : null;
        public float ObjectiveTimer { get; private set; }

        public event Action<MissionDefinition> Accepted;
        public event Action<MissionDefinition, int> ObjectiveAdvanced;
        public event Action<MissionDefinition> Completed;
        public event Action<MissionDefinition> Failed;

        readonly HashSet<string> _completed = new HashSet<string>();
        int _progress;

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public bool IsCompleted(string id) => _completed.Contains(id);

        public bool Accept(MissionDefinition m, int playerLevel)
        {
            if (Active || !m || m.levelRequired > playerLevel) return false;
            Active = m; ObjectiveIndex = 0; _progress = 0; ObjectiveTimer = 0f;
            Accepted?.Invoke(m);
            return true;
        }

        public void Abandon()
        {
            if (!Active) return;
            var m = Active; Active = null;
            Failed?.Invoke(m);
        }

        void Update()
        {
            var o = Current;
            if (o == null) return;
            if (o.type == ObjectiveType.Survive || o.type == ObjectiveType.Escape)
            {
                ObjectiveTimer += Time.deltaTime;
                if (o.type == ObjectiveType.Survive && ObjectiveTimer >= o.seconds) Advance();
            }
        }

        public void ReportReached(string markerId) { if (Matches(ObjectiveType.GoTo, markerId)) Advance(); }
        public void ReportInteracted(string id) { if (Matches(ObjectiveType.Interact, id)) Advance(); }
        public void ReportEscaped() { if (Current != null && Current.type == ObjectiveType.Escape) Advance(); }

        public void ReportDefeated(string groupId)
        {
            if (!Matches(ObjectiveType.Defeat, groupId)) return;
            if (++_progress >= Current.count) Advance();
        }

        public void ReportPlayerDied() => Abandon();

        bool Matches(ObjectiveType t, string id) =>
            Current != null && Current.type == t && (string.IsNullOrEmpty(Current.targetId) || Current.targetId == id);

        void Advance()
        {
            ObjectiveIndex++; _progress = 0; ObjectiveTimer = 0f;
            if (ObjectiveIndex >= Active.objectives.Length)
            {
                var m = Active; Active = null;
                _completed.Add(m.missionId);
                Completed?.Invoke(m);
            }
            else ObjectiveAdvanced?.Invoke(Active, ObjectiveIndex);
        }
    }
}
