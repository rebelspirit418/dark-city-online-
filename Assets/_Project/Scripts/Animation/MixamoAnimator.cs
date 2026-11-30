using UnityEngine;

namespace DarkCity.Animation
{
    /// <summary>
    /// Drives the skinned human's Animator from gameplay: movement speed, attack/kick/dodge actions from
    /// AnimEvents, hit reactions and death from Health. Parameter names match the generated controller.
    /// </summary>
    public class MixamoAnimator : MonoBehaviour
    {
        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int DeadId = Animator.StringToHash("Dead");

        static readonly string[] KickActions = { "Heavy1", "Heavy2", "Kick" };

        Animator _anim;
        Combat.Health _health;
        Vector3 _lastPos;
        float _speed;
        int _punch;

        void Start()
        {
            _anim = GetComponentInChildren<Animator>();
            _health = GetComponent<Combat.Health>();
            _lastPos = transform.position;
            if (_health) _health.Damaged += OnDamaged;
            AnimEvents.Fired += OnAction;
            // Small offset so crowds do not breathe in sync.
            if (_anim) _anim.Update(Random.value * 2f);
        }

        void OnDestroy()
        {
            AnimEvents.Fired -= OnAction;
            if (_health) _health.Damaged -= OnDamaged;
        }

        void OnDamaged(float amount, GameObject source)
        {
            if (_anim && _health && !_health.IsDead) _anim.SetTrigger("Hit");
        }

        void OnAction(GameObject who, string action)
        {
            if (who != gameObject || !_anim) return;
            if (System.Array.IndexOf(KickActions, action) >= 0) _anim.SetTrigger("Kick");
            else if (action == "Dodge") _anim.SetTrigger("Dodge");
            else if (action == "Fire") _anim.SetTrigger("Shoot");
            else _anim.SetTrigger((_punch++ & 1) == 0 ? "Punch" : "Punch2");   // alternate hands for combos
        }

        void Update()
        {
            if (!_anim) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 d = transform.position - _lastPos; d.y = 0f;
            _lastPos = transform.position;
            _speed = Mathf.Lerp(_speed, d.magnitude / dt, 8f * dt);
            _anim.SetFloat(SpeedId, _speed);
            if (_health) _anim.SetBool(DeadId, _health.IsDead);
        }
    }
}
