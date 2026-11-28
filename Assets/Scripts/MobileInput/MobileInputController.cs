using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Aggregates virtual joystick, touch-drag camera look, and action buttons into
    /// <see cref="MobileInputState"/> while managing HUD layout and sensitivity persistence.
    /// </summary>
    public sealed class MobileInputController : MonoBehaviour, IMobileInputSource
    {
        private VirtualJoystick joystick;
        private TouchLookPad lookPad;
        private TouchActionButton fireButton;
        private TouchActionButton jumpButton;
        private TouchActionButton crouchButton;
        private TouchActionButton reloadButton;
        private TouchActionButton weaponSwitchButton;

        private ControlSensitivityConfig sensitivity = ControlSensitivityConfig.CreateDefault();
        private bool crouchToggled;
        private MobileInputState latestState;

        public HudLayoutManager LayoutManager { get; private set; }
        public SensitivitySettingsStore SensitivityStore { get; private set; }
        public MobileInputState CurrentState => latestState;

        public ControlSensitivityConfig Sensitivity
        {
            get => sensitivity;
            set
            {
                sensitivity = SensitivitySettingsStore.Clamp(value);
                if (joystick != null)
                {
                    joystick.Deadzone = sensitivity.JoystickDeadzone;
                }
            }
        }

        public void Initialize(
            VirtualJoystick virtualJoystick,
            TouchLookPad touchLookPad,
            TouchActionButton fire,
            TouchActionButton jump,
            TouchActionButton crouch,
            TouchActionButton reload,
            TouchActionButton weaponSwitch,
            HudLayoutManager layoutManager,
            SensitivitySettingsStore sensitivityStore)
        {
            joystick = virtualJoystick;
            lookPad = touchLookPad;
            fireButton = fire;
            jumpButton = jump;
            crouchButton = crouch;
            reloadButton = reload;
            weaponSwitchButton = weaponSwitch;

            LayoutManager = layoutManager ?? new HudLayoutManager();
            SensitivityStore = sensitivityStore ?? new SensitivitySettingsStore();
            Sensitivity = SensitivityStore.LoadOrDefault();
            LayoutManager.LoadOrCreateDefault();
        }

        private void Update()
        {
            if (LayoutManager != null && LayoutManager.IsEditMode)
            {
                latestState = default;
                return;
            }

            var rawLook = lookPad != null ? lookPad.ConsumeDelta() : Vector2.zero;
            var ySign = sensitivity.InvertY ? -1f : 1f;
            var scaledLook = new Vector2(
                rawLook.x * sensitivity.LookSensitivityX,
                rawLook.y * sensitivity.LookSensitivityY * ySign);

            if (crouchButton != null && crouchButton.ConsumePressedThisFrame())
            {
                crouchToggled = !crouchToggled;
            }

            var switchDelta = weaponSwitchButton != null && weaponSwitchButton.ConsumePressedThisFrame() ? 1 : 0;

            latestState = new MobileInputState
            {
                MoveAxis = joystick != null ? joystick.Value : Vector2.zero,
                LookDelta = scaledLook,
                FireHeld = fireButton != null && fireButton.IsHeld,
                FirePressedThisFrame = fireButton != null && fireButton.ConsumePressedThisFrame(),
                JumpPressed = jumpButton != null && jumpButton.ConsumePressedThisFrame(),
                CrouchToggled = crouchToggled,
                ReloadPressed = reloadButton != null && reloadButton.ConsumePressedThisFrame(),
                WeaponSwitchDelta = switchDelta
            };
        }

        public void ApplyHudLayout(HudLayoutProfile profile)
        {
            LayoutManager?.ApplyProfile(profile);
        }

        public void SetHudEditMode(bool enabled)
        {
            LayoutManager?.SetEditMode(enabled);
            joystick?.SetEditModeBlocked(enabled);
            lookPad?.SetEditModeBlocked(enabled);
            fireButton?.SetEditModeBlocked(enabled);
            jumpButton?.SetEditModeBlocked(enabled);
            crouchButton?.SetEditModeBlocked(enabled);
            reloadButton?.SetEditModeBlocked(enabled);
            weaponSwitchButton?.SetEditModeBlocked(enabled);
        }

        public void SaveSensitivity(ControlSensitivityConfig updated)
        {
            Sensitivity = SensitivityStore != null
                ? SensitivityStore.Save(updated)
                : SensitivitySettingsStore.Clamp(updated);
        }

        public void ResetFrameTriggers()
        {
            fireButton?.ResetTrigger();
            jumpButton?.ResetTrigger();
            crouchButton?.ResetTrigger();
            reloadButton?.ResetTrigger();
            weaponSwitchButton?.ResetTrigger();
            latestState.FirePressedThisFrame = false;
            latestState.JumpPressed = false;
            latestState.ReloadPressed = false;
            latestState.WeaponSwitchDelta = 0;
        }
    }
}
