using System.Collections.Generic;
using UnityEngine;
using Prototype.Player;
using Prototype.AI;

namespace Prototype.Bombs
{
    public class Shockwave : MonoBehaviour
    {
        [Header("Visual Settings")]
        [SerializeField] private float expansionDuration = 0.5f;
        [SerializeField] private LineRenderer ringVisual; // Optional visual ring

        [Header("Physics Settings")]
        [SerializeField] private float knockbackForce = 15f;
        [SerializeField] private LayerMask hitLayers;

        private float maxRadius;
        private float maxDamage;
        private float currentRadius = 0f;
        private float timer = 0f;
        private bool isInitialized = false;

        private List<Collider> hitColliders = new List<Collider>();

        public void Initialize(float radius, float damage)
        {
            maxRadius = radius;
            maxDamage = damage;
            currentRadius = 0f;
            timer = 0f;
            hitColliders.Clear();
            isInitialized = true;

            // Optional visual setup: if LineRenderer is available, create a horizontal circle
            if (ringVisual != null)
            {
                ringVisual.positionCount = 37; // 10-degree increments + close loop
                ringVisual.useWorldSpace = false;
                UpdateRingVisual(0f);
            }
        }

        private void Update()
        {
            if (!isInitialized) return;

            timer += Time.deltaTime;
            float t = timer / expansionDuration;
            
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // Calculate current radius of expansion
            currentRadius = Mathf.Lerp(0f, maxRadius, t);
            
            // Sync visual scale
            transform.localScale = new Vector3(currentRadius * 2f, 0.1f, currentRadius * 2f);
            if (ringVisual != null)
            {
                UpdateRingVisual(currentRadius);
            }

            // Detect entities within expanding ring
            Collider[] colliders = Physics.OverlapSphere(transform.position, currentRadius, hitLayers);
            foreach (var col in colliders)
            {
                if (hitColliders.Contains(col)) continue;

                // Handle Player hit
                PlayerController player = col.GetComponent<PlayerController>();
                if (player != null)
                {
                    hitColliders.Add(col);

                    // Ground check determines damage amount (80% mitigation if jumping)
                    float finalDamage = maxDamage;
                    if (!player.IsGrounded)
                    {
                        finalDamage = maxDamage * 0.2f; // Mitigate by 80%
                    }

                    player.TakeDamage(finalDamage);

                    // Apply knockback away from shockwave center
                    Vector3 knockDir = (player.transform.position - transform.position);
                    knockDir.y = 0f;
                    knockDir.Normalize();
                    player.ApplyKnockback(knockDir * knockbackForce);
                    continue;
                }

                // Handle Guard hit
                GuardAI guard = col.GetComponent<GuardAI>();
                if (guard != null)
                {
                    hitColliders.Add(col);
                    
                    // Apply knockback
                    Vector3 knockDir = (guard.transform.position - transform.position);
                    knockDir.y = 0f;
                    knockDir.Normalize();
                    
                    // Shockwaves eliminate guards
                    guard.DieByBomb(knockDir * knockbackForce);
                }
            }
        }

        private void UpdateRingVisual(float radius)
        {
            float angle = 0f;
            for (int i = 0; i < 37; i++)
            {
                float x = Mathf.Sin(angle * Mathf.Deg2Rad) * radius;
                float z = Mathf.Cos(angle * Mathf.Deg2Rad) * radius;
                ringVisual.SetPosition(i, new Vector3(x, 0.05f, z));
                angle += 10f;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, maxRadius);
        }
    }
}
