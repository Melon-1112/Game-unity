using System;
using UnityEngine;

namespace CyberArena.Core.Contracts
{
    /// <summary>
    /// Per-frame snapshot of mobile touchscreen controls consumed by movement, camera, and combat systems.
    /// </summary>
    public struct MobileInputState
    {
        public Vector2 MoveAxis;
        public Vector2 LookDelta;
        public bool FireHeld;
        public bool FirePressedThisFrame;
        public bool JumpPressed;
        public bool CrouchToggled;
        public bool ReloadPressed;
        public int WeaponSwitchDelta;
    }

    /// <summary>
    /// Sensitivity and deadzone parameters for touchscreen camera look and virtual joystick input.
    /// </summary>
    [Serializable]
    public struct ControlSensitivityConfig
    {
        public float LookSensitivityX;
        public float LookSensitivityY;
        public float AimDownSightsMultiplier;
        public float JoystickDeadzone;
        public bool InvertY;

        public static ControlSensitivityConfig CreateDefault()
        {
            return new ControlSensitivityConfig
            {
                LookSensitivityX = 0.22f,
                LookSensitivityY = 0.18f,
                AimDownSightsMultiplier = 0.65f,
                JoystickDeadzone = 0.12f,
                InvertY = false
            };
        }
    }

    /// <summary>
    /// Identifiers for configurable on-screen mobile HUD controls.
    /// </summary>
    public enum HudControlId
    {
        VirtualJoystick = 0,
        FireButton = 1,
        JumpButton = 2,
        CrouchButton = 3,
        ReloadButton = 4,
        WeaponSwitchButton = 5,
        TouchLookZone = 6
    }

    /// <summary>
    /// Position, scale, and opacity configuration for a single HUD control element.
    /// </summary>
    [Serializable]
    public struct HudElementLayout
    {
        public HudControlId ControlId;
        public Vector2 NormalizedAnchorPosition;
        public float Scale;
        public float Opacity;
    }

    /// <summary>
    /// Serializable user profile storing custom mobile HUD button placements.
    /// </summary>
    [Serializable]
    public sealed class HudLayoutProfile
    {
        public string ProfileName = "Default";
        public HudElementLayout[] Elements = Array.Empty<HudElementLayout>();
    }

    /// <summary>
    /// Contract implemented by the Phase 2 mobile touchscreen input subsystem.
    /// </summary>
    public interface IMobileInputSource
    {
        MobileInputState CurrentState { get; }
        ControlSensitivityConfig Sensitivity { get; set; }
        void ApplyHudLayout(HudLayoutProfile profile);
        void ResetFrameTriggers();
    }
}
