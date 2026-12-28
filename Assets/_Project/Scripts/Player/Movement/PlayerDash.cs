using UnityEngine;
using UnityEngine.InputSystem;

namespace EMeiJinDing.Player
{
    /// <summary>
    /// Handles directional dash functionality for the player character.
    /// </summary>
    public class PlayerDash : MonoBehaviour
    {
        [Header("Dash Settings")]
        [Tooltip("Distance the player will move during the dash")]
        [SerializeField] private float dashDistance = 5f;
        
        [Tooltip("Duration of the dash in seconds")]
        [SerializeField] private float dashDuration = 0.2f;
        
        [Tooltip("Cooldown time between dashes in seconds")]
        [SerializeField] private float dashCooldown = 1f;

        // Event that gets triggered when a dash starts
        public System.Action OnDashStarted;

        // Dash state tracking
        private bool isDashing = false;
        private bool canDash = true;
        private float dashStartTime;
        private Vector3 dashDirection;
        private float inputBufferTimer = 0f;
        
        // Invulnerability flag
        public bool IsInvulnerable { get; private set; }
        
        // Reference to the player's Rigidbody (if needed)
        private Rigidbody playerRigidbody;

        private void Awake()
        {
            playerRigidbody = GetComponent<Rigidbody>();
            
            // If we don't have a rigidbody, we can still use this script but won't be able to apply physics
            if (playerRigidbody == null)
            {
                Debug.LogWarning("PlayerDash: No Rigidbody found on the player. Dash will still work but won't affect physics.");
            }
        }

        private void Update()
        {
            // Handle input buffering
            if (!canDash && inputBufferTimer > 0f)
            {
                inputBufferTimer -= Time.deltaTime;
            }

            // Check for dash input
            if (CheckDashInput() && canDash)
            {
                StartDash();
            }
            
            // Update dash state
            if (isDashing)
            {
                UpdateDash();
            }
        }

        private bool CheckDashInput()
        {
            // Check if dash button is pressed (space key)
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                inputBufferTimer = 0f; // Reset buffer when input is received
                return true;
            }

            // Check for buffered input
            if (inputBufferTimer > 0f)
            {
                inputBufferTimer -= Time.deltaTime;
                return true;
            }

            return false;
        }

        private void StartDash()
        {
            // Set dash direction based on current movement or forward direction
            Vector3 moveDirection = GetDashDirection();
            
            if (moveDirection == Vector3.zero)
            {
                // If no direction input, dash forward
                moveDirection = transform.forward;
            }
            
            dashDirection = moveDirection.normalized;
            
            // Set dash state
            isDashing = true;
            canDash = false;
            dashStartTime = Time.time;
            
            // Set invulnerability flag
            IsInvulnerable = true;
            
            // Trigger the dash started event for VFX/SFX
            OnDashStarted?.Invoke();
        }

        private Vector3 GetDashDirection()
        {
            Vector3 direction = Vector3.zero;
            
            // Check for movement input to determine dash direction
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) direction += Vector3.forward;
                if (Keyboard.current.sKey.isPressed) direction += Vector3.back;
                if (Keyboard.current.aKey.isPressed) direction += Vector3.left;
                if (Keyboard.current.dKey.isPressed) direction += Vector3.right;
            }
            
            return direction;
        }

        private void UpdateDash()
        {
            float dashProgress = (Time.time - dashStartTime) / dashDuration;
            
            if (dashProgress >= 1f)
            {
                // Dash finished
                FinishDash();
            }
            else
            {
                // Apply dash movement during the dash
                Vector3 dashPosition = transform.position + dashDirection * dashDistance * dashProgress;
                
                // Move the player
                if (playerRigidbody != null)
                {
                    playerRigidbody.MovePosition(dashPosition);
                }
                else
                {
                    transform.position = dashPosition;
                }
            }
        }

        private void FinishDash()
        {
            isDashing = false;
            IsInvulnerable = false;
            
            // Start cooldown timer
            StartCoroutine(StartCooldown());
        }

        private System.Collections.IEnumerator StartCooldown()
        {
            yield return new WaitForSeconds(dashCooldown);
            canDash = true;
        }
    }
}