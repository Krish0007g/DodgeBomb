using System.Collections;
using UnityEngine;
using Prototype.Managers;

namespace Prototype.Player
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Character Stats")]
        [SerializeField] private CharacterProfile defaultProfile;
        private CharacterProfile activeProfile;

        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private float groundCheckDistance = 1.5f;

        // State variables
        private Rigidbody rb;
        private Vector3 moveInput;
        private bool isGrounded;
        private bool isDashing;
        private bool isDashCooldown;
        private float currentHealth;
        private bool isDead;

        // Getters
        public bool IsGrounded => isGrounded;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => activeProfile ? activeProfile.maxHealth : 100f;
        public CharacterProfile ActiveProfile => activeProfile;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            // Freeze rotations so physics doesn't tilt the player
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;
            rb.useGravity = false; // We use custom gravity for tighter control
        }

        private void Start()
        {
            if (activeProfile == null)
            {
                InitializeProfile(defaultProfile);
            }
        }

        public void InitializeProfile(CharacterProfile profile)
        {
            activeProfile = profile;
            if (activeProfile != null)
            {
                currentHealth = activeProfile.maxHealth;
            }
            else
            {
                currentHealth = 100f;
            }
            isDead = false;
        }

        private void Update()
        {
            if (isDead || GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                moveInput = Vector3.zero;
                return;
            }

            // WASD Movement
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            moveInput = new Vector3(horizontal, 0f, vertical).normalized;

            // K to Jump
            if (Input.GetKeyDown(KeyCode.K) && isGrounded && !isDashing)
            {
                Jump();
            }

            // L to Dash
            if (Input.GetKeyDown(KeyCode.L) && !isDashing && !isDashCooldown && moveInput.sqrMagnitude > 0.001f)
            {
                StartCoroutine(PerformDash(moveInput));
            }

            // Check if player fell off the platform
            if (transform.position.y < -10f)
            {
                Die(true); // Immediate Game Over by falling
            }
        }

        private void FixedUpdate()
        {
            // Update ground state
            CheckGrounded();

            if (isDead || GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (isDashing)
            {
                // During dash, we rely entirely on the dash velocity assigned in the Coroutine
                return;
            }

            // Apply movement forces
            if (moveInput.sqrMagnitude > 0.001f)
            {
                // Accelerate player in movement direction
                Vector3 targetVelocity = moveInput * activeProfile.movementSpeed;
                Vector3 velocityChange = targetVelocity - new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                
                // Limit the acceleration rate
                velocityChange = Vector3.ClampMagnitude(velocityChange, activeProfile.acceleration * Time.fixedDeltaTime);
                rb.AddForce(velocityChange, ForceMode.VelocityChange);
            }
            else if (isGrounded)
            {
                // Slippery friction decay: slow down slowly when input is stopped
                Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                horizontalVel *= activeProfile.frictionDecay;
                
                rb.linearVelocity = new Vector3(horizontalVel.x, rb.linearVelocity.y, horizontalVel.z);
            }

            // Apply custom gravity force
            if (!isGrounded)
            {
                rb.AddForce(Physics.gravity * activeProfile.gravityScale, ForceMode.Acceleration);
            }
        }

        private void CheckGrounded()
        {
            // Cast a small ray downwards to detect the platform floor
            isGrounded = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance, groundLayer);
        }

        private void Jump()
        {
            // Apply upward impulse
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z); // Clear vertical velocity first
            rb.AddForce(Vector3.up * activeProfile.jumpForce, ForceMode.VelocityChange);
        }

        private IEnumerator PerformDash(Vector3 dashDir)
        {
            isDashing = true;
            isDashCooldown = true;

            // Dash actively overrides sliding vector: cancel existing momentum
            rb.linearVelocity = Vector3.zero;

            // Propel player in input direction
            Vector3 dashForceVec = dashDir * activeProfile.dashForce;
            rb.linearVelocity = dashForceVec;

            // Wait for dash duration
            yield return new WaitForSeconds(activeProfile.dashDuration);

            // Re-apply dampening to end dash smoothly
            rb.linearVelocity = rb.linearVelocity * 0.3f;
            isDashing = false;

            // Cooldown period
            yield return new WaitForSeconds(activeProfile.dashCooldown);
            isDashCooldown = false;
        }

        public void ApplyKnockback(Vector3 force)
        {
            if (isDead || isDashing) return;
            
            // Apply knockback as velocity change
            rb.AddForce(force, ForceMode.VelocityChange);
        }

        public void TakeDamage(float amount)
        {
            if (isDead || GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;

            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                Die(false); // Die from damage
            }
        }

        private void Die(bool fellOff)
        {
            if (isDead) return;
            isDead = true;
            rb.linearVelocity = Vector3.zero;
            
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GameOver(fellOff);
            }
        }
    }
}
