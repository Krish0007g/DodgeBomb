using UnityEngine;

namespace Prototype.Bombs
{
    public class BombBase : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private BombType type;
        [SerializeField] private GameObject shadowPrefab;
        [SerializeField] private GameObject shockwavePrefab;

        [Header("Shadow Settings")]
        [SerializeField] private float initialShadowRadius = 5f;
        [SerializeField] private float finalShadowRadius = 0.8f;

        private Vector3 startPosition;
        private Vector3 targetLandingPoint;
        private float spawnHeight;
        private float floorY;
        private bool isInitialized = false;
        private GameObject activeShadow;

        public BombType Type => type;

        /// <summary>
        /// Manually initialize the bomb when instantiated dynamically.
        /// </summary>
        public void Initialize(BombType bombType, Vector3 spawnPosition, float targetFloorY)
        {
            type = bombType;
            startPosition = spawnPosition;
            floorY = targetFloorY;
            spawnHeight = spawnPosition.y - floorY;

            transform.position = startPosition;

            // Apply visual color from BombType
            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = type.bombColor;
            }

            // Calculate randomized landing point within the initial shadow radius
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float distance = Random.Range(0f, initialShadowRadius);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            targetLandingPoint = new Vector3(startPosition.x + offset.x, floorY, startPosition.z + offset.z);

            // Spawn and initialize shadow
            if (shadowPrefab != null)
            {
                activeShadow = Instantiate(shadowPrefab, new Vector3(startPosition.x, floorY, startPosition.z), Quaternion.identity);
                ShadowController shadowCtrl = activeShadow.GetComponent<ShadowController>();
                if (shadowCtrl != null)
                {
                    shadowCtrl.Initialize(transform, spawnHeight, targetLandingPoint, initialShadowRadius * 2f, finalShadowRadius * 2f);
                }
            }

            isInitialized = true;
        }

        private void Start()
        {
            // Fallback initialization if placed directly in editor for testing
            if (!isInitialized)
            {
                Initialize(type, transform.position, 0f);
            }
        }

        private void Update()
        {
            if (!isInitialized || Managers.GameManager.Instance == null || Managers.GameManager.Instance.CurrentState != Managers.GameState.Playing)
            {
                return;
            }

            // Descend bomb height
            float newY = transform.position.y - (type.fallingSpeed * Time.deltaTime);

            if (newY <= floorY)
            {
                Explode();
            }
            else
            {
                // Interpolate X and Z positions as bomb falls to match the shifting shadow target
                float currentHeightRemaining = newY - floorY;
                float t = Mathf.Clamp01(1f - (currentHeightRemaining / spawnHeight));

                Vector3 currentHorizontal = Vector3.Lerp(
                    new Vector3(startPosition.x, 0f, startPosition.z),
                    new Vector3(targetLandingPoint.x, 0f, targetLandingPoint.z),
                    t
                );

                transform.position = new Vector3(currentHorizontal.x, newY, currentHorizontal.z);
            }
        }

        private void Explode()
        {
            // Spawn shockwave prefab at target position
            if (shockwavePrefab != null)
            {
                GameObject shockwaveObj = Instantiate(shockwavePrefab, targetLandingPoint, Quaternion.identity);
                Shockwave shockwave = shockwaveObj.GetComponent<Shockwave>();
                if (shockwave != null)
                {
                    shockwave.Initialize(type.explosionRadius, type.damage);
                }
            }

            // Notify GameManager of bomb explosion (for pool progression text trigger)
            if (Managers.GameManager.Instance != null)
            {
                Managers.GameManager.Instance.OnBombExploded(type);
            }

            // Cleanup shadow and self
            if (activeShadow != null)
            {
                Destroy(activeShadow);
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (activeShadow != null)
            {
                Destroy(activeShadow);
            }
        }
    }
}
