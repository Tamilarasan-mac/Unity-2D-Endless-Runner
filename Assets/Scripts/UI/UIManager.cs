using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>
    /// Owns every menu and HUD screen. It listens to <see cref="GameManager"/> and
    /// <see cref="ScoreManager"/> events and reacts by switching screens and updating
    /// labels. All button wiring lives here so the scene stays easy to reason about.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private Canvas canvas;

        [Header("Screens")]
        [SerializeField] private UIScreen mainMenuScreen;
        [SerializeField] private UIScreen hudScreen;
        [SerializeField] private UIScreen pauseScreen;
        [SerializeField] private UIScreen gameOverScreen;
        [SerializeField] private UIScreen settingsScreen;

        [Header("HUD")]
        [SerializeField] private HUDView hudView;
        [SerializeField] private Button pauseButton;

        [Header("Main Menu")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button menuSettingsButton;
        [SerializeField] private Text menuHighScoreText;
        [SerializeField] private Text menuTotalCoinsText;

        [Header("Pause Menu")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseMainMenuButton;
        [SerializeField] private Text pauseScoreText;

        [Header("Game Over")]
        [SerializeField] private Text gameOverScoreText;
        [SerializeField] private Text gameOverCoinsText;
        [SerializeField] private Text gameOverBestText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private Button gameOverRestartButton;
        [SerializeField] private Button gameOverMainMenuButton;

        [Header("Settings")]
        [SerializeField] private SettingsView settingsView;
        [SerializeField] private Button settingsCloseButton;

        [Header("Touch Controls")]
        [SerializeField] private GameObject touchControlsRoot;

        [Header("Options")]
        [Tooltip("Show the on-screen Jump button in the editor/desktop for testing mobile layout.")]
        [SerializeField] private bool showTouchControlsInEditor = false;

        [Tooltip("How often per second the HUD numbers are refreshed.")]
        [SerializeField] private float hudRefreshInterval = 0.08f;

        private int _score;
        private int _coins;
        private int _highScore;
        private float _distance;
        private float _hudTimer;

        private void Awake()
        {
            // Fallbacks make the UI work even if a reference was not assigned in the Inspector.
            if (gameManager == null) gameManager = GameManager.Instance;
            if (gameManager == null) gameManager = SceneUtils.Find<GameManager>();
            if (scoreManager == null && gameManager != null) scoreManager = gameManager.Score;
            if (audioManager == null) audioManager = AudioManager.Instance;
            if (canvas == null) canvas = GetComponentInParent<Canvas>();

            if (gameManager != null) gameManager.StateChanged += OnStateChanged;
            if (scoreManager != null) scoreManager.Changed += OnScoreChanged;

            WireButtons();
            AddClickSoundToAllButtons();
        }

        private void Start()
        {
            if (audioManager == null) audioManager = AudioManager.Instance;
            if (settingsView != null) settingsView.Bind(audioManager);

            // Initial label refresh in case events fired before Start.
            if (scoreManager != null)
            {
                OnScoreChanged(scoreManager.Score, scoreManager.Coins, scoreManager.HighScore, scoreManager.Distance);
            }

            RefreshMenuTexts();
        }

        private void OnDestroy()
        {
            if (gameManager != null) gameManager.StateChanged -= OnStateChanged;
            if (scoreManager != null) scoreManager.Changed -= OnScoreChanged;
        }

        private void Update()
        {
            // Refresh HUD text at a fixed low rate instead of every frame to save layout work.
            if (hudView == null) return;

            _hudTimer -= Time.unscaledDeltaTime;
            if (_hudTimer > 0f) return;

            _hudTimer = Mathf.Max(0.02f, hudRefreshInterval);
            hudView.Refresh(_score, _coins, _highScore, _distance);
        }

        // ------------------------------------------------------------- Wiring

        private void WireButtons()
        {
            if (gameManager != null)
            {
                if (playButton != null) playButton.onClick.AddListener(gameManager.StartGame);
                if (pauseButton != null) pauseButton.onClick.AddListener(gameManager.PauseGame);
                if (resumeButton != null) resumeButton.onClick.AddListener(gameManager.ResumeGame);
                if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(gameManager.RestartGame);
                if (pauseMainMenuButton != null) pauseMainMenuButton.onClick.AddListener(gameManager.ReturnToMainMenu);
                if (gameOverRestartButton != null) gameOverRestartButton.onClick.AddListener(gameManager.RestartGame);
                if (gameOverMainMenuButton != null) gameOverMainMenuButton.onClick.AddListener(gameManager.ReturnToMainMenu);
            }

            if (menuSettingsButton != null) menuSettingsButton.onClick.AddListener(OpenSettings);
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(OpenSettings);
            if (settingsCloseButton != null) settingsCloseButton.onClick.AddListener(CloseSettings);
        }

        /// <summary>Adds a UI click sound to every Button under the Canvas (including inactive ones).</summary>
        private void AddClickSoundToAllButtons()
        {
            if (canvas == null) return;

            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].onClick.AddListener(PlayClickSound);
            }
        }

        private void PlayClickSound()
        {
            if (audioManager != null) audioManager.PlaySfx(SfxId.ButtonClick);
        }

        private void OpenSettings()
        {
            if (settingsView != null) settingsView.SyncFromAudio();
            if (settingsScreen != null) settingsScreen.Show();
        }

        private void CloseSettings()
        {
            if (settingsScreen != null) settingsScreen.Hide();
        }

        // ----------------------------------------------------------- Events

        private void OnStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.MainMenu:
                    if (settingsScreen != null) settingsScreen.Hide(true);
                    if (mainMenuScreen != null) mainMenuScreen.Show();
                    if (hudScreen != null) hudScreen.Hide(true);
                    if (pauseScreen != null) pauseScreen.Hide(true);
                    if (gameOverScreen != null) gameOverScreen.Hide(true);
                    SetTouchControlsVisible(false);
                    RefreshMenuTexts();
                    break;

                case GameState.Playing:
                    if (mainMenuScreen != null) mainMenuScreen.Hide();
                    if (hudScreen != null) hudScreen.Show(true);
                    if (pauseScreen != null) pauseScreen.Hide(true);
                    if (gameOverScreen != null) gameOverScreen.Hide(true);
                    if (settingsScreen != null) settingsScreen.Hide(true);
                    if (hudView != null) hudView.InvalidateCache();
                    SetTouchControlsVisible(true);
                    break;

                case GameState.Paused:
                    if (pauseScoreText != null && scoreManager != null)
                    {
                        pauseScoreText.text = "SCORE  " + scoreManager.Score;
                    }
                    if (pauseScreen != null) pauseScreen.Show();
                    if (settingsScreen != null) settingsScreen.Hide(true);
                    SetTouchControlsVisible(false);
                    break;

                case GameState.Dying:
                    // World stops; death animation plays before the Game Over screen.
                    SetTouchControlsVisible(false);
                    break;

                case GameState.GameOver:
                    SetTouchControlsVisible(false);
                    RefreshGameOverTexts();
                    if (gameOverScreen != null) gameOverScreen.Show();
                    break;
            }
        }

        private void OnScoreChanged(int score, int coins, int highScore, float distance)
        {
            _score = score;
            _coins = coins;
            _highScore = highScore;
            _distance = distance;

            // If the game-over panel is already visible, keep it in sync.
            if (gameManager != null && gameManager.State == GameState.GameOver)
            {
                RefreshGameOverTexts();
            }
        }

        private void RefreshMenuTexts()
        {
            if (scoreManager == null) return;
            if (menuHighScoreText != null) menuHighScoreText.text = scoreManager.HighScore.ToString();
            if (menuTotalCoinsText != null) menuTotalCoinsText.text = scoreManager.TotalCoins.ToString();
        }

        private void RefreshGameOverTexts()
        {
            if (scoreManager == null) return;

            if (gameOverScoreText != null) gameOverScoreText.text = scoreManager.Score.ToString();
            if (gameOverCoinsText != null) gameOverCoinsText.text = scoreManager.Coins.ToString();
            if (gameOverBestText != null) gameOverBestText.text = scoreManager.HighScore.ToString();

            if (newBestBadge != null && gameManager != null)
            {
                newBestBadge.SetActive(gameManager.LastRunWasNewBest);
            }
        }

        private void SetTouchControlsVisible(bool visible)
        {
            if (touchControlsRoot == null) return;

            bool allowOnThisPlatform = Application.isMobilePlatform || showTouchControlsInEditor;
            touchControlsRoot.SetActive(visible && allowOnThisPlatform);
        }
    }
}
