using UnityEngine;
using Prototype.Player;
using Prototype.AI;

namespace Prototype.Environment
{
    public class PoleObstacle : MonoBehaviour
    {
        [Header("Knockback Settings")]
        [SerializeField] private float playerKnockbackForce = 5f;
        [SerializeField] private float guardKnockbackForce = 7f;

        private void OnCollisionEnter(Collision collision)
        {
            HandleCollision(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            // Safeguard to prevent sticking if they walk continuously into the pole
            HandleCollision(collision);
        }

        private void HandleCollision(Collision collision)
        {
            GameObject hitObject = collision.gameObject;

            // Calculate horizontal knockback direction
            Vector3 contactPoint = collision.contacts[0].point;
            Vector3 knockbackDir = (hitObject.transform.position - transform.position);
            knockbackDir.y = 0f; // Limit knockback to horizontal plane
            knockbackDir.Normalize();

            // Check if it's the player
            PlayerController player = hitObject.GetComponent<PlayerController>();
            if (player != null)
            {
                // Stop player sliding momentum (reset Rigidbody velocity on horizontal plane)
                Rigidbody rb = hitObject.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                }

                // Apply subtle knockback away from pole
                player.ApplyKnockback(knockbackDir * playerKnockbackForce);
                return;
            }

            // Check if it's a Guard
            GuardAI guard = hitObject.GetComponent<GuardAI>();
            if (guard != null)
            {
                // Apply knockback to guard
                guard.ApplyKnockback(knockbackDir * guardKnockbackForce);
            }
        }
    }
}
