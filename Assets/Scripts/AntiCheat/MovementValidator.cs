using System;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using CyberArena.Gameplay;
using UnityEngine;

namespace CyberArena.AntiCheat
{
    /// <summary>
    /// Validates player horizontal speed, single-step teleport distance, and sustained airborne duration.
    /// Protected Mode enforces authoritative rollback; Research Mode logs telemetry without blocking.
    /// </summary>
    public sealed class MovementValidator : ISecurityValidator
    {
        private readonly SecurityEventLogger logger;
        private readonly Action<Vector3> onRollbackRequired;
        private readonly float maxHorizontalSpeed;
        private readonly float maxStepDistance;
        private readonly float maxAirborneSeconds;

        private SecurityRuntimeMode activeMode = SecurityRuntimeMode.Protected;
        private bool hasBaseline;
        private Vector3 lastValidPosition;
        private float airborneTimer;

        public string ValidatorName => "MovementValidator";
        public bool IsEnabled { get; set; } = true;

        public MovementValidator(
            SecurityEventLogger eventLogger,
            Action<Vector3> rollbackCallback = null,
            float maxHorizontalSpeedMetersPerSec = 9.5f,
            float maxSingleStepMeters = 2.5f,
            float maxAirborneTimeSeconds = 3.5f)
        {
            logger = eventLogger ?? throw new ArgumentNullException(nameof(eventLogger));
            onRollbackRequired = rollbackCallback;
            maxHorizontalSpeed = maxHorizontalSpeedMetersPerSec;
            maxStepDistance = maxSingleStepMeters;
            maxAirborneSeconds = maxAirborneTimeSeconds;
        }

        public void TickValidation(float deltaTime, SecurityRuntimeMode mode)
        {
            activeMode = mode;
        }

        public bool ValidateSample(in PlayerMovementSampleEvent sample, SecurityRuntimeMode? modeOverride = null)
        {
            if (!IsEnabled)
            {
                return true;
            }

            var mode = modeOverride ?? activeMode;
            if (!hasBaseline)
            {
                hasBaseline = true;
                lastValidPosition = sample.Position;
                return true;
            }

            var dt = Mathf.Max(0.001f, sample.DeltaTime);
            var delta = sample.Position - lastValidPosition;
            var horizontalDist = new Vector2(delta.x, delta.z).magnitude;
            var impliedHorizontalSpeed = horizontalDist / dt;

            if (horizontalDist > maxStepDistance)
            {
                HandleViolation(
                    mode,
                    "MOV_TELEPORT_STEP",
                    $"Single-step horizontal displacement {horizontalDist:F2}m exceeded limit {maxStepDistance:F2}m.",
                    sample.Timestamp);
                return false;
            }

            if (impliedHorizontalSpeed > maxHorizontalSpeed)
            {
                HandleViolation(
                    mode,
                    "MOV_SPEED_EXCEEDED",
                    $"Horizontal speed {impliedHorizontalSpeed:F2} m/s exceeded limit {maxHorizontalSpeed:F2} m/s.",
                    sample.Timestamp);
                return false;
            }

            if (!sample.IsGrounded)
            {
                airborneTimer += dt;
                if (airborneTimer > maxAirborneSeconds)
                {
                    HandleViolation(
                        mode,
                        "MOV_AIRBORNE_ANOMALY",
                        $"Continuous airborne duration {airborneTimer:F2}s exceeded {maxAirborneSeconds:F2}s.",
                        sample.Timestamp);
                    return false;
                }
            }
            else
            {
                airborneTimer = 0f;
            }

            lastValidPosition = sample.Position;
            return true;
        }

        private void HandleViolation(SecurityRuntimeMode mode, string code, string detail, double timestamp)
        {
            var severity = mode == SecurityRuntimeMode.Protected
                ? SecurityEventSeverity.Violation
                : SecurityEventSeverity.Warning;

            logger.Emit(mode, SecurityEventCategory.Movement, severity, code, detail, timestamp);

            if (mode == SecurityRuntimeMode.Protected)
            {
                onRollbackRequired?.Invoke(lastValidPosition);
            }
        }
    }
}
