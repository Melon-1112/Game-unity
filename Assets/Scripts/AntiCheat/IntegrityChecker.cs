using System;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.AntiCheat
{
    /// <summary>
    /// Verifies runtime configuration invariants, expected Android application identifier,
    /// and Android debuggable flag consistency against Protected vs. Research mode.
    /// </summary>
    public sealed class IntegrityChecker : ISecurityValidator
    {
        private const string ExpectedAndroidPackageId = "com.cyberarenalab.android";
        private const float CheckIntervalSeconds = 10f;

        private readonly SecurityEventLogger logger;
        private float elapsedSinceLastCheck = CheckIntervalSeconds;
        private bool initialCheckDone;

        public string ValidatorName => "IntegrityChecker";
        public bool IsEnabled { get; set; } = true;

        public IntegrityChecker(SecurityEventLogger eventLogger)
        {
            logger = eventLogger ?? throw new ArgumentNullException(nameof(eventLogger));
        }

        public void TickValidation(float deltaTime, SecurityRuntimeMode mode)
        {
            if (!IsEnabled)
            {
                return;
            }

            elapsedSinceLastCheck += deltaTime;
            if (!initialCheckDone || elapsedSinceLastCheck >= CheckIntervalSeconds)
            {
                initialCheckDone = true;
                elapsedSinceLastCheck = 0f;
                RunIntegrityCheck(mode);
            }
        }

        public void RunIntegrityCheck(SecurityRuntimeMode mode)
        {
            if (mode == SecurityRuntimeMode.Protected && Debug.isDebugBuild)
            {
                logger.Emit(
                    mode,
                    SecurityEventCategory.Integrity,
                    SecurityEventSeverity.Critical,
                    "INT_DEBUG_BUILD_IN_PROTECTED",
                    "Debug.isDebugBuild is true while running in Protected Mode.");
            }

            var packageId = Application.identifier;
            if (!string.IsNullOrEmpty(packageId) &&
                !string.Equals(packageId, ExpectedAndroidPackageId, StringComparison.Ordinal) &&
                !Application.isEditor)
            {
                logger.Emit(
                    mode,
                    SecurityEventCategory.Integrity,
                    SecurityEventSeverity.Critical,
                    "INT_PACKAGE_MISMATCH",
                    $"Unexpected Application.identifier '{packageId}' (expected '{ExpectedAndroidPackageId}').");
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            CheckAndroidDebuggableFlag(mode);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void CheckAndroidDebuggableFlag(SecurityRuntimeMode mode)
        {
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var appInfo = activity.Call<AndroidJavaObject>("getApplicationInfo");
                var flags = appInfo.Get<int>("flags");
                const int FlagDebuggable = 2;
                var isDebuggable = (flags & FlagDebuggable) != 0;

                if (isDebuggable && mode == SecurityRuntimeMode.Protected)
                {
                    logger.Emit(
                        mode,
                        SecurityEventCategory.Integrity,
                        SecurityEventSeverity.Critical,
                        "INT_ANDROID_FLAG_DEBUGGABLE",
                        "Android ApplicationInfo.FLAG_DEBUGGABLE is enabled in Protected Mode.");
                }
            }
            catch (Exception ex)
            {
                logger.Emit(
                    mode,
                    SecurityEventCategory.Integrity,
                    SecurityEventSeverity.Warning,
                    "INT_ANDROID_QUERY_FAILED",
                    $"Android integrity query failed: {ex.Message}");
            }
        }
#endif
    }
}
