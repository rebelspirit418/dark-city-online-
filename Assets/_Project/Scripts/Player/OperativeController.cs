using DarkCity.Core;
using UnityEngine;

namespace DarkCity.Player
{
    /// <summary>
    /// Third-person movement for an operative inside the simulation: run, sprint, jump, double jump,
    /// wall run, wall jump, dodge. "Rule bending" stats grow with level/abilities.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class OperativeController : MonoBehaviour
    {
        public Transform cameraTransform;
        public Animator animator;

        [Header("Ground")]
        public float runSpeed = 5.5f;
        public float sprintSpeed = 9f;
        public float rotationSharpness = 14f;

        [Header("Air")]
        public float gravity = -22f;
        public float jumpHeight = 1.6f;
        public int extraJumps = 1;
        public float airControl = 0.6f;

        [Header("Wall run")]
        public LayerMask wallMask = ~0;
        public float wallCheckDistance = 0.9f;
        public float wallRunSpeed = 10f;
        public float wallRunMaxTime = 1.6f;
        public float wallRunGravity = -3f;
        public float wallJumpForce = 8f;

        [Header("Dodge")]
        public float dodgeDistance = 5f;
        public float dodgeDuration = 0.3f;

        public bool MovementLocked { get; set; }
        public bool IsWallRunning { get; private set; }
        public bool IsDodging => _dodgeTimer > 0f;
        public bool Grounded => _cc.isGrounded;
        public float CurrentSpeed { get; private set; }
        public string AnimState { get; private set; } = "idle";

        CharacterController _cc;
        Vector3 _vel;
        int _jumpsLeft;
        float _wallTime;
        Vector3 _wallNormal;
        float _dodgeTimer;
        Vector3 _dodgeDir;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
        }

        void Update()
        {
            Vector2 input = MovementLocked ? Vector2.zero : InputReader.Move;
            Vector3 fwd = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 wish = Vector3.ClampMagnitude(fwd * input.y + right * input.x, 1f);
            float speed = InputReader.Sprint ? sprintSpeed : runSpeed;

            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= Time.deltaTime;
                _cc.Move(_dodgeDir * (dodgeDistance / dodgeDuration) * Time.deltaTime);
                AnimState = "dodge";
                return;
            }

            if (_cc.isGrounded)
            {
                _jumpsLeft = extraJumps;
                _wallTime = 0f;
                IsWallRunning = false;
                if (_vel.y < 0f) _vel.y = -2f;
                Vector3 h = wish * speed;
                _vel.x = h.x; _vel.z = h.z;
            }
            else
            {
                Vector3 h = new Vector3(_vel.x, 0f, _vel.z);
                h = Vector3.Lerp(h, wish * speed, airControl * Time.deltaTime * 4f);
                _vel.x = h.x; _vel.z = h.z;
                UpdateWallRun(wish);
            }

            if (!MovementLocked && InputReader.JumpPressed) Jump();
            if (!MovementLocked && InputReader.DodgePressed)
            {
                _dodgeDir = wish.sqrMagnitude > 0.01f ? wish.normalized : -transform.forward;
                _dodgeTimer = dodgeDuration;
                Animation.AnimEvents.Fire(gameObject, "Dodge");
            }

            _vel.y += (IsWallRunning ? wallRunGravity : gravity) * Time.deltaTime;
            if (IsWallRunning && _vel.y < -2f) _vel.y = -2f;
            _cc.Move(_vel * Time.deltaTime);

            Vector3 flat = new Vector3(_vel.x, 0f, _vel.z);
            CurrentSpeed = flat.magnitude;
            Vector3 face = IsWallRunning ? Vector3.ProjectOnPlane(flat, _wallNormal) : flat;
            if (face.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face),
                    1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));

            AnimState = IsWallRunning ? "wallrun" : !_cc.isGrounded ? "air" : CurrentSpeed > runSpeed + 0.5f ? "sprint" : CurrentSpeed > 0.2f ? "run" : "idle";
            if (animator)
            {
                animator.SetFloat("Speed", CurrentSpeed / sprintSpeed);
                animator.SetBool("Grounded", _cc.isGrounded);
                animator.SetBool("WallRun", IsWallRunning);
            }
        }

        void UpdateWallRun(Vector3 wish)
        {
            if (_wallTime >= wallRunMaxTime || wish.sqrMagnitude < 0.1f || !InputReader.Sprint) { IsWallRunning = false; return; }
            Vector3 origin = transform.position + Vector3.up;
            bool hitR = Physics.Raycast(origin, transform.right, out var r, wallCheckDistance, wallMask, QueryTriggerInteraction.Ignore);
            bool hitL = !hitR && Physics.Raycast(origin, -transform.right, out r, wallCheckDistance, wallMask, QueryTriggerInteraction.Ignore);
            if (!(hitR || hitL) || Mathf.Abs(r.normal.y) > 0.3f) { IsWallRunning = false; return; }

            if (!IsWallRunning && _vel.y < 0f) _vel.y = 0f;
            IsWallRunning = true;
            _wallNormal = r.normal;
            _wallTime += Time.deltaTime;
            Vector3 along = Vector3.ProjectOnPlane(wish, _wallNormal).normalized * wallRunSpeed;
            _vel.x = along.x; _vel.z = along.z;
            _vel += -_wallNormal * 2f * Time.deltaTime; // stick to the wall
        }

        void Jump()
        {
            float v = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (IsWallRunning)
            {
                _vel = _wallNormal * wallJumpForce + Vector3.up * v + transform.forward * 3f;
                IsWallRunning = false;
                _wallTime = wallRunMaxTime * 0.5f;
            }
            else if (_cc.isGrounded) _vel.y = v;
            else if (_jumpsLeft > 0) { _jumpsLeft--; _vel.y = v * 0.9f; }
            if (animator) animator.SetTrigger("Jump");
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            _cc.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            _vel = Vector3.zero;
            _cc.enabled = true;
        }
    }
}
