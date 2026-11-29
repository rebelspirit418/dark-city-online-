using DarkCity.Core;
using UnityEngine;

namespace DarkCity.Player
{
    /// <summary>Third-person orbit camera with collision and optional lock-on target.</summary>
    public class OrbitCamera : MonoBehaviour
    {
        public Transform target;
        public Transform lockOnTarget;
        public Vector3 pivotOffset = new Vector3(0f, 1.6f, 0f);
        public float distance = 4.5f;
        public float minPitch = -30f, maxPitch = 70f;
        public float sensitivity = 1.5f;
        public float collisionRadius = 0.25f;
        public LayerMask collisionMask = ~0;

        float _yaw, _pitch = 15f;

        void LateUpdate()
        {
            if (!target) return;
            Vector2 look = InputReader.Look * sensitivity;
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);

            if (lockOnTarget)
            {
                Vector3 to = lockOnTarget.position - target.position;
                _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 8f * Time.deltaTime);
            }

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            Vector3 desired = pivot - rot * Vector3.forward * distance;

            float d = distance;
            if (Physics.SphereCast(pivot, collisionRadius, (desired - pivot).normalized, out var hit, distance, collisionMask, QueryTriggerInteraction.Ignore)
                && hit.transform.root != target.root)
                d = hit.distance;

            transform.SetPositionAndRotation(pivot - rot * Vector3.forward * d, rot);
        }
    }
}
