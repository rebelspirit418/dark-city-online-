using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkCity.Progression
{
    /// <summary>
    /// The simulation's alert level: rises with fights, gunshots and kills seen by the system, decays while you
    /// stay out of sight. Levels: 0 calm, 1 watched (security), 2 hunted (operatives), 3 lockdown (Agents appear).
    /// EnemySpawner reads Level to decide what to send.
    /// </summary>
    public class SystemAlert : MonoBehaviour
    {
        public static SystemAlert Instance { get; private set; }

        public float[] thresholds = { 20f, 55f, 100f };
        public float decayPerSecond = 2.5f;
        public float decayDelay = 8f;
        public float max = 140f;

        public float Value { get; private set; }
        public int Level { get; private set; }
        public event Action<int> LevelChanged;

        float _lastRaise;
        static readonly List<Func<bool>> SeenChecks = new List<Func<bool>>();

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Raise(float amount)
        {
            Value = Mathf.Min(max, Value + amount);
            _lastRaise = Time.time;
            Recalc();
        }

        public void Lower(float amount)
        {
            Value = Mathf.Max(0f, Value - amount);
            Recalc();
        }

        void Update()
        {
            if (Value <= 0f || Time.time - _lastRaise < decayDelay) return;
            Value = Mathf.Max(0f, Value - decayPerSecond * Time.deltaTime);
            Recalc();
        }

        void Recalc()
        {
            int lvl = 0;
            for (int i = 0; i < thresholds.Length; i++) if (Value >= thresholds[i]) lvl = i + 1;
            if (lvl == Level) return;
            Level = lvl;
            LevelChanged?.Invoke(lvl);
        }
    }
}
