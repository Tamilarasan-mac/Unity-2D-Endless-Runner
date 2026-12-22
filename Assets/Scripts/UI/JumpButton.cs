using UnityEngine;
using UnityEngine.EventSystems;

namespace EndlessRunner
{
    /// <summary>
    /// On-screen Jump button for touch devices. Using OnPointerDown (instead of
    /// Button.onClick) makes the jump register the instant the finger touches the
    /// button, which feels much better in a runner.
    /// </summary>
    public sealed class JumpButton : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            if (InputService.Instance != null)
            {
                InputService.Instance.RequestJump();
            }
        }
    }
}
