using System.Collections;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Simple show/hide animation for a UI screen using a CanvasGroup fade and an
    /// optional scale "pop". Coroutines run on unscaled time so menus still animate
    /// while the game is paused (Time.timeScale = 0).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIScreen : MonoBehaviour
    {
        [Header("Animation")]
        [Tooltip("CanvasGroup used for fading and blocking input. Found automatically if empty.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("Transform that is scaled during the pop animation (usually the inner panel).")]
        [SerializeField] private RectTransform scaleTarget;

        [Tooltip("Scale applied during the pop animation.")]
        [SerializeField] private float popScale = 0.92f;

        [Tooltip("Duration of the fade/scale in seconds.")]
        [SerializeField] private float duration = 0.18f;

        private Coroutine _animation;
        private bool _isVisible;

        /// <summary>True while the screen is shown or appearing.</summary>
        public bool IsVisible => _isVisible;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (scaleTarget == null) scaleTarget = transform as RectTransform;

            // Sync with the authored starting state: the setup tool leaves the
            // Main Menu visible (alpha 1) and the other screens hidden (alpha 0).
            _isVisible = canvasGroup.alpha > 0.5f;
            canvasGroup.alpha = _isVisible ? 1f : 0f;
            canvasGroup.blocksRaycasts = _isVisible;
            canvasGroup.interactable = _isVisible;
            if (scaleTarget != null) scaleTarget.localScale = Vector3.one;
        }

        /// <summary>Shows the screen. Pass instant = true to skip the animation.</summary>
        public void Show(bool instant = false)
        {
            StopAnimation();
            _isVisible = true;
            gameObject.SetActive(true);

            if (instant || duration <= 0f)
            {
                Apply(1f, 1f);
                return;
            }

            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
            _animation = StartCoroutine(Animate(1f, 1f));
        }

        /// <summary>Hides the screen. Pass instant = true to skip the animation.</summary>
        public void Hide(bool instant = false)
        {
            StopAnimation();
            _isVisible = false;

            if (instant || duration <= 0f || !gameObject.activeInHierarchy)
            {
                Apply(0f, popScale);
                gameObject.SetActive(false);
                return;
            }

            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            _animation = StartCoroutine(Animate(0f, popScale, true));
        }

        private IEnumerator Animate(float targetAlpha, float targetScale, bool deactivateWhenDone = false)
        {
            float startAlpha = canvasGroup.alpha;
            float startScale = scaleTarget != null ? scaleTarget.localScale.x : 1f;
            float elapsed = 0f;

            // Blocks input immediately while appearing? Only after a frame is fine.
            canvasGroup.blocksRaycasts = !deactivateWhenDone;
            canvasGroup.interactable = !deactivateWhenDone;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease-out cubic feels responsive and snappy.
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, eased);
                if (scaleTarget != null)
                {
                    float scale = Mathf.Lerp(startScale, targetScale, eased);
                    scaleTarget.localScale = new Vector3(scale, scale, 1f);
                }

                yield return null;
            }

            Apply(targetAlpha, targetScale);
            _animation = null;

            if (deactivateWhenDone)
            {
                gameObject.SetActive(false);
            }
        }

        private void Apply(float alpha, float scale)
        {
            canvasGroup.alpha = alpha;
            canvasGroup.blocksRaycasts = alpha > 0.5f;
            canvasGroup.interactable = alpha > 0.5f;

            if (scaleTarget != null)
            {
                scaleTarget.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void StopAnimation()
        {
            if (_animation == null) return;
            StopCoroutine(_animation);
            _animation = null;
        }
    }
}
