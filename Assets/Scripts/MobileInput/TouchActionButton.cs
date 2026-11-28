using CyberArena.Core.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Multi-touch action button for Fire, Jump, Crouch, Reload, and Weapon Switch controls.
    /// </summary>
    public sealed class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField]
        private HudControlId controlId;

        private int activePointerId = int.MinValue;
        private bool pressedThisFrame;
        private bool isEditModeBlocked;

        public HudControlId ControlId => controlId;
        public bool IsHeld { get; private set; }

        public void Configure(HudControlId id)
        {
            controlId = id;
        }

        public void SetEditModeBlocked(bool blocked)
        {
            isEditModeBlocked = blocked;
            if (blocked)
            {
                activePointerId = int.MinValue;
                IsHeld = false;
                pressedThisFrame = false;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isEditModeBlocked || activePointerId != int.MinValue)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            IsHeld = true;
            pressedThisFrame = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            activePointerId = int.MinValue;
            IsHeld = false;
        }

        public bool ConsumePressedThisFrame()
        {
            var pressed = pressedThisFrame;
            pressedThisFrame = false;
            return pressed;
        }

        public void ResetTrigger()
        {
            pressedThisFrame = false;
        }
    }
}
