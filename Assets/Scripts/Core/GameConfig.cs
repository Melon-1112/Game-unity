using UnityEngine;

namespace CyberArena.Core
{
    /// <summary>
    /// Central runtime configuration asset controlling Android frame rate, URP quality tier,
    /// orientation lock, and default security mode.
    /// </summary>
    [CreateAssetMenu(fileName = "CyberArenaGameConfig", menuName = "CyberArena/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Android Performance & Display")]
        [SerializeField, Range(30, 120)]
        private int targetFrameRate = 60;

        [SerializeField]
        private QualityTier defaultQualityTier = QualityTier.Medium;

        [SerializeField]
        private bool lockLandscapeOrientation = true;

        [SerializeField]
        private bool disableScreenSleep = true;

        [Header("Security & Diagnostics")]
        [SerializeField]
        private SecurityRuntimeMode defaultSecurityMode = SecurityRuntimeMode.Protected;

        [SerializeField]
        private bool showBootstrapDiagnosticsOverlay = true;

        public int TargetFrameRate => Mathf.Clamp(targetFrameRate, 30, 120);
        public QualityTier DefaultQualityTier => defaultQualityTier;
        public bool LockLandscapeOrientation => lockLandscapeOrientation;
        public bool DisableScreenSleep => disableScreenSleep;
        public SecurityRuntimeMode DefaultSecurityMode => defaultSecurityMode;
        public bool ShowBootstrapDiagnosticsOverlay => showBootstrapDiagnosticsOverlay;

        /// <summary>
        /// Resolves the active security mode, honoring compile-time scripting defines first
        /// so Protected vs. Research APK builds remain deterministic.
        /// </summary>
        public SecurityRuntimeMode ResolveActiveSecurityMode()
        {
#if CYBER_ARENA_PROTECTED && !CYBER_ARENA_RESEARCH
            return SecurityRuntimeMode.Protected;
#elif CYBER_ARENA_RESEARCH && !CYBER_ARENA_PROTECTED
            return SecurityRuntimeMode.Research;
#else
            return defaultSecurityMode;
#endif
        }
    }
}
