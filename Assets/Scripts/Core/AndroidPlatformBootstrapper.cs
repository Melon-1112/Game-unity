using UnityEngine;

namespace CyberArena.Core
{
    /// <summary>
    /// Configures Android runtime defaults on startup: landscape orientation lock,
    /// target frame rate without VSync throttling, sleep prevention, URP quality tier,
    /// and safe area bounds.
    /// </summary>
    public sealed class AndroidPlatformBootstrapper : MonoBehaviour
    {
        [SerializeField]
        private GameConfig gameConfig;

        public SecurityRuntimeMode ActiveSecurityMode { get; private set; } = SecurityRuntimeMode.Protected;
        public QualityTier AppliedQualityTier { get; private set; } = QualityTier.Medium;
        public int AppliedTargetFrameRate { get; private set; } = 60;
        public Rect SafeAreaRect { get; private set; }
        public bool IsInitialized { get; private set; }

        /// <summary>
        /// Applies platform settings from <paramref name="overrideConfig"/> or the serialized <see cref="GameConfig"/>.
        /// Safe to call explicitly during composition root startup.
        /// </summary>
        public void InitializePlatform(GameConfig overrideConfig = null)
        {
            if (overrideConfig != null)
            {
                gameConfig = overrideConfig;
            }

            var targetFps = gameConfig != null ? gameConfig.TargetFrameRate : 60;
            var desiredTier = gameConfig != null ? gameConfig.DefaultQualityTier : QualityTier.Medium;
            var lockLandscape = gameConfig == null || gameConfig.LockLandscapeOrientation;
            var keepAwake = gameConfig == null || gameConfig.DisableScreenSleep;

            ActiveSecurityMode = gameConfig != null
                ? gameConfig.ResolveActiveSecurityMode()
                : ResolveFallbackSecurityMode();

            if (lockLandscape)
            {
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFps;
            AppliedTargetFrameRate = targetFps;

            Screen.sleepTimeout = keepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;

            ApplyQualityTier(desiredTier);
            SafeAreaRect = Screen.safeArea;
            IsInitialized = true;

            Debug.Log(
                $"[CyberArena] Platform initialized | Mode={ActiveSecurityMode} | Quality={AppliedQualityTier} | " +
                $"TargetFPS={AppliedTargetFrameRate} | SafeArea={SafeAreaRect}");
        }

        public void ApplyQualityTier(QualityTier tier)
        {
            var levelCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (levelCount > 0)
            {
                var clampedIndex = Mathf.Clamp((int)tier, 0, levelCount - 1);
                QualitySettings.SetQualityLevel(clampedIndex, true);
                AppliedQualityTier = (QualityTier)clampedIndex;
            }
            else
            {
                AppliedQualityTier = tier;
            }
        }

        private static SecurityRuntimeMode ResolveFallbackSecurityMode()
        {
#if CYBER_ARENA_RESEARCH && !CYBER_ARENA_PROTECTED
            return SecurityRuntimeMode.Research;
#else
            return SecurityRuntimeMode.Protected;
#endif
        }
    }
}
