using UnityEngine;
using UnityEngine.EventSystems;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Multi-touch virtual thumbstick supporting deadzone filtering and handle clamping.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField]
        private RectTransform backgroundRect;

        [SerializeField]
        private RectTransform handleRect;

        [SerializeField]
        private float maxRadius = 90f;

        [SerializeField, Range(0f, 0.45f)]
        private float deadzone = 0.12f;

        private int activePointerId = int.MinValue;
        private bool isEditModeBlocked;

        public Vector2 Value { get; private set; }

        public float Deadzone
        {
            get => deadzone;
            set => deadzone = Mathf.Clamp(value, 0f, 0.45f);
        }

        public void Configure(RectTransform background, RectTransform handle, float radius = 90f)
        {
            backgroundRect = background;
            handleRect = handle;
            maxRadius = Mathf.Max(20f, radius);
        }

        public void SetEditModeBlocked(bool blocked)
        {
            isEditModeBlocked = blocked;
            if (blocked)
            {
                ResetStick();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isEditModeBlocked || activePointerId != int.MinValue)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isEditModeBlocked || eventData.pointerId != activePointerId)
            {
                return;
            }

            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            ResetStick();
        }

        public void ResetStick()
        {
            activePointerId = int.MinValue;
            Value = Vector2.zero;
            if (handleRect != null)
            {
                handleRect.anchoredPosition = Vector2.zero;
            }
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (backgroundRect == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                backgroundRect,
                eventData.position,
                eventData.pressEventCamera,
                out var localPoint))
            {
                return;
            }

            var clamped = Vector2.ClampMagnitude(localPoint, maxRadius);
            if (handleRect != null)
            {
                handleRect.anchoredPosition = clamped;
            }

            var normalized = maxRadius > 0.001f ? clamped / maxRadius : Vector2.zero;
            var magnitude = normalized.magnitude;
            if (magnitude <= deadzone)
            {
                Value = Vector2.zero;
                return;
            }

            var rescaled = (magnitude - deadzone) / Mathf.Max(0.001f, 1f - deadzone);
            Value = normalized.normalized * Mathf.Clamp01(rescaled);
        }
    }
}
