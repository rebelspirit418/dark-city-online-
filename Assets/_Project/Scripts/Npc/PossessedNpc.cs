using DarkCity.Combat;
using DarkCity.Core;
using DarkCity.Progression;
using UnityEngine;

namespace DarkCity.Npc
{
    /// <summary>
    /// D9: ordinary pedestrian that can be taken over by the system. Possessed: eyes glow code-green, it stops,
    /// stares, then attacks as an enemy (AgentAI). Higher system alert makes possession more likely.
    /// CharacterController wandering, no NavMesh needed.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class PossessedNpc : MonoBehaviour
    {
        public Renderer[] eyeRenderers;
        public Color codeGreen = new Color(0.1f, 1f, 0.35f);
        public float glowIntensity = 6f;
        public float stareTime = 1.5f;
        public EnemyRank possessedRank = EnemyRank.Operative;
        public float walkSpeed = 1.4f;
        public float wanderRadius = 25f;
        public string playerTag = "Player";
        public float noticeRange = 18f;

        public bool Possessed { get; private set; }

        CharacterController _cc;
        Animator _anim;
        Vector3 _home, _dest;
        float _nextCheck, _attackAt = -1f, _vy, _pause;
        Transform _player;
        MaterialPropertyBlock _mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _anim = GetComponentInChildren<Animator>();
            _nextCheck = Time.time + Random.Range(5f, WorldRules.PossessionCheckInterval);
            _home = transform.position;
            PickDest();
        }

        void Start()
        {
            var p = GameObject.FindGameObjectWithTag(playerTag);
            if (p) _player = p.transform;
        }

        void PickDest()
        {
            Vector2 r = Random.insideUnitCircle * wanderRadius;
            _dest = _home + new Vector3(r.x, 0f, r.y);
        }

        void Update()
        {
            if (_attackAt > 0f)
            {
                if (_player)
                {
                    Vector3 to = Vector3.ProjectOnPlane(_player.position - transform.position, Vector3.up);
                    if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 5f * Time.deltaTime);
                }
                if (Time.time >= _attackAt) BecomeEnemy();
                return;
            }
            if (Possessed) return;

            Vector3 move = Vector3.zero;
            Vector3 toDest = Vector3.ProjectOnPlane(_dest - transform.position, Vector3.up);
            if (_pause > 0f) _pause -= Time.deltaTime;
            else if (toDest.magnitude < 1f) { PickDest(); _pause = Random.Range(1f, 4f); }
            else
            {
                move = toDest.normalized * walkSpeed;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toDest), 4f * Time.deltaTime);
            }
            _vy = _cc.isGrounded ? -2f : _vy - 20f * Time.deltaTime;
            move.y = _vy;
            var flags = _cc.Move(move * Time.deltaTime);
            if ((flags & CollisionFlags.Sides) != 0) PickDest();
            if (_anim) _anim.SetFloat("Speed", new Vector2(move.x, move.z).magnitude / 6f);

            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + WorldRules.PossessionCheckInterval;
                int alert = SystemAlert.Instance ? SystemAlert.Instance.Level : 0;
                float chance = WorldRules.PossessedNpcChance * (1 + alert * 2);
                bool playerClose = _player && Vector3.Distance(_player.position, transform.position) < noticeRange;
                if (playerClose && Random.value < chance) Possess();
            }
        }

        /// <summary>Force possession (alerts, mission scripts).</summary>
        public void Possess()
        {
            if (Possessed) return;
            Possessed = true;
            SetEyes(true);
            if (_anim) _anim.SetTrigger("Possessed");
            _attackAt = Time.time + stareTime;
        }

        void BecomeEnemy()
        {
            _attackAt = -1f;
            var ai = gameObject.AddComponent<AgentAI>();
            ai.ApplyRank(possessedRank);
            ai.target = _player;
            enabled = false;
        }

        void SetEyes(bool on)
        {
            if (eyeRenderers == null) return;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in eyeRenderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, on ? codeGreen * glowIntensity : Color.black);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
