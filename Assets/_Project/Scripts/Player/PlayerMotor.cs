using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace EMeiJinDing.Player
{
    /// <summary>
    /// Click-to-move movement for the player character: a left click on the Ground layer
    /// validates the clicked point against the NavMesh and drives the attached
    /// <see cref="NavMeshAgent"/> there.
    /// Input is polled straight from the Input System (<see cref="Mouse.current"/>),
    /// so no generated PlayerInput class or input action asset is required.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Header("Click Raycast")]
        [Tooltip("Layers that can be clicked to issue a move order. Defaults to the Ground layer.")]
        [SerializeField] private LayerMask groundMask;

        [Tooltip("Camera used to project the pointer into the world. Falls back to Camera.main.")]
        [SerializeField] private Camera worldCamera;

        [Tooltip("Maximum distance of the pointer raycast.")]
        [Min(0f)]
        [SerializeField] private float maxRayDistance = 200f;

        [Header("Navigation")]
        [Tooltip("Radius used to snap a clicked point onto the closest walkable NavMesh position.")]
        [Min(0f)]
        [SerializeField] private float navMeshSampleRadius = 1f;

        private NavMeshAgent _agent;
        private bool _hasDestination;

        /// <summary>True while the agent is working toward a destination set by clicking.</summary>
        public bool HasDestination => _hasDestination;

        private void Reset()
        {
            groundMask = LayerMask.GetMask("Ground");
            worldCamera = Camera.main;
        }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();

            if (groundMask.value == 0)
            {
                groundMask = LayerMask.GetMask("Ground");
            }

            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || worldCamera == null)
            {
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            // Do not order the player around when the click is consumed by UI.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (TryGetGroundPoint(mouse.position.ReadValue(), out Vector3 target))
            {
                MoveTo(target);
            }
        }

        /// <summary>
        /// Sends the agent toward <paramref name="worldPoint"/>. The point is snapped onto the
        /// closest walkable NavMesh position first. Returns false when no destination could be set.
        /// </summary>
        public bool MoveTo(Vector3 worldPoint)
        {
            if (!_agent.isOnNavMesh)
            {
                return false;
            }

            if (!TryGetNavMeshPoint(worldPoint, out Vector3 point))
            {
                return false;
            }

            if (!_agent.SetDestination(point))
            {
                return false;
            }

            _hasDestination = true;
            return true;
        }

        /// <summary>Stops the agent and clears the current path.</summary>
        public void Stop()
        {
            if (_agent.isOnNavMesh)
            {
                _agent.ResetPath();
            }

            _hasDestination = false;
        }

        private bool TryGetGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            point = default;

            Ray ray = worldCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (!TryGetNavMeshPoint(hit.point, out point))
            {
                return false;
            }

            return true;
        }

        private bool TryGetNavMeshPoint(Vector3 worldPoint, out Vector3 point)
        {
            point = default;

            // Only accept positions the agent itself can walk on.
            int areaMask = _agent.areaMask != 0 ? _agent.areaMask : NavMesh.AllAreas;

            // Clicks near the edges of the ground can land slightly outside the baked NavMesh,
            // so snap them to the closest walkable position instead of rejecting them.
            if (!NavMesh.SamplePosition(worldPoint, out NavMeshHit navHit, navMeshSampleRadius, areaMask))
            {
                return false;
            }

            point = navHit.position;
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !_hasDestination || _agent == null || !_agent.hasPath)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_agent.destination, 0.25f);
        }
    }
}
