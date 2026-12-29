using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace EMeiJinDing.Player
{
    /// <summary>
    /// Handles player dash mechanics: Space triggers a burst of movement in the WASD direction,
    /// interpreted relative to the camera view so "up" on screen is "up" for the player.
    /// The dash temporarily takes the Transform away from the <see cref="NavMeshAgent"/> and
    /// warps the agent back onto the NavMesh when it finishes, so it works alongside
    /// click-to-move (<see cref="PlayerMotor"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDash : MonoBehaviour
    {
        [Header("Dash Settings")]
        [SerializeField]
        [Tooltip("The distance the player will move during a dash.")]
        [Min(0f)]
        private float dashDistance = 5f;

        [SerializeField]
        [Tooltip("The duration of the dash in seconds.")]
        [Min(0f)]
        private float dashDuration = 0.2f;

        [SerializeField]
        [Tooltip("The cooldown period after a dash finishes, in seconds.")]
        [Min(0f)]
        private float dashCooldown = 1f;

        [Header("References")]
        [Tooltip("Camera used to make WASD input relative to the view. Falls back to Camera.main.")]
        [SerializeField] private Camera worldCamera;

        [Header("Navigation")]
        [Tooltip("Radius used to snap the player back onto the NavMesh after a dash.")]
        [Min(0f)]
        [SerializeField] private float navMeshSampleRadius = 2f;

        private NavMeshAgent _agent;
        private PlayerMotor _motor;
        private bool _isDashing;
        private float _dashStartTime;
        private Vector3 _dashStartPosition;
        private Vector3 _dashDirection;
        private bool _isInvulnerable;
        private float _nextDashTime;

        /// <summary>True while a dash is in progress.</summary>
        public bool IsDashing => _isDashing;

        /// <summary>True while the player is immune to damage because of a dash.</summary>
        public bool IsInvulnerable => _isInvulnerable;

        /// <summary>True when a new dash may be started (not dashing and the cooldown has elapsed).</summary>
        public bool CanDash => !_isDashing && Time.time >= _nextDashTime;

        /// <summary>Raised once when a dash starts.</summary>
        public event System.Action OnDashStarted;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _motor = GetComponent<PlayerMotor>();

            if (_agent == null)
            {
                Debug.LogWarning("PlayerDash: No NavMeshAgent found on player object. Dash will move the Transform directly.", this);
            }

            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (_isDashing)
            {
                UpdateDash();
            }
            else
            {
                CheckDashInput();
            }
        }

        private void CheckDashInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.spaceKey.wasPressedThisFrame && CanDash)
            {
                StartDash();
            }
        }

        private Vector3 GetDashDirection()
        {
            // WASD is read relative to the camera view: the camera looks down at an angle for the
            // isometric view, so its forward/right are flattened onto the ground plane.
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;

            if (worldCamera != null)
            {
                forward = Vector3.ProjectOnPlane(worldCamera.transform.forward, Vector3.up);
                right = Vector3.ProjectOnPlane(worldCamera.transform.right, Vector3.up);
            }

            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
            }

            if (right.sqrMagnitude < 0.0001f)
            {
                right = Vector3.right;
            }

            forward.Normalize();
            right.Normalize();

            Vector3 direction = Vector3.zero;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed) direction += forward;
                if (keyboard.sKey.isPressed) direction -= forward;
                if (keyboard.dKey.isPressed) direction += right;
                if (keyboard.aKey.isPressed) direction -= right;
            }

            // No direction held: dash the way the camera faces.
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = forward;
            }

            return direction.normalized;
        }

        private void StartDash()
        {
            _isDashing = true;
            _isInvulnerable = true;
            _dashStartTime = Time.time;
            _dashStartPosition = transform.position;
            _dashDirection = GetDashDirection();

            // Cancel the click-to-move order and take the Transform away from the agent, otherwise
            // the NavMeshAgent would overwrite the dash position every frame.
            if (_motor != null)
            {
                _motor.Stop();
            }

            if (_agent != null)
            {
                if (_agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                }

                _agent.enabled = false;
            }

            OnDashStarted?.Invoke();
        }

        private void UpdateDash()
        {
            float dashProgress = dashDuration > 0f ? (Time.time - _dashStartTime) / dashDuration : 1f;
            dashProgress = Mathf.Clamp01(dashProgress);

            transform.position = _dashStartPosition + _dashDirection * (dashDistance * dashProgress);

            if (dashProgress >= 1f)
            {
                FinishDash();
            }
        }

        private void FinishDash()
        {
            _isDashing = false;
            _isInvulnerable = false;

            if (_agent != null)
            {
                _agent.enabled = true;

                // A dash is not constrained by the NavMesh, so put the agent back on it before
                // handing the Transform over again. Fall back to where the dash started.
                Vector3 landing = transform.position;

                if (NavMesh.SamplePosition(landing, out NavMeshHit landingHit, navMeshSampleRadius, NavMesh.AllAreas))
                {
                    landing = landingHit.position;
                }
                else if (NavMesh.SamplePosition(_dashStartPosition, out NavMeshHit startHit, navMeshSampleRadius, NavMesh.AllAreas))
                {
                    landing = startHit.position;
                }

                _agent.Warp(landing);
            }

            // The cooldown only starts once the dash has finished.
            _nextDashTime = Time.time + dashCooldown;
        }
    }
}