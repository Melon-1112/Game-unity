using CyberArena.Core.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Binds an on-screen HUD control to a <see cref="HudControlId"/> and enables drag-to-reposition
    /// when HUD layout editing mode is active.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class HudLayoutElement : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        [SerializeField]
        private HudControlId controlId;

        private RectTransform rectTransform;
        private RectTransform parentRect;
        private CanvasGroup canvasGroup;
        private bool isEditMode;

        public HudControlId ControlId => controlId;

        public void Initialize(HudControlId id)
        {
            controlId = id;
            EnsureComponents();
        }

        public void SetEditMode(bool enabled)
        {
            isEditMode = enabled;
        }

        public void ApplyLayout(in HudElementLayout layout)
        {
            EnsureComponents();
            if (parentRect == null)
            {
                return;
            }

            var parentSize = parentRect.rect.size;
            if (parentSize.x <= 0f || parentSize.y <= 0f)
            {
                return;
            }

            var clampedAnchor = new Vector2(
                Mathf.Clamp(layout.NormalizedAnchorPosition.x, 0.05f, 0.95f),
                Mathf.Clamp(layout.NormalizedAnchorPosition.y, 0.08f, 0.92f));

            rectTransform.anchorMin = clampedAnchor;
            rectTransform.anchorMax = clampedAnchor;
            rectTransform.anchoredPosition = Vector2.zero;

            var scale = Mathf.Clamp(layout.Scale <= 0f ? 1f : layout.Scale, 0.6f, 1.6f);
            rectTransform.localScale = new Vector3(scale, scale, 1f);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Clamp(layout.Opacity <= 0f ? 0.85f : layout.Opacity, 0.25f, 1f);
            }
        }

        public HudElementLayout CaptureLayout()
        {
            EnsureComponents();
            return new HudElementLayout
            {
                ControlId = controlId,
                NormalizedAnchorPosition = rectTransform != null ? rectTransform.anchorMin : new Vector2(0.5f, 0.5f),
                Scale = rectTransform != null ? rectTransform.localScale.x : 1f,
                Opacity = canvasGroup != null ? canvasGroup.alpha : 0.85f
            };
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!isEditMode)
            {
                return;
            }

            EnsureComponents();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isEditMode || rectTransform == null || parentRect == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                eventData.position,
                eventData.pressEventCamera,
                out var localPos))
            {
                return;
            }

            var rect = parentRect.rect;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            var normX = Mathf.Clamp((localPos.x - rect.xMin) / rect.width, 0.05f, 0.95f);
            var normY = Mathf.Clamp((localPos.y - rect.yMin) / rect.height, 0.08f, 0.92f);
            var anchor = new Vector2(normX, normY);
            rectTransform.anchorMin = anchor;
            rectTransform.anchorMax = anchor;
            rectTransform.anchoredPosition = Vector2.zero;
        }

        private void EnsureComponents()
        {
            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }

            if (parentRect == null && rectTransform != null)
            {
                parentRect = rectTransform.parent as RectTransform;
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }
        }
    }
}
