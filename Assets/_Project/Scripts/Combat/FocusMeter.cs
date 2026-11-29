using DarkCity.Core;
using UnityEngine;

namespace DarkCity.Combat
{
    /// <summary>
    /// Focus: fills by landing hits and perfect blocks, drains while active.
    /// Active focus slows the world (single-player) and buffs the operative's speed and damage.
    /// In online play the server ignores timeScale; focus then only grants the buff.
    /// </summary>
    public class FocusMeter : MonoBehaviour
    {
        public float max = 100f;
        public float drainPerSecond = 25f;
        public float gainPerHit = 6f;
        public float gainPerPerfectBlock = 15f;
        public float slowTimeScale = 0.35f;
        public float damageMultiplier = 1.5f;
        public bool affectTimeScale = true;   // turn off when connected to a server

        public float Value { get; private set; }
        public bool Active { get; private set; }
        public float Value01 => Value / max;
        public float DamageMultiplier => Active ? damageMultiplier : 1f;

        void Update()
        {
            if (InputReader.FocusPressed)
            {
                if (Active) Stop();
                else if (Value >= max * 0.25f) Begin();
            }

            if (!Active) return;
            Value -= drainPerSecond * Time.unscaledDeltaTime;
            if (Value <= 0f) { Value = 0f; Stop(); }
        }

        public void Add(float amount) => Value = Mathf.Min(max, Value + amount);
        public void OnHitLanded() => Add(gainPerHit);
        public void OnPerfectBlock() => Add(gainPerPerfectBlock);

        void Begin()
        {
            Active = true;
            if (affectTimeScale) { Time.timeScale = slowTimeScale; Time.fixedDeltaTime = 0.02f * slowTimeScale; }
        }

        void Stop()
        {
            Active = false;
            Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f;
        }

        void OnDisable() { if (Active) Stop(); }
    }
}
