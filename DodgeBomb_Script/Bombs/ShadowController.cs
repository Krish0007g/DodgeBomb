using UnityEngine;

namespace Prototype.Bombs
{
    public class ShadowController : MonoBehaviour
    {
        private Transform bombTransform;
        private float spawnHeight;
        private Vector3 initialPosition;
        private Vector3 targetLandingPosition;
        private float startScale;
        private float endScale;

        private bool isInitialized = false;

        /// <summary>
        /// Initializes the shadow tracker.
        /// </summary>
        /// <param name="bomb">The descending bomb transform.</param>
        /// <param name="height">The initial spawn height of the bomb.</param>
        /// <param name="targetPoint">The randomized landing point on the platform floor.</param>
        /// <param name="initialScale">The start size of the shadow.</param>
        /// <param name="finalScale">The final size of the shadow on impact.</param>
        public void Initialize(Transform bomb, float height, Vector3 targetPoint, float initialScale, float finalScale)
        {
            bombTransform = bomb;
            spawnHeight = height;
            
            // Set positions
            initialPosition = new Vector3(bomb.position.x, targetPoint.y + 0.02f, bomb.position.z); // Slightly offset upwards to prevent z-fighting
            targetLandingPosition = new Vector3(targetPoint.x, targetPoint.y + 0.02f, targetPoint.z);
            
            startScale = initialScale;
            endScale = finalScale;

            transform.position = initialPosition;
            transform.localScale = new Vector3(startScale, 0.01f, startScale);

            isInitialized = true;
        }

        private void Update()
        {
            if (!isInitialized || bombTransform == null)
            {
                Destroy(gameObject);
                return;
            }

            // Calculate interpolation factor based on bomb height relative to its initial spawn height
            float heightRemaining = Mathf.Max(0f, bombTransform.position.y - targetLandingPosition.y);
            float t = Mathf.Clamp01(1f - (heightRemaining / spawnHeight));

            // Shift position towards the target landing point
            transform.position = Vector3.Lerp(initialPosition, targetLandingPosition, t);

            // Shrink scale
            float currentScale = Mathf.Lerp(startScale, endScale, t);
            transform.localScale = new Vector3(currentScale, transform.localScale.y, currentScale);
        }
    }
}
