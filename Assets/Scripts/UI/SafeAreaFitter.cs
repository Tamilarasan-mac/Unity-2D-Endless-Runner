using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Keeps UI inside the visible area of phones with notches or rounded corners.
    /// Place this on a full-screen RectTransform under the Canvas; it shrinks the
    /// anchors to Screen.safeArea automatically (no effect on desktop).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            // Re-apply when the safe area or screen size changes (rotation, split screen...).
            if (Screen.safeArea == _lastSafeArea &&
                Screen.width == _lastScreenSize.x &&
                Screen.height == _lastScreenSize.y)
            {
                return;
            }

            Apply();
        }

        private void Apply()
        {
            Rect safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
