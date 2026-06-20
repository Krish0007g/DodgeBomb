using System;
using System.Collections.Generic;
using UnityEngine;
using Prototype.Player;
using Prototype.Bombs;
using Random = UnityEngine.Random;

namespace Prototype.Managers
{
    public enum GameState
    {
        MainMenu,
        Playing,
        GameOver
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Prefabs")]
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private GameObject polePrefab;

        [Header("Spawn Configurations")]
        [SerializeField] private float platformRadius = 14f;
        [SerializeField] private float minPoleDistance = 3f;

        [Header("Characters")]
        [SerializeField] private CharacterProfile standardProfile;
        [SerializeField] private CharacterProfile premiumProfile;

        [Header("Bomb Progression")]
        [SerializeField] private List<BombType> allBombTypes = new List<BombType>();

        // Session State
        private GameState currentState = GameState.MainMenu;
        private float survivalTime = 0f;
        private int currentScore = 0;
        private int sessionGoldEarned = 0;
        private bool isPremiumUnlocked = false;
        private bool usePremiumCharacter = false;

        // Persistent stats
        private int totalGold = 0;
        private int highScore = 0;

        // Active Player instance
        private PlayerController activePlayer;
        private HashSet<BombType> explodedBombTypesInSession = new HashSet<BombType>();

        // Events
        public event Action<GameState> OnStateChanged;
        public event Action<int> OnGoldChanged;

        // Getters
        public GameState CurrentState => currentState;
        public float SurvivalTime => survivalTime;
        public int CurrentScore => currentScore;
        public int SessionGoldEarned => sessionGoldEarned;
        public int TotalGold => totalGold;
        public int HighScore => highScore;
        public bool IsPremiumUnlocked => isPremiumUnlocked;
        public bool UsePremiumCharacter => usePremiumCharacter;
        public PlayerController ActivePlayer => activePlayer;
        public List<BombType> AllBombTypes => allBombTypes;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            LoadData();
        }

        private void Update()
        {
            if (currentState == GameState.Playing)
            {
                survivalTime += Time.deltaTime;
                // Award small score for surviving
                currentScore = Mathf.RoundToInt(survivalTime * 10f) + (currentScore % 100);
            }
        }

        public void StartGame()
        {
            // Transition State
            currentState = GameState.Playing;
            survivalTime = 0f;
            currentScore = 0;
            sessionGoldEarned = 0;
            explodedBombTypesInSession.Clear();

            // Clear old gameplay elements
            ClearCurrentSessionObjects();

            // Spawn Obstacle Poles (Exactly 3 to 5)
            SpawnPoles();

            // Spawn Player
            CharacterProfile selectedProfile = (usePremiumCharacter && isPremiumUnlocked) ? premiumProfile : standardProfile;
            GameObject playerObj = Instantiate(playerPrefab, Vector3.up * 1f, Quaternion.identity);
            activePlayer = playerObj.GetComponent<PlayerController>();
            if (activePlayer != null)
            {
                activePlayer.InitializeProfile(selectedProfile);
            }

            OnStateChanged?.Invoke(currentState);
        }

        public void GameOver(bool fellOff)
        {
            currentState = GameState.GameOver;
            
            // Add session gold to total gold
            totalGold += sessionGoldEarned;

            // Check and update High Score
            int finalScore = currentScore;
            if (finalScore > highScore)
            {
                highScore = finalScore;
            }

            SaveData();

            OnStateChanged?.Invoke(currentState);
        }

        public void GoToMainMenu()
        {
            currentState = GameState.MainMenu;
            ClearCurrentSessionObjects();
            OnStateChanged?.Invoke(currentState);
        }

        public void AddGold(int amount)
        {
            if (currentState != GameState.Playing) return;
            sessionGoldEarned += amount;
            OnGoldChanged?.Invoke(sessionGoldEarned);
        }

        public void AddScore(int amount)
        {
            if (currentState != GameState.Playing) return;
            currentScore += amount;
        }

        public void OnBombExploded(BombType type)
        {
            if (currentState != GameState.Playing) return;

            // Check if this type has exploded yet in the session
            if (!explodedBombTypesInSession.Contains(type))
            {
                explodedBombTypesInSession.Add(type);

                // Trigger UI notification
                int currentUnlockedCount = explodedBombTypesInSession.Count;
                int totalInGame = allBombTypes.Count;
                
               /* if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowBombUnlockNotification(currentUnlockedCount, totalInGame);
                }*/
            }
        }

        public bool UnlockPremiumCharacter()
        {
            if (isPremiumUnlocked) return true;
            
            if (premiumProfile != null && totalGold >= premiumProfile.goldCost)
            {
                totalGold -= premiumProfile.goldCost;
                isPremiumUnlocked = true;
                usePremiumCharacter = true; // Auto select on unlock
                SaveData();
                return true;
            }
            return false;
        }

        public void SelectCharacter(bool usePremium)
        {
            if (usePremium && !isPremiumUnlocked) return;
            usePremiumCharacter = usePremium;
        }

        private void SpawnPoles()
        {
            int poleCount = Random.Range(3, 6); // Random range is exclusive on upper bound for integers, so [3, 5] inclusive
            List<Vector2> spawnedCoordinates = new List<Vector2>();

            for (int i = 0; i < poleCount; i++)
            {
                Vector2 polePos;
                int attempts = 0;
                bool valid = false;

                // Try to find a spot away from center (player spawn) and other poles
                do
                {
                    float dist = Random.Range(minPoleDistance, platformRadius - 2f);
                    float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    polePos = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

                    valid = true;
                    foreach (var coordinate in spawnedCoordinates)
                    {
                        if (Vector2.Distance(polePos, coordinate) < minPoleDistance)
                        {
                            valid = false;
                            break;
                        }
                    }
                    attempts++;
                } while (!valid && attempts < 100);

                spawnedCoordinates.Add(polePos);
                
                // Spawn pole
                if (polePrefab != null)
                {
                    Vector3 worldPos = new Vector3(polePos.x, 0.5f, polePos.y); // Floor is at y=0, pole height 1
                    Instantiate(polePrefab, worldPos, Quaternion.identity);
                }
            }
        }

        private void ClearCurrentSessionObjects()
        {
            // Destroy player
            if (activePlayer != null)
            {
                Destroy(activePlayer.gameObject);
                activePlayer = null;
            }

            // Destroy poles
            Environment.PoleObstacle[] poles = FindObjectsOfType<Environment.PoleObstacle>();
            foreach (var pole in poles)
            {
                Destroy(pole.gameObject);
            }

            // Destroy AI guards
            AI.GuardAI[] guards = FindObjectsOfType<AI.GuardAI>();
            foreach (var guard in guards)
            {
                Destroy(guard.gameObject);
            }

            // Destroy bombs and shadows
            Bombs.BombBase[] bombs = FindObjectsOfType<Bombs.BombBase>();
            foreach (var bomb in bombs)
            {
                Destroy(bomb.gameObject);
            }

            Bombs.ShadowController[] shadows = FindObjectsOfType<Bombs.ShadowController>();
            foreach (var shadow in shadows)
            {
                Destroy(shadow.gameObject);
            }

            Bombs.Shockwave[] shockwaves = FindObjectsOfType<Bombs.Shockwave>();
            foreach (var sw in shockwaves)
            {
                Destroy(sw.gameObject);
            }
        }

        private void LoadData()
        {
            totalGold = PlayerPrefs.GetInt("TotalGold", 0);
            highScore = PlayerPrefs.GetInt("HighScore", 0);
            isPremiumUnlocked = PlayerPrefs.GetInt("PremiumUnlocked", 0) == 1;
            usePremiumCharacter = PlayerPrefs.GetInt("UsePremium", 0) == 1;
        }

        private void SaveData()
        {
            PlayerPrefs.SetInt("TotalGold", totalGold);
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.SetInt("PremiumUnlocked", isPremiumUnlocked ? 1 : 0);
            PlayerPrefs.SetInt("UsePremium", usePremiumCharacter ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
