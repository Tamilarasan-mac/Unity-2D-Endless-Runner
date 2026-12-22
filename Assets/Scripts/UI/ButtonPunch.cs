using UnityEngine;
using UnityEngine.EventSystems;

namespace EndlessRunner
{
    /// <summary>
    /// Gives UI buttons a springy "punch" when pressed. Runs on unscaled time so
    /// buttons still react while the game is paused. Add this next to a Button.
    /// </summary>
    public sealed class ButtonPunch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("Scale applied while the button is held down.")]
        [SerializeField] private float pressedScale = 0.92f;

        [Tooltip("How quickly the button returns to its normal size.")]
        [SerializeField] private float returnSpeed = 18f;

        private Vector3 _restScale;
        private Vector3 _targetScale;

        private void Awake()
        {
            _restScale = transform.localScale;
            _targetScale = _restScale;
        }

        private void OnDisable()
        {
            // Never leave a button stuck at its pressed scale.
            transform.localScale = _restScale;
            _targetScale = _restScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _targetScale = _restScale * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = _restScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = _restScale;
        }

        private void Update()
        {
            float t = 1f - Mathf.Exp(-returnSpeed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, t);
        }
    }
}
