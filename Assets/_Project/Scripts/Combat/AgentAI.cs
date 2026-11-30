using DarkCity.Progression;
using UnityEngine;

namespace DarkCity.Combat
{
    public enum EnemyRank { Thug, Security, Operative, Agent }

    /// <summary>
    /// Enemy fighter. Thugs are slow and readable; Agents are fast, dodge often and hit hard -
    /// something to escape from at low level. CharacterController steering, no NavMesh needed.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class AgentAI : MonoBehaviour
    {
        public EnemyRank rank = EnemyRank.Thug;
        public Transform target;
        public Animator animator;
        public string playerTag = "Player";
        public float sightRange = 25f;
        public float circleDistance = 3f;

        [Header("Auto-filled from rank (override after Awake if needed)")]
        public float moveSpeed, attackDamage, attackCooldown, telegraph, dodgeChance;
        public int xpReward, moneyReward;

        public bool Engaged { get; private set; }

        /// <summary>Raised when any enemy dies (network bridge reports kills to the server).</summary>
        public static event System.Action<AgentAI> Killed;

        CharacterController _cc;
        Health _hp;
        float _next, _hitAt = -1f, _vy, _strafeSign = 1f;
        Vector3 _knock, _dodge;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _hp = GetComponent<Health>();
            ApplyRank(rank);
            _strafeSign = Random.value < 0.5f ? -1f : 1f;
            _hp.Died += OnDied;
            _hp.Damaged += (_, src) =>
            {
                if (src && !target) target = src.transform;
                if (Random.value < dodgeChance) Dodge();
            };
        }

        /// <summary>Sets stats for a rank. Call after AddComponent to change the default rank.</summary>
        public void ApplyRank(EnemyRank r)
        {
            rank = r;
            switch (r)
            {
                case EnemyRank.Thug: Set(3.5f, 7f, 2.0f, 0.45f, 0f, 60f, 20, 30); break;
                case EnemyRank.Security: Set(4.5f, 10f, 1.6f, 0.38f, 0.1f, 90f, 40, 60); break;
                case EnemyRank.Operative: Set(6f, 14f, 1.2f, 0.3f, 0.25f, 140f, 90, 120); break;
                case EnemyRank.Agent: Set(9f, 25f, 0.8f, 0.22f, 0.55f, 400f, 400, 500); break;
            }
        }

        void Set(float speed, float dmg, float cd, float tel, float dodge, float health, int xp, int money)
        {
            moveSpeed = speed; attackDamage = dmg; attackCooldown = cd; telegraph = tel; dodgeChance = dodge;
            xpReward = xp; moneyReward = money;
            if (!_hp) _hp = GetComponent<Health>();
            _hp.maxHealth = health; _hp.Revive();
        }

        void Start()
        {
            if (!target) { var p = GameObject.FindGameObjectWithTag(playerTag); if (p) target = p.transform; }
            _next = Time.time + Random.Range(0.4f, attackCooldown);
        }

        public void Knockback(Vector3 v) => _knock = v * (rank == EnemyRank.Agent ? 0.3f : 1f);

        void Dodge()
        {
            _dodge = (Random.value < 0.5f ? transform.right : -transform.right) * 10f;
            if (animator) animator.SetTrigger("Dodge");
            Animation.AnimEvents.Fire(gameObject, "Dodge");
        }

        void Update()
        {
            if (_hp.IsDead) return;
            Vector3 move = Vector3.zero;
            if (_knock.sqrMagnitude > 0.01f) { move += _knock * 4f; _knock = Vector3.Lerp(_knock, Vector3.zero, 8f * Time.deltaTime); }
            if (_dodge.sqrMagnitude > 0.01f) { move += _dodge; _dodge = Vector3.Lerp(_dodge, Vector3.zero, 10f * Time.deltaTime); }

            if (target && target.gameObject.activeInHierarchy)
            {
                Vector3 to = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
                float d = to.magnitude;
                Engaged = d < sightRange;

                if (_hp.IsStunned) _hitAt = -1f;
                else if (_hitAt > 0f)
                {
                    if (Time.time >= _hitAt)
                    {
                        _hitAt = -1f;
                        if (d < 2.2f)
                        {
                            var mc = target.GetComponentInParent<MartialCombat>();
                            if (mc) mc.ReceiveHit(attackDamage, gameObject);
                            else
                            {
                                var hp = target.GetComponentInParent<Health>();
                                if (hp) hp.TakeDamage(attackDamage, gameObject);
                            }
                        }
                    }
                }
                else if (Engaged)
                {
                    if (to.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 12f * Time.deltaTime);
                    if (d < 1.8f && Time.time >= _next)
                    {
                        if (animator) animator.SetTrigger("Attack");
                        Animation.AnimEvents.Fire(gameObject, "Attack");
                        _hitAt = Time.time + telegraph;
                        _next = Time.time + attackCooldown * Random.Range(0.8f, 1.2f);
                    }
                    else if (Time.time >= _next) move += to.normalized * moveSpeed;
                    else
                    {
                        Vector3 radial = to.normalized * (d - circleDistance);
                        move += Vector3.ClampMagnitude(radial, moveSpeed) + Vector3.Cross(Vector3.up, to.normalized) * _strafeSign * moveSpeed * 0.4f;
                    }
                }
            }

            _vy = _cc.isGrounded ? -2f : _vy - 20f * Time.deltaTime;
            move.y = _vy;
            _cc.Move(move * Time.deltaTime);
            if (animator) animator.SetFloat("Speed", new Vector2(move.x, move.z).magnitude / Mathf.Max(0.1f, moveSpeed));
        }

        void OnDied()
        {
            if (animator) animator.SetTrigger("Die");
            Killed?.Invoke(this);
            OperativeProgress.AddXp(xpReward);
            OperativeProgress.AddMoney(moneyReward);
            if (SystemAlert.Instance) SystemAlert.Instance.Raise(rank == EnemyRank.Agent ? 20f : 6f);
            _cc.enabled = false;
            transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
            transform.position += Vector3.down * 0.6f;
            Destroy(gameObject, 6f);
        }
    }
}
