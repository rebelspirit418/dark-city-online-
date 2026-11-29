using UnityEngine;
using UnityEngine.AI;

namespace DarkCity.Combat
{
    public enum EnemyRank { Thug, Security, Operative, Agent }

    /// <summary>
    /// Enemy fighter. Thugs are slow and readable; Agents are fast, block often, dodge and hit hard.
    /// Agents should feel like something you escape from at low level.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    public class AgentAI : MonoBehaviour
    {
        public EnemyRank rank = EnemyRank.Thug;
        public Transform target;
        public Animator animator;
        public string playerTag = "Player";
        public float sightRange = 25f;

        [Header("Auto-filled from rank (override after Awake if needed)")]
        public float moveSpeed, attackDamage, attackCooldown, telegraph, dodgeChance;

        NavMeshAgent _nav;
        Health _hp;
        float _next, _hitAt = -1f;
        Vector3 _knock;

        void Awake()
        {
            _nav = GetComponent<NavMeshAgent>();
            _hp = GetComponent<Health>();
            ApplyRank(rank);
            _hp.Died += () =>
            {
                _nav.isStopped = true;
                if (animator) animator.SetTrigger("Die");
                foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
                Destroy(gameObject, 6f);
            };
            _hp.Damaged += (_, __) => { if (Random.value < dodgeChance) Dodge(); };
        }

        /// <summary>Sets stats for a rank. Call after AddComponent to change the default rank.</summary>
        public void ApplyRank(EnemyRank r)
        {
            rank = r;
            switch (r)
            {
                case EnemyRank.Thug: Set(3.5f, 7f, 2.0f, 0.45f, 0f, 60f); break;
                case EnemyRank.Security: Set(4.5f, 10f, 1.6f, 0.38f, 0.1f, 90f); break;
                case EnemyRank.Operative: Set(6f, 14f, 1.2f, 0.3f, 0.25f, 140f); break;
                case EnemyRank.Agent: Set(9f, 25f, 0.8f, 0.22f, 0.55f, 400f); break;
            }
            _nav.speed = moveSpeed;
        }

        void Set(float speed, float dmg, float cd, float tel, float dodge, float health)
        {
            moveSpeed = speed; attackDamage = dmg; attackCooldown = cd; telegraph = tel; dodgeChance = dodge;
            _hp.maxHealth = health; _hp.Heal(health);
        }

        void Start()
        {
            if (!target) { var p = GameObject.FindGameObjectWithTag(playerTag); if (p) target = p.transform; }
        }

        public void Knockback(Vector3 v) => _knock = v * (rank == EnemyRank.Agent ? 0.3f : 1f);

        void Dodge()
        {
            Vector3 side = Random.value < 0.5f ? transform.right : -transform.right;
            _nav.Move(side * 2.5f);
            if (animator) animator.SetTrigger("Dodge");
        }

        void Update()
        {
            if (_hp.IsDead || !target) return;
            if (_knock.sqrMagnitude > 0.01f) { _nav.Move(_knock * Time.deltaTime * 4f); _knock = Vector3.Lerp(_knock, Vector3.zero, 8f * Time.deltaTime); }
            if (_hp.IsStunned) { _nav.isStopped = true; _hitAt = -1f; return; }
            _nav.isStopped = false;

            float d = Vector3.Distance(transform.position, target.position);
            if (d > sightRange) { _nav.ResetPath(); return; }

            if (_hitAt > 0f)
            {
                if (Time.time >= _hitAt)
                {
                    _hitAt = -1f;
                    if (d < 2.2f)
                    {
                        var mc = target.GetComponentInParent<MartialCombat>();
                        if (mc) mc.ReceiveHit(attackDamage, gameObject);
                        else target.GetComponentInParent<Health>()?.TakeDamage(attackDamage, gameObject);
                    }
                }
                return;
            }

            if (d < 1.8f && Time.time >= _next)
            {
                _nav.isStopped = true;
                transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up));
                if (animator) animator.SetTrigger("Attack");
                _hitAt = Time.time + telegraph;
                _next = Time.time + attackCooldown * Random.Range(0.8f, 1.2f);
                return;
            }

            Vector3 dest = Time.time >= _next ? target.position
                : target.position + (transform.position - target.position).normalized * 3f;
            _nav.SetDestination(dest);
            if (animator) animator.SetFloat("Speed", _nav.velocity.magnitude / Mathf.Max(0.1f, _nav.speed));
        }
    }
}
