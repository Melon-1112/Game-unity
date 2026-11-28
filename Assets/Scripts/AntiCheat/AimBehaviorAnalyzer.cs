using System;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using CyberArena.Gameplay;
using UnityEngine;

namespace CyberArena.AntiCheat
{
    /// <summary>
    /// Analyzes player look rotation streams to detect unnatural angular velocity spikes
    /// while explicitly discounting legitimate gameplay Aim Assist corrections.
    /// </summary>
    public sealed class AimBehaviorAnalyzer : ISecurityValidator
    {
        private const float MaxRawAngularVelocityDegPerSec = 1440f;
        private const float SuddenSnapThresholdDegrees = 48f;

        private readonly SecurityEventLogger logger;
        private SecurityRuntimeMode activeMode = SecurityRuntimeMode.Protected;
        private int consecutiveSnapCount;

        public string ValidatorName => "AimBehaviorAnalyzer";
        public bool IsEnabled { get; set; } = true;

        public AimBehaviorAnalyzer(SecurityEventLogger eventLogger)
        {
            logger = eventLogger ?? throw new ArgumentNullException(nameof(eventLogger));
        }

        public void TickValidation(float deltaTime, SecurityRuntimeMode mode)
        {
            activeMode = mode;
        }

        public bool AnalyzeSample(in AimSampleEvent sample, SecurityRuntimeMode? modeOverride = null)
        {
            if (!IsEnabled)
            {
                return true;
            }

            var mode = modeOverride ?? activeMode;
            var dt = Mathf.Max(0.001f, sample.DeltaTime);

            // Subtract legitimate gameplay Aim Assist contribution before scoring player aim.
            var playerOnlyDelta = sample.AppliedRotationDelta - sample.AimAssistDelta;
            var angularStep = playerOnlyDelta.magnitude;
            var angularVelocity = angularStep / dt;

            if (angularStep >= SuddenSnapThresholdDegrees || angularVelocity > MaxRawAngularVelocityDegPerSec)
            {
                consecutiveSnapCount++;
                var severity = consecutiveSnapCount >= 2 && mode == SecurityRuntimeMode.Protected
                    ? SecurityEventSeverity.Violation
                    : SecurityEventSeverity.Warning;

                logger.Emit(
                    mode,
                    SecurityEventCategory.AimBehavior,
                    severity,
                    "AIM_ANGULAR_SPIKE",
                    $"Player-only delta {angularStep:F1} deg ({angularVelocity:F0} deg/s) exceeded threshold; consecutive={consecutiveSnapCount}.",
                    sample.Timestamp);
                return false;
            }

            consecutiveSnapCount = 0;
            return true;
        }
    }
}
