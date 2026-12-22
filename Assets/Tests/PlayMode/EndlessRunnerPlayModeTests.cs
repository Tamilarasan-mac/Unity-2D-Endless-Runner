using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EndlessRunner.Tests
{
    /// <summary>
    /// Play Mode tests for the Endless Runner 2D game. Each test loads the real
    /// MainScene (which is in Build Settings) and drives the game through its public
    /// API, so the tests double as an end-to-end check of the scene wiring.
    /// </summary>
    public sealed class EndlessRunnerPlayModeTests
    {
        private const string SceneName = "MainScene";

        private GameManager _gameManager;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            ClearSavedProgress();

            SceneManager.LoadScene(SceneName, LoadSceneMode.Single);

            // One frame for Awake/OnEnable, a second so Start, GrabSound and the
            // first UI state transition have all run.
            yield return null;
            yield return null;

            _gameManager = GameManager.Instance;
            Assert.IsNotNull(_gameManager, "GameManager should exist after loading MainScene.");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            ClearSavedProgress();
            yield return null;
        }

        private static void ClearSavedProgress()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.HighScore);
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.TotalCoins);
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.MasterVolume);
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.MusicVolume);
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.SfxVolume);
            PlayerPrefs.Save();
        }

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            return field.GetValue(target) as T;
        }

        // --------------------------------------------------------------- Tests

        [UnityTest]
        public IEnumerator MainMenu_IsTheInitialState_WithMenuMusic()
        {
            Assert.AreEqual(GameState.MainMenu, _gameManager.State);
            Assert.IsFalse(_gameManager.IsPlaying);
            Assert.AreEqual(MusicTrack.Menu, AudioManager.Instance.CurrentTrack);

            // The main menu canvas is visible; the gameplay HUD starts hidden (inactive).
            Assert.IsNotNull(GameObject.Find("MainMenuScreen"), "Main Menu screen should be visible at startup.");
            Assert.IsNull(GameObject.Find("HUDScreen"), "HUD should be hidden on the Main Menu.");
            Assert.IsNull(GameObject.Find("GameOverScreen"), "Game Over screen should be hidden on the Main Menu.");

            yield return null;
        }

        [UnityTest]
        public IEnumerator StartGame_ShowsHud_PlaysGameplayMusic_AndIncreasesScore()
        {
            _gameManager.StartGame();
            yield return null;

            Assert.AreEqual(GameState.Playing, _gameManager.State);
            Assert.IsTrue(_gameManager.IsPlaying);
            Assert.AreEqual(MusicTrack.Gameplay, AudioManager.Instance.CurrentTrack);
            Assert.IsNotNull(GameObject.Find("HUDScreen"), "HUD should be active while playing.");

            float startDistance = _gameManager.Score.Distance;
            yield return new WaitForSeconds(0.3f);

            Assert.Greater(_gameManager.Score.Distance, startDistance + 0.5f, "Distance should increase while playing.");
            Assert.Greater(_gameManager.Score.Score, 0, "Score should increase with distance.");
            Assert.Greater(_gameManager.CurrentSpeed, 0f);

            // The HUD score label should have been refreshed by UIManager.
            GameObject scoreLabelGo = GameObject.Find("Score");
            Assert.IsNotNull(scoreLabelGo, "HUD score label not found.");
            Text scoreLabel = scoreLabelGo.GetComponent<Text>();
            Assert.IsNotNull(scoreLabel);
            int hudScore;
            Assert.IsTrue(int.TryParse(scoreLabel.text, out hudScore) && hudScore > 0,
                $"HUD score label should show a positive score (found '{scoreLabel.text}').");

            // The fading Main Menu should now be deactivated after its hide animation.
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.IsNull(GameObject.Find("MainMenuScreen"), "Main Menu should be hidden once the run starts.");
        }

        [UnityTest]
        public IEnumerator JumpAndDoubleJump_LiftThePlayer()
        {
            _gameManager.StartGame();
            yield return new WaitForSeconds(0.15f);

            PlayerController player = _gameManager.Player;
            Assert.IsNotNull(player);
            Assert.IsFalse(player.IsDead);
            Assert.IsTrue(player.IsGrounded, "Player should be standing on the ground before jumping.");

            float groundY = player.transform.position.y;

            InputService.Instance.RequestJump();
            yield return new WaitForSeconds(0.12f);

            float afterFirstJump = player.transform.position.y;
            Assert.Greater(afterFirstJump, groundY + 0.2f, "First jump should lift the player off the ground.");
            Assert.IsFalse(player.IsGrounded, "Player should be airborne during a jump.");

            InputService.Instance.RequestJump();
            yield return new WaitForSeconds(0.1f);

            Assert.Greater(player.transform.position.y, afterFirstJump, "Double jump should push the player higher.");

            // Let the player land again.
            yield return new WaitForSeconds(1.0f);
            Assert.IsTrue(player.IsGrounded, "Player should land back on the ground.");
            Assert.IsFalse(player.IsDead, "Player should survive normal jumps.");
        }

        [UnityTest]
        public IEnumerator CollectingCoin_AwardsCoinsAndScore_AndRecyclesTheCoin()
        {
            _gameManager.StartGame();
            yield return null;

            GameObject poolGo = GameObject.Find("CoinPool");
            Assert.IsNotNull(poolGo, "CoinPool should be active in the scene.");
            ObjectPool coinPool = poolGo.GetComponent<ObjectPool>();
            Assert.IsNotNull(coinPool);

            int activeBefore = coinPool.ActiveCount;
            int coinsBefore = _gameManager.Score.Coins;
            int scoreBefore = _gameManager.Score.Score;

            Vector3 pickupPoint = _gameManager.Player.transform.position + new Vector3(0f, 0.55f, 0f);
            PooledObject coin = coinPool.Get(pickupPoint);
            Assert.IsNotNull(coin);
            Assert.AreEqual(activeBefore + 1, coinPool.ActiveCount);

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(coinsBefore + 1, _gameManager.Score.Coins, "Touching a coin should add one coin.");
            Assert.GreaterOrEqual(_gameManager.Score.Score, scoreBefore + 25, "Each coin adds 25 points.");
            Assert.AreEqual(activeBefore, coinPool.ActiveCount, "Collected coin should be returned to the pool.");
        }

        [UnityTest]
        public IEnumerator HittingObstacle_EndsRun_ShowsGameOver_CommitsHighScore_AndRestartResets()
        {
            _gameManager.StartGame();
            yield return new WaitForSeconds(0.2f);

            Assert.Greater(_gameManager.Score.Score, 0, "Score should have accumulated before the collision.");
            Assert.IsTrue(_gameManager.ObstacleSpawner != null, "ObstacleSpawner reference is missing.");

            PooledObject spike = _gameManager.ObstacleSpawner.SpawnObstacleAt(
                (int)ObstacleType.Spike, _gameManager.Player.transform.position.x);
            Assert.IsNotNull(spike, "Spike should spawn from its pool.");

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(_gameManager.Player.IsDead, "Hitting a spike should kill the player.");
            Assert.AreEqual(GameState.Dying, _gameManager.State);

            int finalScore = _gameManager.Score.Score;
            Assert.Greater(finalScore, 0);

            // Wait for the death delay + Game Over screen.
            yield return new WaitForSeconds(1.3f);

            Assert.AreEqual(GameState.GameOver, _gameManager.State);
            Assert.AreEqual(finalScore, _gameManager.Score.HighScore, "Finished run score should become the high score.");
            Assert.IsTrue(_gameManager.LastRunWasNewBest, "First finished run should be flagged as a new best.");
            Assert.AreEqual(finalScore, PlayerPrefs.GetInt(PlayerPrefsKeys.HighScore, 0), "High score should be saved in PlayerPrefs.");
            Assert.IsNotNull(GameObject.Find("GameOverScreen"), "Game Over screen should be visible.");
            Assert.IsNotNull(GameObject.Find("NewBestBadge"), "New best badge should be visible for a record run.");

            // Restart: same scene, everything reset, high score kept.
            _gameManager.RestartGame();

            Assert.AreEqual(GameState.Playing, _gameManager.State);
            Assert.IsFalse(_gameManager.Player.IsDead, "Restart should revive the player.");
            Assert.AreEqual(0, _gameManager.Score.Coins);
            Assert.AreEqual(0, _gameManager.Score.Score);
            Assert.AreEqual(0f, _gameManager.Score.Distance, 1e-3f);
            Assert.AreEqual(finalScore, _gameManager.Score.HighScore, "High score must survive a restart.");

            yield return new WaitForSeconds(0.15f);

            Assert.AreEqual(GameState.Playing, _gameManager.State);
            Assert.IsFalse(_gameManager.Player.IsDead);
            Assert.Greater(_gameManager.Score.Distance, 0f, "The new run should be running.");
            Assert.AreEqual(finalScore, PlayerPrefs.GetInt(PlayerPrefsKeys.HighScore, 0));
        }

        [UnityTest]
        public IEnumerator InputServicePauseResume_FreezesAndUnfreezesTheRun()
        {
            _gameManager.StartGame();
            yield return new WaitForSeconds(0.1f);

            InputService.Instance.RequestPause();

            Assert.AreEqual(GameState.Paused, _gameManager.State);
            Assert.AreEqual(0f, Time.timeScale, "Pausing should stop time.");

            yield return null;
            Assert.IsNotNull(GameObject.Find("PauseScreen"), "Pause screen should be visible when paused.");

            float frozenDistance = _gameManager.Score.Distance;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreEqual(frozenDistance, _gameManager.Score.Distance, 0.0001f, "Distance must not change while paused.");

            InputService.Instance.RequestPause();

            Assert.AreEqual(GameState.Playing, _gameManager.State);
            Assert.AreEqual(1f, Time.timeScale, "Resuming should restore time.");

            // Give the pause screen's hide animation time to finish.
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.IsNull(GameObject.Find("PauseScreen"), "Pause screen should hide after resuming.");

            float resumedDistance = _gameManager.Score.Distance;
            yield return new WaitForSeconds(0.15f);
            Assert.Greater(_gameManager.Score.Distance, resumedDistance, "The run should continue after resuming.");

            // Clean up: return to the Main Menu like the Pause menu button does.
            _gameManager.PauseGame();
            _gameManager.ReturnToMainMenu();
            Assert.AreEqual(GameState.MainMenu, _gameManager.State);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Settings_AudioSourceVolumesFollowMasterMusicAndSfx()
        {
            AudioManager audio = AudioManager.Instance;
            Assert.IsNotNull(audio);

            audio.SetMasterVolume(0.5f);
            audio.SetMusicVolume(0.6f);
            audio.SetSfxVolume(0.8f);

            Assert.AreEqual(0.5f, audio.MasterVolume, 1e-4f);
            Assert.AreEqual(0.6f, audio.MusicVolume, 1e-4f);
            Assert.AreEqual(0.8f, audio.SfxVolume, 1e-4f);
            Assert.AreEqual(0.5f, PlayerPrefs.GetFloat(PlayerPrefsKeys.MasterVolume, -1f), 1e-4f, "Master volume should be saved.");
            Assert.AreEqual(0.6f, PlayerPrefs.GetFloat(PlayerPrefsKeys.MusicVolume, -1f), 1e-4f, "Music volume should be saved.");
            Assert.AreEqual(0.8f, PlayerPrefs.GetFloat(PlayerPrefsKeys.SfxVolume, -1f), 1e-4f, "SFX volume should be saved.");

            // Music is faded in by the cross-fade, so wait for it to reach full fade.
            yield return new WaitForSecondsRealtime(0.6f);

            AudioSource musicSource = GetPrivateField<AudioSource>(audio, "musicSource");
            AudioSource sfxSource = GetPrivateField<AudioSource>(audio, "sfxSource");
            Assert.IsNotNull(musicSource);
            Assert.IsNotNull(sfxSource);
            Assert.AreEqual(0.5f * 0.6f, musicSource.volume, 0.02f, "Music volume should be master x music.");
            Assert.AreEqual(0.5f * 0.8f, sfxSource.volume, 1e-4f, "SFX volume should be master x SFX.");

            // The Settings panel sliders should reflect the saved values when bound.
            UIManager ui = Object.FindAnyObjectByType<UIManager>();
            Assert.IsNotNull(ui);
            SettingsView view = GetPrivateField<SettingsView>(ui, "settingsView");
            Assert.IsNotNull(view);
            Slider masterSlider = GetPrivateField<Slider>(view, "masterSlider");
            Slider musicSlider = GetPrivateField<Slider>(view, "musicSlider");
            Slider sfxSlider = GetPrivateField<Slider>(view, "sfxSlider");
            Assert.IsNotNull(masterSlider);
            Assert.IsNotNull(musicSlider);
            Assert.IsNotNull(sfxSlider);
            view.SyncFromAudio();
            Assert.AreEqual(0.5f, masterSlider.value, 1e-4f);
            Assert.AreEqual(0.6f, musicSlider.value, 1e-4f);
            Assert.AreEqual(0.8f, sfxSlider.value, 1e-4f);
        }

        [UnityTest]
        public IEnumerator ObjectPool_ReturnsAndReusesTheSameInstance()
        {
            GameObject poolGo = GameObject.Find("CoinPool");
            Assert.IsNotNull(poolGo);
            ObjectPool pool = poolGo.GetComponent<ObjectPool>();
            Assert.IsNotNull(pool);

            int inactiveBefore = pool.InactiveCount;
            Assert.Greater(inactiveBefore, 0, "CoinPool should be prewarmed.");

            PooledObject first = pool.Get(new Vector3(60f, 5f, 0f));
            Assert.IsNotNull(first);
            Assert.AreEqual(inactiveBefore - 1, pool.InactiveCount);

            first.Despawn();
            Assert.AreEqual(inactiveBefore, pool.InactiveCount, "Despawned coin should return to the pool.");

            PooledObject second = pool.Get(new Vector3(70f, 5f, 0f));
            Assert.AreSame(first, second, "Pool should hand back the same reused instance.");
            Assert.AreEqual(70f, second.transform.position.x, 0.001f);

            second.Despawn();
            Assert.AreEqual(inactiveBefore, pool.InactiveCount);

            yield return null;
        }

        [UnityTest]
        public IEnumerator Difficulty_RampsLinearlyWithDistance()
        {
            // Stay in the Main Menu so GameManager.Update does not overwrite Tick().
            Assert.AreEqual(GameState.MainMenu, _gameManager.State);

            DifficultyManager difficulty = _gameManager.Difficulty;
            Assert.IsNotNull(difficulty);

            Assert.AreEqual(0f, difficulty.NormalizedDifficulty, 1e-4f);
            Assert.AreEqual(6f, difficulty.CurrentSpeed, 1e-3f);
            Assert.AreEqual(2.2f, difficulty.CurrentSpawnInterval, 1e-3f);

            // Half-way through the 1400 m ramp.
            difficulty.Tick(700f);
            Assert.AreEqual(0.5f, difficulty.NormalizedDifficulty, 1e-3f);
            Assert.AreEqual(10f, difficulty.CurrentSpeed, 1e-3f, "Speed should be halfway between 6 and 14.");
            Assert.AreEqual(Mathf.Lerp(2.2f, 0.95f, 0.5f), difficulty.CurrentSpawnInterval, 1e-3f);

            // Past the end of the ramp: values clamp to maximum difficulty.
            difficulty.Tick(5000f);
            Assert.AreEqual(1f, difficulty.NormalizedDifficulty, 1e-4f);
            Assert.AreEqual(14f, difficulty.CurrentSpeed, 1e-3f);
            Assert.AreEqual(0.95f, difficulty.CurrentSpawnInterval, 1e-3f);

            difficulty.ResetRun();
            Assert.AreEqual(0f, difficulty.NormalizedDifficulty, 1e-4f);
            Assert.AreEqual(6f, difficulty.CurrentSpeed, 1e-3f);

            yield return null;
        }
    }
}
