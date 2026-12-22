using System.Collections;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>The high-level states of the game.</summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Dying,      // Player was hit; death animation plays before the Game Over screen.
        GameOver
    }

    /// <summary>
    /// Central coordinator of the game. It owns the state machine and connects the
    /// score, difficulty, spawners, player, camera, audio and UI. Other systems never
    /// talk to each other directly, which keeps the project modular and easy to test.
    ///
    /// Execution order -100 makes sure Instance exists before UI and other scripts Awake.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : Singleton<GameManager>
    {
        [Header("Core Systems")]
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private ParticleFXManager particleFXManager;

        [Header("Scene References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private GroundScroller groundScroller;
        [SerializeField] private ParallaxLayer[] parallaxLayers;
        [SerializeField] private ObstacleSpawner obstacleSpawner;
        [SerializeField] private CoinSpawner coinSpawner;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private CameraShake cameraShake;

        [Header("Tuning")]
        [Tooltip("Target frame rate for mobile (30 or 60 are sensible values).")]
        [SerializeField] private int targetFrameRate = 60;

        [Tooltip("Seconds between the fatal collision and the Game Over screen.")]
        [SerializeField] private float gameOverDelay = 1f;

        [Tooltip("Camera shake intensity when the player dies.")]
        [Range(0f, 1f)]
        [SerializeField] private float deathShakeTrauma = 0.7f;

        /// <summary>Current state of the game.</summary>
        public GameState State { get; private set; } = GameState.MainMenu;

        /// <summary>True only while the player is actively running.</summary>
        public bool IsPlaying => State == GameState.Playing;

        /// <summary>Current world scroll speed in units per second.</summary>
        public float CurrentSpeed => difficultyManager != null ? difficultyManager.CurrentSpeed : 0f;

        /// <summary>True when the last finished run set a new high score.</summary>
        public bool LastRunWasNewBest { get; private set; }

        // Read-only accessors used by UI and tests.
        public ScoreManager Score => scoreManager;
        public DifficultyManager Difficulty => difficultyManager;
        public PlayerController Player => player;
        public ObstacleSpawner ObstacleSpawner => obstacleSpawner;
        public CoinSpawner CoinSpawner => coinSpawner;
        public CameraShake CameraShake => cameraShake;

        /// <summary>Raised every time the game state changes.</summary>
        public event System.Action<GameState> StateChanged;

        private Coroutine _gameOverRoutine;

        protected override void OnSingletonAwake()
        {
            // Apply collision rules and performance settings once at startup.
            PhysicsSetup.Apply();
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            if (InputService.Instance != null)
            {
                InputService.Instance.PauseRequested += OnPauseRequested;
            }

            // Prepare a clean run and show the main menu.
            ResetRun();
            EnterMainMenu();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (InputService.Instance != null)
            {
                InputService.Instance.PauseRequested -= OnPauseRequested;
            }
        }

        private void Update()
        {
            if (State != GameState.Playing) return;

            // Difficulty is driven by distance; score ticks with the current speed.
            difficultyManager.Tick(scoreManager.Distance);
            scoreManager.Tick(Time.deltaTime, difficultyManager.CurrentSpeed);
        }

        // ------------------------------------------------------------ Transitions

        /// <summary>Starts a brand-new run (Main Menu -> Playing).</summary>
        public void StartGame()
        {
            if (State == GameState.Playing) return;

            ResetRun();
            SetState(GameState.Playing);
            if (audioManager != null) audioManager.PlayMusic(MusicTrack.Gameplay);
        }

        /// <summary>Pauses the game. Time is frozen with Time.timeScale = 0.</summary>
        public void PauseGame()
        {
            if (State != GameState.Playing) return;

            Time.timeScale = 0f;
            SetState(GameState.Paused);
            if (audioManager != null) audioManager.SetMusicPaused(true);
        }

        /// <summary>Resumes from the pause menu.</summary>
        public void ResumeGame()
        {
            if (State != GameState.Paused) return;

            Time.timeScale = 1f;
            SetState(GameState.Playing);
            if (audioManager != null) audioManager.SetMusicPaused(false);
        }

        /// <summary>Restarts from Game Over or Pause without reloading the scene.</summary>
        public void RestartGame()
        {
            Time.timeScale = 1f;
            StopGameOverRoutine();

            if (audioManager != null)
            {
                audioManager.SetMusicPaused(false);
            }

            ResetRun();
            SetState(GameState.Playing);

            if (audioManager != null) audioManager.PlayMusic(MusicTrack.Gameplay);
        }

        /// <summary>Cancels the current run and returns to the main menu.</summary>
        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            StopGameOverRoutine();
            ResetRun();
            EnterMainMenu();
        }

        private void EnterMainMenu()
        {
            SetState(GameState.MainMenu);
            if (audioManager != null)
            {
                audioManager.SetMusicPaused(false);
                audioManager.PlayMusic(MusicTrack.Menu);
            }
        }

        // --------------------------------------------------------------- Gameplay

        /// <summary>Adds coins to the current run (called by Coin pickups).</summary>
        public void AddCoins(int amount)
        {
            if (scoreManager != null) scoreManager.AddCoin(amount);
        }

        /// <summary>Called by the player when an obstacle is hit.</summary>
        public void HandlePlayerDeath(PlayerController deadPlayer)
        {
            if (State != GameState.Playing) return;

            SetState(GameState.Dying);

            // Persist the score immediately so progress is not lost if the app closes.
            LastRunWasNewBest = scoreManager != null && scoreManager.CommitRun();

            if (cameraShake != null) cameraShake.AddTrauma(deathShakeTrauma);

            if (particleFXManager != null && deadPlayer != null)
            {
                particleFXManager.PlayDeathBurst(deadPlayer.transform.position + Vector3.up * 0.5f);
            }

            if (audioManager != null) audioManager.PlaySfx(SfxId.Hit);

            _gameOverRoutine = StartCoroutine(GameOverSequence());
        }

        private IEnumerator GameOverSequence()
        {
            // Let the death animation and camera shake play out.
            yield return new WaitForSeconds(gameOverDelay);

            if (State != GameState.Dying)
            {
                _gameOverRoutine = null;
                yield break;
            }

            if (audioManager != null) audioManager.PlaySfx(SfxId.GameOver);

            if (LastRunWasNewBest && particleFXManager != null && player != null)
            {
                particleFXManager.PlayConfetti(player.transform.position + Vector3.up * 2.5f);
            }

            _gameOverRoutine = null;
            SetState(GameState.GameOver);
        }

        private void OnPauseRequested()
        {
            if (State == GameState.Playing) PauseGame();
            else if (State == GameState.Paused) ResumeGame();
        }

        private void OnApplicationPause(bool paused)
        {
            // Mobile: automatically pause when the app goes to the background.
            if (paused && State == GameState.Playing)
            {
                PauseGame();
            }
        }

        // ----------------------------------------------------------------- Reset

        /// <summary>Resets every gameplay system to its starting condition.</summary>
        private void ResetRun()
        {
            Time.timeScale = 1f;

            if (audioManager != null) audioManager.SetMusicPaused(false);

            if (player != null) player.ResetPlayer();
            if (groundScroller != null) groundScroller.ResetGround();

            if (parallaxLayers != null)
            {
                for (int i = 0; i < parallaxLayers.Length; i++)
                {
                    if (parallaxLayers[i] != null) parallaxLayers[i].ResetLayer();
                }
            }

            if (obstacleSpawner != null) obstacleSpawner.ResetSpawner();
            if (coinSpawner != null) coinSpawner.ResetSpawner();
            if (cameraFollow != null) cameraFollow.SnapToTarget();
            if (cameraShake != null) cameraShake.ResetShake();

            LastRunWasNewBest = false;

            if (difficultyManager != null) difficultyManager.ResetRun();
            if (scoreManager != null) scoreManager.ResetRun();
        }

        private void SetState(GameState state)
        {
            State = state;

            if (player != null)
            {
                player.SetRunning(state == GameState.Playing);
            }

            StateChanged?.Invoke(state);
        }

        private void StopGameOverRoutine()
        {
            if (_gameOverRoutine == null) return;
            StopCoroutine(_gameOverRoutine);
            _gameOverRoutine = null;
        }
    }
}
