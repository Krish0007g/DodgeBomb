using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype.Managers
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("HUD Elements")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI scoreText;
        //[SerializeField] private Text goldText;
        //[SerializeField] private Text activeCharacterText;
        [SerializeField] private TextMeshProUGUI notificationText;
        [SerializeField] private GameObject chaosTutorialOverlay;
        [SerializeField] private TextMeshProUGUI chaosTutorialOverlayText;

        [Header("Main Menu Elements")]
        [SerializeField] private TextMeshProUGUI mainMenuHighScoreText;
        //[SerializeField] private Text mainMenuGoldText;
        [SerializeField] private Button selectStandardButton;
        [SerializeField] private Button selectPremiumButton;
        [SerializeField] private TextMeshProUGUI selectPremiumButtonText;

        [Header("Game Over Elements")]
        [SerializeField] private TextMeshProUGUI gameOverTitleText;
        [SerializeField] private TextMeshProUGUI gameOverStatsText;

        private Coroutine notificationCoroutine;
        private Coroutine chaosTutorialCoroutine;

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
                GameManager.Instance.OnStateChanged += SyncUIPanels;
                //GameManager.Instance.OnGoldChanged += UpdateHUDGold;
            }

            SyncUIPanels(GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.MainMenu);
            SetupMenuButtons();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= SyncUIPanels;
                //GameManager.Instance.OnGoldChanged -= UpdateHUDGold;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            // Sync HUD Timer and Score
            if (timerText != null)
            {
                timerText.text = $"Time: {GameManager.Instance.SurvivalTime:F1}s";
            }

            if (scoreText != null)
            {
                scoreText.text = $"Score: {GameManager.Instance.CurrentScore}";
            }

            // Sync HUD Player Health
            if (GameManager.Instance.ActivePlayer != null && healthSlider != null)
            {
                healthSlider.maxValue = GameManager.Instance.ActivePlayer.MaxHealth;
                healthSlider.value = GameManager.Instance.ActivePlayer.CurrentHealth;
            }
        }

        private void SyncUIPanels(GameState state)
        {
            mainMenuPanel.SetActive(state == GameState.MainMenu);
            hudPanel.SetActive(state == GameState.Playing);
            gameOverPanel.SetActive(state == GameState.GameOver);

            if (state == GameState.MainMenu)
            {
                UpdateMainMenuUI();
            }
            else if (state == GameState.Playing)
            {
                //UpdateHUDGold(0);
                /*if (activeCharacterText != null && GameManager.Instance.ActivePlayer != null)
                {
                    var profile = GameManager.Instance.ActivePlayer.ActiveProfile;
                    activeCharacterText.text = profile != null ? profile.characterName : "Hero";
                }*/
                
                if (notificationText != null) notificationText.gameObject.SetActive(false);
                if (chaosTutorialOverlay != null) chaosTutorialOverlay.gameObject.SetActive(false);
            }
            else if (state == GameState.GameOver)
            {
                UpdateGameOverUI();
            }
        }

        private void SetupMenuButtons()
        {
            if (selectStandardButton != null)
            {
                selectStandardButton.onClick.AddListener(() =>
                {
                    GameManager.Instance.SelectCharacter(false);
                    UpdateMainMenuUI();
                });
            }

            if (selectPremiumButton != null)
            {
                selectPremiumButton.onClick.AddListener(() =>
                {
                    if (GameManager.Instance.IsPremiumUnlocked)
                    {
                        GameManager.Instance.SelectCharacter(true);
                    }
                    else
                    {
                        // Attempt to buy
                        GameManager.Instance.UnlockPremiumCharacter();
                    }
                    UpdateMainMenuUI();
                });
            }
        }

        private void UpdateMainMenuUI()
        {
            if (GameManager.Instance == null) return;

            if (mainMenuHighScoreText != null)
            {
                mainMenuHighScoreText.text = $"High Score: {GameManager.Instance.HighScore}";
            }

            /*if (mainMenuGoldText != null)
            {
                mainMenuGoldText.text = $"Total Gold: {GameManager.Instance.TotalGold}";
            }*/

            bool isPremiumUnlocked = GameManager.Instance.IsPremiumUnlocked;
            bool isUsingPremium = GameManager.Instance.UsePremiumCharacter;

            // Update character buttons outline or color based on selection
            if (selectStandardButton != null)
            {
                ColorBlock colors = selectStandardButton.colors;
                colors.normalColor = !isUsingPremium ? Color.green : Color.white;
                colors.selectedColor = colors.normalColor;
                selectStandardButton.colors = colors;
            }

            if (selectPremiumButton != null)
            {
                ColorBlock colors = selectPremiumButton.colors;
                if (!isPremiumUnlocked)
                {
                    colors.normalColor = Color.gray;
                    if (selectPremiumButtonText != null) selectPremiumButtonText.text = "Unlock Premium (100 Gold)";
                }
                else
                {
                    colors.normalColor = isUsingPremium ? Color.green : Color.white;
                    if (selectPremiumButtonText != null) selectPremiumButtonText.text = "Select Premium";
                }
                colors.selectedColor = colors.normalColor;
                selectPremiumButton.colors = colors;
            }
        }

        /*private void UpdateHUDGold(int sessionGold)
        {
            if (goldText != null)
            {
                goldText.text = $"Gold: {sessionGold}";
            }
        }*/

        private void UpdateGameOverUI()
        {
            if (GameManager.Instance == null) return;

            if (gameOverTitleText != null)
            {
                gameOverTitleText.text = "SESSION OVER";
            }

            if (gameOverStatsText != null)
            {
                gameOverStatsText.text = $"Survival Time: {GameManager.Instance.SurvivalTime:F1}s\n" +
                                         $"Score Achieved: {GameManager.Instance.CurrentScore}\n" +
                                         $"High Score: {GameManager.Instance.HighScore}";
            }
        }

        // --- Notifications and Overlays ---

        public void ShowBombUnlockNotification(int current, int total)
        {
            if (notificationCoroutine != null)
            {
                StopCoroutine(notificationCoroutine);
            }
            notificationCoroutine = StartCoroutine(AnimateNotification($"Bombs Unlocked: {current} / {total}"));
        }

        private IEnumerator AnimateNotification(string text)
        {
            if (notificationText == null) yield break;

            notificationText.text = text;
            notificationText.gameObject.SetActive(true);
            notificationText.color = new Color(notificationText.color.r, notificationText.color.g, notificationText.color.b, 1f);

            yield return new WaitForSeconds(3f);

            // Fade out
            float elapsed = 0f;
            float duration = 1f;
            Color baseColor = notificationText.color;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                notificationText.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - (elapsed / duration));
                yield return null;
            }

            notificationText.gameObject.SetActive(false);
        }

        public void ShowChaosWaveTutorial(float duration)
        {
            if (chaosTutorialCoroutine != null)
            {
                StopCoroutine(chaosTutorialCoroutine);
            }
            chaosTutorialCoroutine = StartCoroutine(AnimateChaosTutorial(duration));
        }

        private IEnumerator AnimateChaosTutorial(float duration)
        {
            //if (chaosTutorialOverlay == null) yield break;

            if (chaosTutorialOverlayText != null)
            {
                chaosTutorialOverlayText.text = "!!! CHAOS WAVE INCOMING !!!\n\n- BOMBS WILL TARGET YOUR LOCATION\n- SURVIVE INTERMITTENT GUARD CHARGES\n- BAIT GUARDS INTO SHRINKING SHADOWS";
            }

            chaosTutorialOverlay.SetActive(true);

            yield return new WaitForSeconds(duration);

            chaosTutorialOverlay.SetActive(false);
        }

        // --- Button Trigger Handlers ---

        public void OnClickPlay()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGame();
            }
        }

        public void OnClickGoToMenu()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GoToMainMenu();
            }
        }
    }
}
