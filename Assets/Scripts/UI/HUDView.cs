using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner
{
    /// <summary>
    /// Updates the text labels on the gameplay HUD. Values are cached so the UI only
    /// rebuilds when a number actually changes, reducing layout work on low-end phones.
    /// </summary>
    public sealed class HUDView : MonoBehaviour
    {
        [Header("Score")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text distanceText;

        [Header("Coins")]
        [SerializeField] private Text coinsText;

        [Header("High Score")]
        [SerializeField] private Text highScoreText;

        private int _lastScore = -1;
        private int _lastCoins = -1;
        private int _lastHighScore = -1;
        private int _lastDistance = -1;

        /// <summary>Refreshes the HUD with the latest run values.</summary>
        public void Refresh(int score, int coins, int highScore, float distance)
        {
            int distanceMeters = Mathf.FloorToInt(distance);

            if (score != _lastScore && scoreText != null)
            {
                _lastScore = score;
                scoreText.text = score.ToString();
            }

            if (coins != _lastCoins && coinsText != null)
            {
                _lastCoins = coins;
                coinsText.text = coins.ToString();
            }

            if (highScore != _lastHighScore && highScoreText != null)
            {
                _lastHighScore = highScore;
                highScoreText.text = highScore.ToString();
            }

            if (distanceMeters != _lastDistance && distanceText != null)
            {
                _lastDistance = distanceMeters;
                distanceText.text = distanceMeters + " m";
            }
        }

        /// <summary>Forces the next Refresh call to rewrite every label (used on restart).</summary>
        public void InvalidateCache()
        {
            _lastScore = -1;
            _lastCoins = -1;
            _lastHighScore = -1;
            _lastDistance = -1;
        }
    }
}
