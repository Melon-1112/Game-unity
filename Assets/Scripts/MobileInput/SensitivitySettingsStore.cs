using System;
using System.IO;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Persists and clamps touchscreen camera sensitivity and joystick deadzone settings.
    /// </summary>
    public sealed class SensitivitySettingsStore
    {
        private readonly string storagePath;

        public SensitivitySettingsStore(string customStoragePath = null)
        {
            storagePath = string.IsNullOrEmpty(customStoragePath)
                ? Path.Combine(Application.persistentDataPath, "sensitivity_settings.json")
                : customStoragePath;
        }

        public ControlSensitivityConfig LoadOrDefault()
        {
            if (File.Exists(storagePath))
            {
                try
                {
                    var json = File.ReadAllText(storagePath);
                    var loaded = JsonUtility.FromJson<ControlSensitivityConfig>(json);
                    return Clamp(loaded);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CyberArena] Failed to read sensitivity settings: {ex.Message}");
                }
            }

            return ControlSensitivityConfig.CreateDefault();
        }

        public ControlSensitivityConfig Save(ControlSensitivityConfig config)
        {
            var sanitized = Clamp(config);
            var dir = Path.GetDirectoryName(storagePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(storagePath, JsonUtility.ToJson(sanitized, true));
            return sanitized;
        }

        public static ControlSensitivityConfig Clamp(ControlSensitivityConfig config)
        {
            return new ControlSensitivityConfig
            {
                LookSensitivityX = Mathf.Clamp(config.LookSensitivityX <= 0f ? 0.22f : config.LookSensitivityX, 0.05f, 1.50f),
                LookSensitivityY = Mathf.Clamp(config.LookSensitivityY <= 0f ? 0.18f : config.LookSensitivityY, 0.05f, 1.50f),
                AimDownSightsMultiplier = Mathf.Clamp(config.AimDownSightsMultiplier <= 0f ? 0.65f : config.AimDownSightsMultiplier, 0.20f, 1.20f),
                JoystickDeadzone = Mathf.Clamp(config.JoystickDeadzone, 0.02f, 0.45f),
                InvertY = config.InvertY
            };
        }
    }
}
