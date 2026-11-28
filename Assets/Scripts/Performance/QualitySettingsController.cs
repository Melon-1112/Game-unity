using CyberArena.Core;
using UnityEngine;

namespace CyberArena.Performance
{
    /// <summary>
    /// Runtime controller for switching mobile URP quality tiers (Low/Medium/High)
    /// and target frame rates (30/45/60 FPS) with PlayerPrefs persistence.
    /// </summary>
    public sealed class QualitySettingsController
    {
        private const string QualityTierPrefKey = "cyberarena.quality_tier";
        private const string TargetFpsPrefKey = "cyberarena.target_fps";

        public QualityTier CurrentTier { get; private set; }
        public int CurrentTargetFrameRate { get; private set; }

        public QualitySettingsController(
            QualityTier defaultTier = QualityTier.Medium,
            int defaultTargetFrameRate = 60)
        {
            var savedTier = PlayerPrefs.HasKey(QualityTierPrefKey)
                ? (QualityTier)Mathf.Clamp(PlayerPrefs.GetInt(QualityTierPrefKey), 0, 2)
                : defaultTier;

            var savedFps = PlayerPrefs.HasKey(TargetFpsPrefKey)
                ? ClampTargetFps(PlayerPrefs.GetInt(TargetFpsPrefKey))
                : ClampTargetFps(defaultTargetFrameRate);

            ApplyQualityTier(savedTier, persist: false);
            ApplyTargetFrameRate(savedFps, persist: false);
        }

        public void ApplyQualityTier(QualityTier tier, bool persist = true)
        {
            var levelCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (levelCount > 0)
            {
                var clamped = Mathf.Clamp((int)tier, 0, levelCount - 1);
                QualitySettings.SetQualityLevel(clamped, true);
                CurrentTier = (QualityTier)clamped;
            }
            else
            {
                CurrentTier = tier;
            }

            if (persist)
            {
                PlayerPrefs.SetInt(QualityTierPrefKey, (int)CurrentTier);
                PlayerPrefs.Save();
            }
        }

        public void ApplyTargetFrameRate(int targetFps, bool persist = true)
        {
            var clampedFps = ClampTargetFps(targetFps);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = clampedFps;
            CurrentTargetFrameRate = clampedFps;

            if (persist)
            {
                PlayerPrefs.SetInt(TargetFpsPrefKey, clampedFps);
                PlayerPrefs.Save();
            }
        }

        private static int ClampTargetFps(int targetFps)
        {
            return Mathf.Clamp(targetFps, 30, 120);
        }
    }
}
