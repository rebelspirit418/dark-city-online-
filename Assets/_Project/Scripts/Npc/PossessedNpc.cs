using DarkCity.Combat;
using DarkCity.Core;
using UnityEngine;
using UnityEngine.AI;

namespace DarkCity.Npc
{
    /// <summary>
    /// D9: ordinary pedestrian that can be taken over by the system. When possessed, its eyes glow green with
    /// code, it stops, stares, then attacks as an enemy (AgentAI). Possession can also be triggered by alerts.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    public class PossessedNpc : MonoBehaviour
    {
        public Renderer[] eyeRenderers;
        public Color codeGreen = new Color(0.1f, 1f, 0.35f);
        public float glowIntensity = 6f;
        public float stareTime = 1.5f;
        public EnemyRank possessedRank = EnemyRank.Operative;
        public float wanderRadius = 30f;
        public string playerTag = "Player";
        public float noticeRange = 18f;

        public bool Possessed { get; private set; }

        NavMeshAgent _nav;
        Animator _anim;
        float _nextCheck, _attackAt = -1f;
        Transform _player;
        MaterialPropertyBlock _mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            _nav = GetComponent<NavMeshAgent>();
            _anim = GetComponentInChildren<Animator>();
            _nextCheck = Time.time + Random.Range(5f, WorldRules.PossessionCheckInterval);
        }

        void Start()
        {
            var p = GameObject.FindGameObjectWithTag(playerTag);
            if (p) _player = p.transform;
            Wander();
        }

        void Update()
        {
            if (_attackAt > 0f)
            {
                if (_player) transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(Vector3.ProjectOnPlane(_player.position - transform.position, Vector3.up)), 5f * Time.deltaTime);
                if (Time.time >= _attackAt) BecomeEnemy();
                return;
            }
            if (Possessed) return;

            if (!_nav.pathPending && _nav.remainingDistance < 1f) Wander();
            if (_anim) _anim.SetFloat("Speed", _nav.velocity.magnitude / Mathf.Max(0.1f, _nav.speed));

            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + WorldRules.PossessionCheckInterval;
                bool playerClose = _player && Vector3.Distance(_player.position, transform.position) < noticeRange;
                if (playerClose && Random.value < WorldRules.PossessedNpcChance) Possess();
            }
        }

        void Wander()
        {
            Vector3 r = transform.position + Random.insideUnitSphere * wanderRadius;
            if (NavMesh.SamplePosition(r, out var hit, 5f, NavMesh.AllAreas)) _nav.SetDestination(hit.position);
        }

        /// <summary>Force possession (alerts, mission scripts).</summary>
        public void Possess()
        {
            if (Possessed) return;
            Possessed = true;
            _nav.isStopped = true;
            SetEyes(true);
            if (_anim) _anim.SetTrigger("Possessed");
            _attackAt = Time.time + stareTime;
        }

        void BecomeEnemy()
        {
            _attackAt = -1f;
            _nav.isStopped = false;
            var ai = gameObject.AddComponent<AgentAI>();
            ai.ApplyRank(possessedRank);
            ai.target = _player;
            enabled = false;
        }

        void SetEyes(bool on)
        {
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
