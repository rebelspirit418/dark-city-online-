using System.Collections;
using DarkCity.Combat;
using DarkCity.Core;
using DarkCity.Player;
using UnityEngine;

namespace DarkCity.Abilities
{
    /// <summary>Four ability slots (keys 1-4). Slots can only be changed at a hardline.</summary>
    public class AbilityLoadout : MonoBehaviour
    {
        public AbilityDefinition[] slots = new AbilityDefinition[4];
        public int loadoutCapacity = 6;
        public LayerMask enemyMask = ~0;

        public bool AtHardline { get; set; }
        float[] _readyAt = new float[4];

        OperativeController _move;
        Health _hp;
        Renderer[] _renderers;

        void Awake()
        {
            _move = GetComponent<OperativeController>();
            _hp = GetComponent<Health>();
            _renderers = GetComponentsInChildren<Renderer>();
        }

        public float Cooldown01(int i) => slots[i] ? Mathf.Clamp01((_readyAt[i] - Time.time) / slots[i].cooldown) : 0f;

        public int UsedCapacity()
        {
            int c = 0;
            foreach (var s in slots) if (s) c += s.loadoutCost;
            return c;
        }

        public bool TryEquip(int slot, AbilityDefinition a, int playerLevel)
        {
            if (!AtHardline || slot < 0 || slot >= slots.Length) return false;
            if (a && a.levelRequired > playerLevel) return false;
            var old = slots[slot];
            slots[slot] = a;
            if (UsedCapacity() > loadoutCapacity) { slots[slot] = old; return false; }
            return true;
        }

        void Update()
        {
            var gun = GetComponent<Gunplay>();
            if (gun && gun.Drawn) return; // number keys switch guns while armed
            int i = InputReader.AbilityPressed;
            if (i < 0 || !slots[i] || Time.time < _readyAt[i]) return;
            _readyAt[i] = Time.time + slots[i].cooldown;
            StartCoroutine(Execute(slots[i]));
        }

        IEnumerator Execute(AbilityDefinition a)
        {
            if (a.vfx) Destroy(Instantiate(a.vfx, transform.position, transform.rotation), a.duration + 2f);
            switch (a.effect)
            {
                case AbilityEffect.Dash:
                    var cc = GetComponent<CharacterController>();
                    float t = 0f;
                    while (t < 0.2f) { cc.Move(transform.forward * a.power * Time.deltaTime / 0.2f); t += Time.deltaTime; yield return null; }
                    break;

                case AbilityEffect.Shockwave:
                    foreach (var c in Physics.OverlapSphere(transform.position, a.radius, enemyMask))
                    {
                        var hp = c.GetComponentInParent<Health>();
                        if (!hp || hp == _hp) continue;
                        hp.TakeDamage(a.power, gameObject, 1f);
                        var ai = hp.GetComponent<AgentAI>();
                        if (ai) ai.Knockback((hp.transform.position - transform.position).normalized * 8f);
                    }
                    break;

                case AbilityEffect.Heal:
                    float healed = 0f;
                    while (healed < a.power) { float s = a.power / a.duration * Time.deltaTime; _hp.Heal(s); healed += s; yield return null; }
                    break;

                case AbilityEffect.Cloak:
                    foreach (var r in _renderers) r.enabled = false;
                    gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                    yield return new WaitForSeconds(a.duration);
                    foreach (var r in _renderers) r.enabled = true;
                    gameObject.layer = LayerMask.NameToLayer("Default");
                    break;

                case AbilityEffect.Overclock:
                    float baseRun = _move.runSpeed, baseSprint = _move.sprintSpeed;
                    _move.runSpeed *= 1f + a.power / 20f; _move.sprintSpeed *= 1f + a.power / 20f;
                    yield return new WaitForSeconds(a.duration);
                    _move.runSpeed = baseRun; _move.sprintSpeed = baseSprint;
                    break;

                case AbilityEffect.SuperJump:
                    float baseJump = _move.jumpHeight;
                    _move.jumpHeight *= 1f + a.power / 5f;
                    yield return new WaitForSeconds(a.duration);
                    _move.jumpHeight = baseJump;
                    break;

                case AbilityEffect.Disrupt:
                    foreach (var c in Physics.OverlapSphere(transform.position, a.radius, enemyMask))
                    {
                        var hp = c.GetComponentInParent<Health>();
                        if (hp && hp != _hp) hp.TakeDamage(0f, gameObject, a.duration);
                    }
                    break;
            }
        }
    }
}
