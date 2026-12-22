using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Owns the run's numbers: score, coins, distance and the persistent high score.
    /// Score = distance * pointsPerMetre + coins * pointsPerCoin.
    /// Saves to PlayerPrefs only at the end of a run (not every frame).
    /// </summary>
    public sealed class ScoreManager : MonoBehaviour
    {
        [Header("Scoring")]
        [Tooltip("Points awarded for every metre travelled.")]
        [SerializeField] private float pointsPerMetre = 5f;

        [Tooltip("Bonus points awarded for every coin collected.")]
        [SerializeField] private int pointsPerCoin = 25;

        private int _score;
        private int _coins;
        private int _highScore;
        private int _totalCoins;
        private float _distance;
        private bool _lastRunWasNewBest;

        /// <summary>Raised whenever score, coins, high score or distance changes.</summary>
        public event Action<int, int, int, float> Changed;

        /// <summary>Current run score.</summary>
        public int Score => _score;

        /// <summary>Coins collected during the current run.</summary>
        public int Coins => _coins;

        /// <summary>Best score ever achieved (loaded from PlayerPrefs).</summary>
        public int HighScore => _highScore;

        /// <summary>Total coins collected across all runs (persisted).</summary>
        public int TotalCoins => _totalCoins;

        /// <summary>Distance travelled in the current run, in metres.</summary>
        public float Distance => _distance;

        /// <summary>True when the last committed run beat the previous best.</summary>
        public bool LastRunWasNewBest => _lastRunWasNewBest;

        private void Awake()
        {
            LoadPersistentData();
        }

        private void LoadPersistentData()
        {
            _highScore = PlayerPrefs.GetInt(PlayerPrefsKeys.HighScore, 0);
            _totalCoins = PlayerPrefs.GetInt(PlayerPrefsKeys.TotalCoins, 0);
        }

        /// <summary>Advances distance and recomputes the score. Called by GameManager while playing.</summary>
        public void Tick(float deltaTime, float speed)
        {
            _distance += speed * deltaTime;
            _score = Mathf.FloorToInt(_distance * pointsPerMetre) + _coins * pointsPerCoin;
            Changed?.Invoke(_score, _coins, _highScore, _distance);
        }

        /// <summary>Adds coins to the current run and immediately updates the score.</summary>
        public void AddCoin(int amount = 1)
        {
            if (amount <= 0) return;

            _coins += amount;
            _score = Mathf.FloorToInt(_distance * pointsPerMetre) + _coins * pointsPerCoin;
            Changed?.Invoke(_score, _coins, _highScore, _distance);
        }

        /// <summary>
        /// Compares the finished run with the saved high score and persists everything.
        /// Returns true when a new record was set.
        /// </summary>
        public bool CommitRun()
        {
            _lastRunWasNewBest = _score > _highScore;

            if (_lastRunWasNewBest)
            {
                _highScore = _score;
                PlayerPrefs.SetInt(PlayerPrefsKeys.HighScore, _highScore);
            }

            _totalCoins += _coins;
            PlayerPrefs.SetInt(PlayerPrefsKeys.TotalCoins, _totalCoins);
            PlayerPrefs.Save();

            Changed?.Invoke(_score, _coins, _highScore, _distance);
            return _lastRunWasNewBest;
        }

        /// <summary>Clears run-specific values for a new attempt (keeps high score and total coins).</summary>
        public void ResetRun()
        {
            _score = 0;
            _coins = 0;
            _distance = 0f;
            _lastRunWasNewBest = false;
            Changed?.Invoke(_score, _coins, _highScore, _distance);
        }

        /// <summary>Wipes saved progress. Useful for a "reset data" menu button or tests.</summary>
        public void ResetPersistentData()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.HighScore);
            PlayerPrefs.DeleteKey(PlayerPrefsKeys.TotalCoins);
            _highScore = 0;
            _totalCoins = 0;
            PlayerPrefs.Save();
            Changed?.Invoke(_score, _coins, _highScore, _distance);
        }
    }
}
