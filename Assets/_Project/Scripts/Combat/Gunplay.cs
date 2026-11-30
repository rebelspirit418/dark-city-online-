using System.Collections;
using DarkCity.Core;
using DarkCity.Player;
using UnityEngine;

namespace DarkCity.Combat
{
    /// <summary>
    /// D8: firearms. G draw/holster, LMB fire, RMB aim, Q while aiming = slow-motion side dive,
    /// shooting during wall runs. Melee is disabled while a gun is drawn. Ammo limited.
    /// </summary>
    [RequireComponent(typeof(OperativeController))]
    public class Gunplay : MonoBehaviour
    {
        [System.Serializable]
        public class Gun
        {
            public string id = "pistol";
            public float damage = 18f;
            public float fireRate = 5f;
            public int magazine = 15;
            public int reserve = 60;
            public int pellets = 1;
            public float spread = 1.5f;
            public float range = 70f;
            public float reloadTime = 1.2f;
        }

        public Gun[] guns =
        {
            new Gun { id = "pistol" },
            new Gun { id = "smg", damage = 10f, fireRate = 12f, magazine = 30, reserve = 120, spread = 3.5f, reloadTime = 1.6f },
            new Gun { id = "shotgun", damage = 60f, fireRate = 1.2f, magazine = 6, reserve = 24, pellets = 8, spread = 7f, range = 25f, reloadTime = 2.2f },
        };
        public int current;
        public MartialCombat melee;
        public FocusMeter focus;
        public Animator animator;
        public LayerMask hitMask = ~0;
        public float diveDistance = 5f;
        public float diveDuration = 0.6f;

        public bool Drawn { get; private set; }
        public int Ammo { get; private set; }
        public bool Diving { get; private set; }

        OperativeController _move;
        float _next;
        bool _reloading;

        void Awake()
        {
            _move = GetComponent<OperativeController>();
            if (!melee) melee = GetComponent<MartialCombat>();
            if (!focus) focus = GetComponent<FocusMeter>();
            Ammo = guns[current].magazine;
        }

        void Update()
        {
            if (InputReader.DrawWeaponPressed) { Drawn = !Drawn; if (melee) melee.enabled = !Drawn; if (animator) animator.SetBool("Armed", Drawn); }
            if (!Drawn || _reloading) return;

            int sel = InputReader.AbilityPressed; // keys 1-3 swap guns while armed
            if (sel >= 0 && sel < guns.Length && sel != current) { current = sel; Ammo = Mathf.Min(guns[current].magazine, guns[current].reserve); }

            if (InputReader.AimHeld && InputReader.DodgePressed && !Diving) StartCoroutine(Dive());
            if (InputReader.ReloadPressed) StartCoroutine(Reload());
            if (InputReader.FireHeld && Time.time >= _next)
            {
                if (Ammo <= 0) StartCoroutine(Reload());
                else Fire();
            }
        }

        void Fire()
        {
            var g = guns[current];
            _next = Time.time + 1f / g.fireRate;
            Ammo--;
            var cam = Camera.main;
            Vector3 origin = cam ? cam.transform.position : transform.position + Vector3.up * 1.6f;
            Vector3 fwd = cam ? cam.transform.forward : transform.forward;
            float spread = g.spread * (InputReader.AimHeld ? 0.4f : 1f) * (Diving ? 0.5f : 1f);
            if (!_move.IsWallRunning)
            {
                Vector3 flat = Vector3.ProjectOnPlane(fwd, Vector3.up);
                if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            }
            for (int i = 0; i < g.pellets; i++)
            {
                Vector3 dir = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0) * fwd;
                if (!Physics.Raycast(origin, dir, out var hit, g.range, hitMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.transform.root == transform.root) continue;
                var hp = hit.collider.GetComponentInParent<Health>();
                if (hp) hp.TakeDamage(g.damage / g.pellets * (focus ? focus.DamageMultiplier : 1f), gameObject);
            }
            if (animator) animator.SetTrigger("Fire");
            Animation.AnimEvents.Fire(gameObject, "Fire");
            var life = GetComponent<Progression.OperativeLife>();
            if (life) life.OnShotFired();
        }

        IEnumerator Reload()
        {
            var g = guns[current];
            if (_reloading || Ammo >= g.magazine || g.reserve <= 0) yield break;
            _reloading = true;
            if (animator) animator.SetTrigger("Reload");
            yield return new WaitForSeconds(g.reloadTime);
            int need = g.magazine - Ammo;
            int take = Mathf.Min(need, g.reserve);
            g.reserve -= take; Ammo += take;
            _reloading = false;
        }

        IEnumerator Dive()
        {
            Diving = true;
            float prev = Time.timeScale;
            Time.timeScale = WorldRules.DiveTimeScale;
            Vector3 dir = InputReader.Move.x >= 0 ? transform.right : -transform.right;
            if (animator) animator.SetTrigger("Dive");
            Animation.AnimEvents.Fire(gameObject, "Dodge");
            var cc = GetComponent<CharacterController>();
            for (float t = 0; t < diveDuration; t += Time.unscaledDeltaTime)
            {
                cc.Move(dir * (diveDistance / diveDuration) * Time.unscaledDeltaTime);
                yield return null;
            }
            Time.timeScale = prev < 1f ? prev : 1f;
            Diving = false;
        }

        public void AddAmmo(int amount) => guns[current].reserve += amount;
    }
}
