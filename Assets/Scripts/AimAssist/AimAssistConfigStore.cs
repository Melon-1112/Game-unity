using System;
using System.IO;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.AimAssist
{
    /// <summary>
    /// Clamps and persists gameplay Aim Assist configuration to JSON.
    /// </summary>
    public sealed class AimAssistConfigStore
    {
        private readonly string storagePath;

        public AimAssistConfigStore(string customStoragePath = null)
        {
            storagePath = string.IsNullOrEmpty(customStoragePath)
                ? Path.Combine(Application.persistentDataPath, "aim_assist_config.json")
                : customStoragePath;
        }

        public AimAssistConfig LoadOrDefault()
        {
            if (File.Exists(storagePath))
            {
                try
                {
                    var json = File.ReadAllText(storagePath);
                    var loaded = JsonUtility.FromJson<AimAssistConfig>(json);
                    return Clamp(loaded);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CyberArena] Failed to read Aim Assist config: {ex.Message}");
                }
            }

            return AimAssistConfig.CreateDefault();
        }

        public AimAssistConfig Save(AimAssistConfig config)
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

        public static AimAssistConfig Clamp(AimAssistConfig config)
        {
            return new AimAssistConfig
            {
                Enabled = config.Enabled,
                AimFovDegrees = Mathf.Clamp(config.AimFovDegrees <= 0f ? 12f : config.AimFovDegrees, 2f, 35f),
                AimStrength = Mathf.Clamp01(config.AimStrength),
                SlowdownFactor = Mathf.Clamp(config.SlowdownFactor <= 0f ? 0.45f : config.SlowdownFactor, 0.15f, 1f),
                TrackingStrength = Mathf.Clamp01(config.TrackingStrength),
                MaxDistance = Mathf.Clamp(config.MaxDistance <= 0f ? 45f : config.MaxDistance, 5f, 120f),
                RequireLineOfSight = config.RequireLineOfSight,
                TargetSwitchCooldownSeconds = Mathf.Clamp(config.TargetSwitchCooldownSeconds, 0.05f, 2f)
            };
        }
    }
}
