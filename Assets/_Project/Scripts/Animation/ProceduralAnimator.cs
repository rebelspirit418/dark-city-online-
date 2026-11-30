using UnityEngine;

namespace DarkCity.Animation
{
    /// <summary>
    /// Procedural animation for ProceduralHumanoid: idle breathing, walk/run cycle from actual movement speed,
    /// airborne tuck, and timed action poses (punch left/right, kick, grab, finisher spin, dodge crouch, fire,
    /// hit flinch, block, knock-out). Listens to AnimEvents and to Health.
    /// </summary>
    [RequireComponent(typeof(ProceduralHumanoid))]
    public class ProceduralAnimator : MonoBehaviour
    {
        public float runSpeedReference = 6.5f;
        public float strideFrequency = 1.6f;

        ProceduralHumanoid _h;
        Combat.Health _health;
        Combat.MartialCombat _martial;
        Player.OperativeController _op;
        Vector3 _lastPos;
        float _phase, _speed, _actionT, _actionDur, _flinchT;
        string _action;
        bool _grounded = true, _dead;

        void Start()
        {
            _h = GetComponent<ProceduralHumanoid>();
            _h.Build();
            _lastPos = transform.position;
            _health = GetComponent<Combat.Health>();
            _martial = GetComponent<Combat.MartialCombat>();
            _op = GetComponent<Player.OperativeController>();
            if (_health)
            {
                _health.Damaged += (_, __) => _flinchT = 0.25f;
                _health.Died += () => _dead = true;
            }
            AnimEvents.Fired += OnAction;
        }

        void OnDestroy() => AnimEvents.Fired -= OnAction;

        void OnAction(GameObject who, string action)
        {
            if (who != gameObject) return;
            _action = action;
            _actionT = 0f;
            _actionDur = action.StartsWith("Heavy") || action == "Kick" ? 0.55f : action == "Finisher" ? 0.9f : action == "Dodge" ? 0.35f : action == "Fire" ? 0.12f : 0.32f;
        }

        void LateUpdate()
        {
            if (_h == null || !_h.Built) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - _lastPos;
            _lastPos = transform.position;
            float vy = delta.y / dt;
            delta.y = 0f;
            _speed = Mathf.Lerp(_speed, delta.magnitude / dt, 10f * dt);
            _grounded = Mathf.Abs(vy) < 2.5f;

            if (_dead) { Pose(0, 0, 0, 0, 0, 0, 0, 0, 0, -10f); return; }

            float run01 = Mathf.Clamp01(_speed / runSpeedReference);
            _phase += _speed * strideFrequency * dt;
            float sw = Mathf.Sin(_phase * Mathf.PI);
            float legAmp = Mathf.Lerp(0f, 45f, Mathf.Clamp01(_speed / 1.5f)) * (0.6f + 0.6f * run01);
            float hipL = sw * legAmp, hipR = -sw * legAmp;
            float kneeL = Mathf.Max(0f, -sw) * legAmp * 1.4f, kneeR = Mathf.Max(0f, sw) * legAmp * 1.4f;
            float armAmp = legAmp * 0.8f;
            float shL = -sw * armAmp, shR = sw * armAmp;
            float elL = 20f + run01 * 60f, elR = 20f + run01 * 60f;
            float lean = run01 * 12f;
            float bob = Mathf.Abs(sw) * 0.04f * run01 + Mathf.Sin(Time.time * 2f) * 0.006f;

            if (!_grounded) { hipL = -50f; hipR = -20f; kneeL = 80f; kneeR = 40f; shL = -40f; shR = -60f; }

            if (_action != null)
            {
                _actionT += dt;
                float k = Mathf.Sin(Mathf.Clamp01(_actionT / _actionDur) * Mathf.PI);
                switch (_action)
                {
                    case "Light1": case "Light3": shR = Mathf.Lerp(shR, -95f, k); elR = Mathf.Lerp(elR, 5f, k); lean += 10f * k; break;
                    case "Light2": shL = Mathf.Lerp(shL, -95f, k); elL = Mathf.Lerp(elL, 5f, k); lean += 10f * k; break;
                    case "Heavy1": case "Kick": hipR = Mathf.Lerp(hipR, -95f, k); kneeR = Mathf.Lerp(kneeR, 5f, k); lean -= 15f * k; break;
                    case "Heavy2": case "Counter": shR = Mathf.Lerp(shR, -160f, k); elR = Mathf.Lerp(elR, 30f, k); hipL = Mathf.Lerp(hipL, -30f, k); break;
                    case "Grab": case "Throw": shL = shR = Mathf.Lerp(shR, -80f, k); elL = elR = Mathf.Lerp(elR, 40f, k); break;
                    case "Finisher": shR = Mathf.Lerp(shR, -170f, k); hipR = Mathf.Lerp(hipR, -110f, k); break;
                    case "Dodge": kneeL = kneeR = Mathf.Lerp(kneeL, 70f, k); hipL = hipR = Mathf.Lerp(hipL, -50f, k); lean += 25f * k; break;
                    case "Fire": case "Attack": shR = -90f; elR = 0f; break;
                }
                if (_actionT >= _actionDur) _action = null;
            }

            if (_martial && _martial.Blocking) { shL = shR = -120f; elL = elR = 110f; }
            if (_op && _op.IsWallRunning) { lean += 20f; shL = -30f; shR = -70f; }
            if (_flinchT > 0f) { _flinchT -= dt; lean -= 18f; }
            Pose(hipL, hipR, kneeL, kneeR, shL, shR, elL, elR, bob, lean);
        }

        void Pose(float hipL, float hipR, float kneeL, float kneeR, float shL, float shR, float elL, float elR, float bob, float lean)
        {
            _h.HipL.localRotation = Quaternion.Euler(hipL, 0f, 0f);
            _h.HipR.localRotation = Quaternion.Euler(hipR, 0f, 0f);
            _h.KneeL.localRotation = Quaternion.Euler(kneeL, 0f, 0f);
            _h.KneeR.localRotation = Quaternion.Euler(kneeR, 0f, 0f);
            _h.ShoulderL.localRotation = Quaternion.Euler(shL, 0f, 6f);
            _h.ShoulderR.localRotation = Quaternion.Euler(shR, 0f, -6f);
            _h.ElbowL.localRotation = Quaternion.Euler(-elL, 0f, 0f);
            _h.ElbowR.localRotation = Quaternion.Euler(-elR, 0f, 0f);
            _h.Torso.localRotation = Quaternion.Euler(lean, 0f, 0f);
            _h.Pelvis.localPosition = new Vector3(0f, 0.95f * _h.scale + bob, 0f);
        }
    }
}
