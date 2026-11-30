using System;
using System.Collections;
using DarkCity.Core;
using DarkCity.Player;
using UnityEngine;

namespace DarkCity.Combat
{
    [Serializable]
    public class MartialMove
    {
        public string id = "strike";
        public string animatorTrigger = "Light1";
        public float damage = 10f;
        public float range = 1.8f;
        public float radius = 0.9f;
        public float windup = 0.12f;
        public float activeTime = 0.1f;
        public float recovery = 0.25f;
        public float stun;
        public float knockback = 2f;
    }

    /// <summary>
    /// Martial arts: light/heavy strings, throws, blocking with a perfect-block window that counters,
    /// lock-on to the closest opponent. Reports hits to FocusMeter and to the network layer (OnHit).
    /// </summary>
    [RequireComponent(typeof(OperativeController), typeof(Health))]
    public class MartialCombat : MonoBehaviour
    {
        public Animator animator;
        public FocusMeter focus;
        public LayerMask targetMask = ~0;
        public float lockOnRadius = 8f;
        public float perfectBlockWindow = 0.18f;
        public float blockDamageReduction = 0.8f;
        public MartialMove counter = new MartialMove { id = "counter", animatorTrigger = "Counter", damage = 22, stun = 1f, knockback = 5 };

        public MartialMove[] lightString =
        {
            new MartialMove { id = "palm",  animatorTrigger = "Light1", damage = 8 },
            new MartialMove { id = "elbow", animatorTrigger = "Light2", damage = 10 },
            new MartialMove { id = "spin",  animatorTrigger = "Light3", damage = 15, knockback = 4 },
        };
        public MartialMove[] heavyString =
        {
            new MartialMove { id = "front_kick", animatorTrigger = "Heavy1", damage = 18, windup = 0.22f, recovery = 0.4f, stun = 0.4f },
            new MartialMove { id = "flying_kick", animatorTrigger = "Heavy2", damage = 28, windup = 0.3f, recovery = 0.55f, stun = 0.9f, knockback = 7 },
        };
        public MartialMove throwMove = new MartialMove { id = "throw", animatorTrigger = "Throw", damage = 20, range = 1.3f, windup = 0.2f, recovery = 0.6f, stun = 1.4f, knockback = 8 };

        public bool Blocking { get; private set; }
        public Transform LockTarget { get; private set; }

        /// <summary>Raised for every target hit: (target, move, final damage). NetClient forwards this.</summary>
        public event Action<Health, MartialMove, float> OnHit;

        OperativeController _move;
        Health _health;
        bool _busy;
        int _li, _hi;
        float _resetAt, _blockStartedAt;

        void Awake()
        {
            _move = GetComponent<OperativeController>();
            _health = GetComponent<Health>();
            if (!focus) focus = GetComponent<FocusMeter>();
        }

        void Update()
        {
            LockTarget = FindNearest();
            bool wantBlock = InputReader.BlockHeld && !_busy;
            if (wantBlock && !Blocking) _blockStartedAt = Time.time;
            Blocking = wantBlock;
            if (animator) animator.SetBool("Block", Blocking);
            if (Blocking || _busy || _move.IsDodging) return;

            if (Time.time > _resetAt) { _li = 0; _hi = 0; }
            if (InputReader.LightAttackPressed) StartCoroutine(Do(lightString[_li++ % lightString.Length]));
            else if (InputReader.HeavyAttackPressed) StartCoroutine(Do(heavyString[_hi++ % heavyString.Length]));
            else if (InputReader.GrabPressed) StartCoroutine(Do(throwMove));
        }

        /// <summary>Call instead of Health.TakeDamage for incoming melee, so blocks and counters work.</summary>
        public void ReceiveHit(float damage, GameObject attacker)
        {
            if (Blocking)
            {
                bool perfect = Time.time - _blockStartedAt <= perfectBlockWindow;
                if (perfect)
                {
                    if (focus) focus.OnPerfectBlock();
                    LockTarget = attacker ? attacker.transform : LockTarget;
                    StartCoroutine(Do(counter));
                    return;
                }
                damage *= 1f - blockDamageReduction;
            }
            _health.TakeDamage(damage, attacker);
        }

        IEnumerator Do(MartialMove m)
        {
            _busy = true;
            _move.MovementLocked = true;
            if (LockTarget)
            {
                Vector3 dir = Vector3.ProjectOnPlane(LockTarget.position - transform.position, Vector3.up);
                if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
            }
            if (animator) animator.SetTrigger(m.animatorTrigger);
            Animation.AnimEvents.Fire(gameObject, m.animatorTrigger);
            yield return new WaitForSeconds(m.windup);

            Vector3 c = transform.position + Vector3.up + transform.forward * m.range * 0.6f;
            foreach (var col in Physics.OverlapSphere(c, m.radius, targetMask, QueryTriggerInteraction.Ignore))
            {
                var hp = col.GetComponentInParent<Health>();
                if (!hp || hp == _health || hp.IsDead) continue;
                float dmg = m.damage * (focus ? focus.DamageMultiplier : 1f);
                var otherCombat = hp.GetComponent<MartialCombat>();
                if (otherCombat) otherCombat.ReceiveHit(dmg, gameObject);
                else hp.TakeDamage(dmg, gameObject, m.stun);
                var agent = hp.GetComponent<AgentAI>();
                if (agent) agent.Knockback((hp.transform.position - transform.position).normalized * m.knockback);
                if (focus) focus.OnHitLanded();
                OnHit?.Invoke(hp, m, dmg);
            }

            yield return new WaitForSeconds(m.activeTime + m.recovery);
            _resetAt = Time.time + 0.6f;
            _move.MovementLocked = false;
            _busy = false;
        }

        Transform FindNearest()
        {
            Transform best = null; float bestD = lockOnRadius * lockOnRadius;
            foreach (var col in Physics.OverlapSphere(transform.position, lockOnRadius, targetMask, QueryTriggerInteraction.Ignore))
            {
                var hp = col.GetComponentInParent<Health>();
                if (!hp || hp == _health || hp.IsDead) continue;
                float d = (hp.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = hp.transform; }
            }
            return best;
        }
    }
}
