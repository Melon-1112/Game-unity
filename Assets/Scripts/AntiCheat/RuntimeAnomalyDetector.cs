using System;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.AntiCheat
{
    /// <summary>
    /// Detects runtime time-scale tampering and monotonic vs. scaled clock drift.
    /// Restores <see cref="Time.timeScale"/> in Protected Mode; logs telemetry in Research Mode.
    /// </summary>
    public sealed class RuntimeAnomalyDetector : ISecurityValidator
    {
        private const float TimeScaleTolerance = 0.05f;
        private const double ClockDriftThresholdSeconds = 0.75d;

        private readonly SecurityEventLogger logger;
        private double previousWallTime;
        private double previousScaledTime;
        private bool hasTimeBaseline;

        public string ValidatorName => "RuntimeAnomalyDetector";
        public bool IsEnabled { get; set; } = true;

        public RuntimeAnomalyDetector(SecurityEventLogger eventLogger)
        {
            logger = eventLogger ?? throw new ArgumentNullException(nameof(eventLogger));
        }

        public void TickValidation(float deltaTime, SecurityRuntimeMode mode)
        {
            if (!IsEnabled)
            {
                return;
            }

            EvaluateClockState(
                Time.timeScale,
                Time.realtimeSinceStartupAsDouble,
                Time.timeAsDouble,
                mode,
                allowTimeScaleReset: true);
        }

        public bool EvaluateClockState(
            float currentTimeScale,
            double wallTimeSeconds,
            double scaledTimeSeconds,
            SecurityRuntimeMode mode,
            bool allowTimeScaleReset = false)
        {
            var healthy = true;

            if (Mathf.Abs(currentTimeScale - 1f) > TimeScaleTolerance)
            {
                healthy = false;
                var severity = mode == SecurityRuntimeMode.Protected
                    ? SecurityEventSeverity.Violation
                    : SecurityEventSeverity.Warning;

                logger.Emit(
                    mode,
                    SecurityEventCategory.RuntimeAnomaly,
                    severity,
                    "ANM_TIMESCALE_TAMPER",
                    $"Time.timeScale={currentTimeScale:F3} deviated from expected 1.000.",
                    wallTimeSeconds);

                if (mode == SecurityRuntimeMode.Protected && allowTimeScaleReset)
                {
                    Time.timeScale = 1f;
                }
            }

            if (!hasTimeBaseline)
            {
                hasTimeBaseline = true;
                previousWallTime = wallTimeSeconds;
                previousScaledTime = scaledTimeSeconds;
                return healthy;
            }

            var wallDelta = wallTimeSeconds - previousWallTime;
            var scaledDelta = scaledTimeSeconds - previousScaledTime;
            var drift = Math.Abs(wallDelta - scaledDelta);

            previousWallTime = wallTimeSeconds;
            previousScaledTime = scaledTimeSeconds;

            if (drift > ClockDriftThresholdSeconds)
            {
                healthy = false;
                logger.Emit(
                    mode,
                    SecurityEventCategory.RuntimeAnomaly,
                    SecurityEventSeverity.Warning,
                    "ANM_CLOCK_DRIFT",
                    $"Monotonic vs scaled clock drift {drift:F3}s exceeded {ClockDriftThresholdSeconds:F2}s.",
                    wallTimeSeconds);
            }

            return healthy;
        }
    }
}
