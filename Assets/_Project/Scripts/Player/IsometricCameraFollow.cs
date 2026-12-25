using UnityEngine;

namespace EMeiJinDing.Player
{
    /// <summary>
    /// Smoothly follows a target Transform with a configurable offset.
    /// Does not inherit the target's rotation - keeps a fixed isometric view.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("The Transform to follow. If null, will use the camera's own position for offset calculations.")]
        public Transform target;

        [Header("Offset")]
        [Tooltip("Offset from the target position in world space. This is the camera's position relative to the target.")]
        public Vector3 offset = new Vector3(0f, 10f, -10f);

        [Header("Follow Settings")]
        [Tooltip("Smoothly interpolate towards the target position at this speed (in units per second).")]
        public float followSpeed = 5f;

        [Tooltip("The camera will maintain this distance from the target, even if the offset changes.")]
        public float fixedDistance = 14.142f; // sqrt(10^2 + 10^2) for default offset

        [Header("Rotation")]
        [Tooltip("Whether to rotate the camera to look at the target (maintaining isometric view).")]
        public bool lookAtTarget = true;

        [Tooltip("The angle in degrees to rotate the camera around the target. Controls the isometric view.")]
        public float rotationAngle = 45f;

        private Camera _camera;
        private Vector3 _targetPosition;
        private Quaternion _targetRotation;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
            {
                Debug.LogError("IsometricCameraFollow requires a Camera component.", this);
                enabled = false;
                return;
            }

            // Calculate the target position based on the offset
            _targetPosition = transform.position - offset;
            _targetRotation = transform.rotation;

            // Set fixed distance if not already set
            if (fixedDistance <= 0f)
            {
                fixedDistance = offset.magnitude;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            // Calculate the desired position with offset
            Vector3 targetPosition = target.position + offset;

            // Apply the fixed distance constraint
            Vector3 directionToTarget = targetPosition - transform.position;
            if (directionToTarget.magnitude > 0f)
            {
                targetPosition = target.position + (directionToTarget.normalized * fixedDistance);
            }

            // Smoothly move towards the target position
            transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);

            // Keep the camera rotation fixed for isometric view
            if (lookAtTarget)
            {
                // Calculate rotation to look at the target from the current position
                Vector3 lookDirection = target.position - transform.position;
                if (lookDirection.magnitude > 0f)
                {
                    _targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                    transform.rotation = Quaternion.Lerp(transform.rotation, _targetRotation, followSpeed * Time.deltaTime);
                }
            }
        }

        private void OnValidate()
        {
            // Ensure we maintain a valid fixed distance
            if (fixedDistance <= 0f)
            {
                fixedDistance = offset.magnitude;
            }
        }

        /// <summary>
        /// Updates the camera's position to immediately snap to the target with the current offset.
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            Vector3 targetPosition = target.position + offset;
            
            // Apply fixed distance constraint
            Vector3 directionToTarget = targetPosition - transform.position;
            if (directionToTarget.magnitude > 0f)
            {
                targetPosition = target.position + (directionToTarget.normalized * fixedDistance);
            }
            
            transform.position = targetPosition;
            
            if (lookAtTarget)
            {
                Vector3 lookDirection = target.position - transform.position;
                if (lookDirection.magnitude > 0f)
                {
                    transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                }
            }
        }

        /// <summary>
        /// Sets a new offset from the target and snaps the camera to that position.
        /// </summary>
        public void SetOffset(Vector3 newOffset)
        {
            offset = newOffset;
            SnapToTarget();
        }
    }
}