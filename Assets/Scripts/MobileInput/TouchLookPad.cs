using UnityEngine;
using UnityEngine.EventSystems;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Dedicated touch-drag zone for rotating the arena camera independently of joystick and action buttons.
    /// </summary>
    public sealed class TouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int activePointerId = int.MinValue;
        private Vector2 accumulatedDelta;
        private bool isEditModeBlocked;

        public void SetEditModeBlocked(bool blocked)
        {
            isEditModeBlocked = blocked;
            if (blocked)
            {
                activePointerId = int.MinValue;
                accumulatedDelta = Vector2.zero;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isEditModeBlocked || activePointerId != int.MinValue)
            {
                return;
            }

            activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isEditModeBlocked || eventData.pointerId != activePointerId)
            {
                return;
            }

            accumulatedDelta += eventData.delta;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            activePointerId = int.MinValue;
        }

        public Vector2 ConsumeDelta()
        {
            var delta = accumulatedDelta;
            accumulatedDelta = Vector2.zero;
            return delta;
        }
    }
}
