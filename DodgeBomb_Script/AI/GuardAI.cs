using UnityEngine;
using Prototype.Player;
using Prototype.Managers;

namespace Prototype.AI
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class GuardAI : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float chaseSpeed = 5f;
        [SerializeField] private float acceleration = 20f;
        
        [Header("Collision & Knockback Settings")]
        [SerializeField] private float playerContactKnockback = 12f;
        [SerializeField] private float selfContactKnockback = 8f;
        [SerializeField] private float knockbackRecoveryTime = 0.4f;
        
        [Header("Rewards")]
        [SerializeField] private int goldReward = 15;
        [SerializeField] private int scoreReward = 100;

        private Rigidbody rb;
        private Transform playerTransform;
        private float recoveryTimer = 0f;
        private bool isDead = false;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;
        }

        private void Start()
        {
            // Find player in scene
            PlayerController player = FindObjectOfType<PlayerController>();
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        private void Update()
        {
            if (recoveryTimer > 0f)
            {
                recoveryTimer -= Time.deltaTime;
            }
            
            // Fall protection
            if (transform.position.y < -10f && !isDead)
            {
                Destroy(gameObject);
            }
        }

        private void FixedUpdate()
        {
            if (isDead || playerTransform == null || recoveryTimer > 0f)
            {
                return;
            }

            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                return;
            }

            // Move towards player horizontally
            Vector3 targetDir = (playerTransform.position - transform.position);
            targetDir.y = 0f;
            targetDir.Normalize();

            Vector3 targetVelocity = targetDir * chaseSpeed;
            Vector3 velocityChange = targetVelocity - new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            velocityChange = Vector3.ClampMagnitude(velocityChange, acceleration * Time.fixedDeltaTime);
            rb.AddForce(velocityChange, ForceMode.VelocityChange);
        }

        public void ApplyKnockback(Vector3 force)
        {
            if (isDead) return;

            // Apply velocity change
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z) * 0.1f + new Vector3(0f, rb.linearVelocity.y, 0f); // Damp current velocity
            rb.AddForce(force, ForceMode.VelocityChange);
            
            // Set recovery time during which AI does not apply chase forces
            recoveryTimer = knockbackRecoveryTime;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (isDead) return;

            PlayerController player = collision.gameObject.GetComponent<PlayerController>();
            if (player != null)
            {
                // Contact with player: Apply heavy knockback to player, and knockback to self
                Vector3 playerToGuard = (transform.position - player.transform.position);
                playerToGuard.y = 0f;
                playerToGuard.Normalize();

                // Player is pushed back
                player.ApplyKnockback(-playerToGuard * playerContactKnockback);

                // Guard is pushed back
                ApplyKnockback(playerToGuard * selfContactKnockback);
            }
        }

        public void DieByBomb(Vector3 force)
        {
            if (isDead) return;
            isDead = true;

            // Apply explosive force
            rb.linearVelocity = Vector3.zero;
            rb.AddForce(force, ForceMode.VelocityChange);

            // Add rewards to session
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddGold(goldReward);
                GameManager.Instance.AddScore(scoreReward);
            }

            // Simple shrink and destroy effect
            StartCoroutine(DieCoroutine());
        }

        private System.Collections.IEnumerator DieCoroutine()
        {
            // Turn off colliders so guard doesn't interact anymore
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            
            float duration = 0.3f;
            float elapsed = 0f;
            Vector3 initialScale = transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, elapsed / duration);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
