using System;
using UnityEngine;

namespace DarkCity.Combat
{
    public class Health : MonoBehaviour
    {
        public float maxHealth = 100f;
        public bool isPlayer;
        public float stunThreshold = 25f;  // damage in one hit that causes stagger

        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public bool IsStunned => Time.time < _stunUntil;

        public event Action<float, GameObject> Damaged;  // amount, source
        public event Action Died;

        float _stunUntil;

        void Awake() => Current = maxHealth;

        public void TakeDamage(float amount, GameObject source, float stunSeconds = 0f)
        {
            if (IsDead) return;
            Current = Mathf.Max(0f, Current - amount);
            if (amount >= stunThreshold || stunSeconds > 0f)
                _stunUntil = Time.time + Mathf.Max(stunSeconds, 0.6f);
            Damaged?.Invoke(amount, source);
            if (IsDead) Died?.Invoke();
        }

        public void Heal(float amount) => Current = Mathf.Min(maxHealth, Current + amount);

        /// <summary>Full restore, also from dead (respawn, rank change).</summary>
        public void Revive() => Current = maxHealth;
    }
}
