using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Prototype.Player;
using Prototype.Bombs;

namespace Prototype.Managers
{
    public class ModeManager : MonoBehaviour
    {
        public static ModeManager Instance { get; private set; }

        [Header("Prefabs")]
        [SerializeField] private GameObject bombPrefab;
        [SerializeField] private GameObject guardPrefab;

        [Header("Spawn Settings")]
        [SerializeField] private float platformRadius = 14f;
        
        [Header("Standard Wave Configuration")]
        [SerializeField] private float standardDuration = 30f;
        [SerializeField] private Vector2 standardBombInterval = new Vector2(2f, 4f);
        [SerializeField] private Vector2 standardGuardInterval = new Vector2(6f, 10f);
        [SerializeField] private int standardGuardsPerWave = 2;

        [Header("Chaos Wave Configuration")]
        [SerializeField] private float chaosDuration = 15f;
        [SerializeField] private float tutorialOverlayDuration = 4f;
        [SerializeField] private Vector2 chaosBombInterval = new Vector2(0.6f, 1.2f);
        [SerializeField] private Vector2 chaosGuardInterval = new Vector2(3f, 5f);
        [SerializeField] private int chaosGuardsPerWave = 4;
        [SerializeField] private float chaosBombPlayerOffset = 2.5f;

        // Mode States
        private bool isChaosActive = false;
        private float modeTimer = 0f;
        
        private float nextBombSpawnTime = 0f;
        private float nextGuardSpawnTime = 0f;

        public bool IsChaosActive => isChaosActive;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Playing)
            {
                // Reset mode parameters
                isChaosActive = false;
                modeTimer = 0f;
                ResetSpawnTimers();
            }
        }

        private void ResetSpawnTimers()
        {
            float survivalTime = GameManager.Instance != null ? GameManager.Instance.SurvivalTime : 0f;
            
            float bombMin = isChaosActive ? chaosBombInterval.x : standardBombInterval.x;
            float bombMax = isChaosActive ? chaosBombInterval.y : standardBombInterval.y;
            nextBombSpawnTime = survivalTime + Random.Range(bombMin, bombMax);

            float guardMin = isChaosActive ? chaosGuardInterval.x : standardGuardInterval.x;
            float guardMax = isChaosActive ? chaosGuardInterval.y : standardGuardInterval.y;
            nextGuardSpawnTime = survivalTime + Random.Range(guardMin, guardMax);
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            float sessionTime = GameManager.Instance.SurvivalTime;
            modeTimer += Time.deltaTime;

            // Handle transition between Standard and Chaos modes
            if (!isChaosActive)
            {
                if (modeTimer >= standardDuration)
                {
                    StartCoroutine(TransitionToChaosWave());
                }
            }
            else
            {
                if (modeTimer >= chaosDuration)
                {
                    TransitionToStandardSurvival();
                }
            }

            // Spawning Logic
            if (sessionTime >= nextBombSpawnTime)
            {
                SpawnBomb();
                
                float bombMin = isChaosActive ? chaosBombInterval.x : standardBombInterval.x;
                float bombMax = isChaosActive ? chaosBombInterval.y : standardBombInterval.y;
                nextBombSpawnTime = sessionTime + Random.Range(bombMin, bombMax);
            }

            if (sessionTime >= nextGuardSpawnTime)
            {
                SpawnGuardWave();

                float guardMin = isChaosActive ? chaosGuardInterval.x : standardGuardInterval.x;
                float guardMax = isChaosActive ? chaosGuardInterval.y : standardGuardInterval.y;
                nextGuardSpawnTime = sessionTime + Random.Range(guardMin, guardMax);
            }
        }

        private IEnumerator TransitionToChaosWave()
        {
            // Triggers overlay displaying Chaos Wave rules
            /*if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowChaosWaveTutorial(tutorialOverlayDuration);
            }*/

            // Yield for tutorial duration before actually boosting difficulty (game timer keeps ticking)
            yield return new WaitForSeconds(tutorialOverlayDuration);

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                isChaosActive = true;
                modeTimer = 0f;
                ResetSpawnTimers();
            }
        }

        private void TransitionToStandardSurvival()
        {
            isChaosActive = false;
            modeTimer = 0f;
            ResetSpawnTimers();
        }

        private void SpawnBomb()
        {
            if (GameManager.Instance == null) return;

            // Get available bomb types based on session duration
            float survivalTime = GameManager.Instance.SurvivalTime;
            List<BombType> availableBombs = new List<BombType>();
            float totalWeight = 0f;

            foreach (var bomb in GameManager.Instance.AllBombTypes)
            {
                if (survivalTime >= bomb.introductionTime)
                {
                    availableBombs.Add(bomb);
                    totalWeight += bomb.baseSpawnWeight;
                }
            }

            if (availableBombs.Count == 0) return;

            // Weighted random selection
            BombType selectedType = availableBombs[0];
            float randomVal = Random.Range(0f, totalWeight);
            float weightSum = 0f;

            foreach (var bomb in availableBombs)
            {
                weightSum += bomb.baseSpawnWeight;
                if (randomVal <= weightSum)
                {
                    selectedType = bomb;
                    break;
                }
            }

            // Select spawn coordinates
            Vector3 spawnPos = Vector3.zero;

            if (isChaosActive && GameManager.Instance.ActivePlayer != null)
            {
                // In Chaos mode, cluster bombs directly over the player's position with minor offset
                Vector3 playerPos = GameManager.Instance.ActivePlayer.transform.position;
                Vector2 randomCircle = Random.insideUnitCircle * chaosBombPlayerOffset;
                
                spawnPos = new Vector3(
                    playerPos.x + randomCircle.x,
                    selectedType.spawnHeight,
                    playerPos.z + randomCircle.y
                );
            }
            else
            {
                // Standard mode: Spawn randomly across the platform
                Vector2 randomPoint = Random.insideUnitCircle * platformRadius;
                spawnPos = new Vector3(randomPoint.x, selectedType.spawnHeight, randomPoint.y);
            }

            // Instantiate bomb
            if (bombPrefab != null)
            {
                GameObject bombObj = Instantiate(bombPrefab, spawnPos, Quaternion.identity);
                BombBase bombBase = bombObj.GetComponent<BombBase>();
                if (bombBase != null)
                {
                    bombBase.Initialize(selectedType, spawnPos, 0f); // Floor level is 0
                }
            }
        }

        private void SpawnGuardWave()
        {
            if (GameManager.Instance == null) return;

            int guardsToSpawn = isChaosActive ? chaosGuardsPerWave : standardGuardsPerWave;

            for (int i = 0; i < guardsToSpawn; i++)
            {
                // Spawn guards along the edges of the platform, away from the player
                Vector2 spawnCoords;
                if (GameManager.Instance.ActivePlayer != null)
                {
                    Vector3 playerPos = GameManager.Instance.ActivePlayer.transform.position;
                    
                    // Choose an angle pointing away from player, or randomized coordinates with min distance check
                    float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    float dist = platformRadius - 1f; // Spawn near border
                    spawnCoords = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);
                }
                else
                {
                    float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    spawnCoords = new Vector2(Mathf.Cos(angle) * platformRadius, Mathf.Sin(angle) * platformRadius);
                }

                if (guardPrefab != null)
                {
                    Vector3 spawnPos = new Vector3(spawnCoords.x, 0.5f, spawnCoords.y);
                    Instantiate(guardPrefab, spawnPos, Quaternion.identity);
                }
            }
        }
    }
}
