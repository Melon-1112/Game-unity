using CyberArena.Core.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Programmatically constructs the landscape mobile touchscreen HUD (Virtual Joystick,
    /// Camera Touch Look Zone, and Fire/Jump/Crouch/Reload/WeaponSwitch buttons) so the
    /// boot scene runs immediately on Android devices.
    /// </summary>
    public static class MobileHudBuilder
    {
        public static MobileInputController BuildHud(Transform parentRoot)
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("CyberArenaMobileHudCanvas");
            if (parentRoot != null)
            {
                canvasGo.transform.SetParent(parentRoot, false);
            }

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var safeAreaGo = CreateUiObject("SafeAreaRoot", canvasGo.transform);
            var safeRect = safeAreaGo.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeAreaGo.AddComponent<SafeAreaFitter>();

            var lookPad = CreateLookPad(safeRect);
            var layoutManager = new HudLayoutManager();

            var joystick = CreateVirtualJoystick(safeRect, layoutManager);
            var fireButton = CreateActionButton(safeRect, layoutManager, HudControlId.FireButton, "FIRE", new Vector2(150f, 150f), new Color(0.85f, 0.25f, 0.22f, 0.80f));
            var jumpButton = CreateActionButton(safeRect, layoutManager, HudControlId.JumpButton, "JUMP", new Vector2(110f, 110f), new Color(0.18f, 0.58f, 0.85f, 0.80f));
            var crouchButton = CreateActionButton(safeRect, layoutManager, HudControlId.CrouchButton, "CROUCH", new Vector2(105f, 105f), new Color(0.25f, 0.65f, 0.50f, 0.80f));
            var reloadButton = CreateActionButton(safeRect, layoutManager, HudControlId.ReloadButton, "RELOAD", new Vector2(105f, 105f), new Color(0.80f, 0.58f, 0.18f, 0.80f));
            var switchButton = CreateActionButton(safeRect, layoutManager, HudControlId.WeaponSwitchButton, "SWAP", new Vector2(105f, 105f), new Color(0.55f, 0.35f, 0.82f, 0.80f));

            CreateCrosshair(safeRect);

            var controller = canvasGo.AddComponent<MobileInputController>();
            controller.Initialize(
                joystick,
                lookPad,
                fireButton,
                jumpButton,
                crouchButton,
                reloadButton,
                switchButton,
                layoutManager,
                new SensitivitySettingsStore());

            return controller;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        private static TouchLookPad CreateLookPad(RectTransform parent)
        {
            var padGo = CreateUiObject("TouchLookZone", parent);
            var rect = padGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.35f, 0f);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = padGo.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;

            return padGo.AddComponent<TouchLookPad>();
        }

        private static VirtualJoystick CreateVirtualJoystick(RectTransform parent, HudLayoutManager layoutManager)
        {
            var rootGo = CreateUiObject("VirtualJoystick", parent);
            var rootRect = rootGo.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(220f, 220f);

            var bgImage = rootGo.AddComponent<Image>();
            bgImage.color = new Color(0.10f, 0.16f, 0.24f, 0.55f);

            var handleGo = CreateUiObject("Handle", rootRect);
            var handleRect = handleGo.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(88f, 88f);
            var handleImage = handleGo.AddComponent<Image>();
            handleImage.color = new Color(0.25f, 0.78f, 0.96f, 0.85f);
            handleImage.raycastTarget = false;

            var joystick = rootGo.AddComponent<VirtualJoystick>();
            joystick.Configure(rootRect, handleRect, 90f);

            var layoutElement = rootGo.AddComponent<HudLayoutElement>();
            layoutElement.Initialize(HudControlId.VirtualJoystick);
            layoutManager.RegisterElement(layoutElement);

            return joystick;
        }

        private static TouchActionButton CreateActionButton(
            RectTransform parent,
            HudLayoutManager layoutManager,
            HudControlId controlId,
            string label,
            Vector2 size,
            Color tint)
        {
            var buttonGo = CreateUiObject($"Btn_{controlId}", parent);
            var rect = buttonGo.GetComponent<RectTransform>();
            rect.sizeDelta = size;

            var image = buttonGo.AddComponent<Image>();
            image.color = tint;

            var textGo = CreateUiObject("Label", rect);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var text = textGo.AddComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.fontSize = 20;
            text.fontStyle = FontStyle.Bold;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
            {
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            text.raycastTarget = false;

            var actionBtn = buttonGo.AddComponent<TouchActionButton>();
            actionBtn.Configure(controlId);

            var layoutElement = buttonGo.AddComponent<HudLayoutElement>();
            layoutElement.Initialize(controlId);
            layoutManager.RegisterElement(layoutElement);

            return actionBtn;
        }

        private static void CreateCrosshair(RectTransform parent)
        {
            var crossGo = CreateUiObject("Crosshair", parent);
            var rect = crossGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(10f, 10f);

            var img = crossGo.AddComponent<Image>();
            img.color = new Color(0.25f, 0.95f, 0.70f, 0.90f);
            img.raycastTarget = false;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
