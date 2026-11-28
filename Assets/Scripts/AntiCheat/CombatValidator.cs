using System;
using System.Collections.Generic;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using CyberArena.Gameplay;
using UnityEngine;

namespace CyberArena.AntiCheat
{
    /// <summary>
    /// Validates weapon fire cadence, ammo bounds, and shot origin proximity.
    /// Rejects violating shots in Protected Mode while allowing full telemetry observation in Research Mode.
    /// </summary>
    public sealed class CombatValidator : ISecurityValidator
    {
        private const float CadenceJitterGraceFactor = 0.82f;
        private const float MaxMuzzleOriginOffsetMeters = 3.5f;

        private readonly SecurityEventLogger logger;
        private readonly Dictionary<string, double> lastShotTimestamps = new Dictionary<string, double>();

        public string ValidatorName => "CombatValidator";
        public bool IsEnabled { get; set; } = true;

        public CombatValidator(SecurityEventLogger eventLogger)
        {
            logger = eventLogger ?? throw new ArgumentNullException(nameof(eventLogger));
        }

        public void TickValidation(float deltaTime, SecurityRuntimeMode mode)
        {
            // Event-driven via ValidateShot.
        }

        public bool ValidateShot(in WeaponShotValidationContext context, SecurityRuntimeMode mode)
        {
            if (!IsEnabled)
            {
                return true;
            }

            if (context.RemainingAmmoBeforeShot <= 0)
            {
                return HandleFailure(
                    mode,
                    "CMB_EMPTY_MAG_FIRE",
                    $"Attempted shot with weapon '{context.WeaponId}' at ammo={context.RemainingAmmoBeforeShot}.",
                    context.Timestamp);
            }

            var originOffset = Vector3.Distance(context.ShotOrigin, context.PlayerPosition);
            if (originOffset > MaxMuzzleOriginOffsetMeters)
            {
                return HandleFailure(
                    mode,
                    "CMB_ORIGIN_DESYNC",
                    $"Shot origin offset {originOffset:F2}m exceeded limit {MaxMuzzleOriginOffsetMeters:F2}m.",
                    context.Timestamp);
            }

            var weaponKey = string.IsNullOrEmpty(context.WeaponId) ? "default" : context.WeaponId;
            if (context.FireRateRpm > 0f && lastShotTimestamps.TryGetValue(weaponKey, out var prevTime))
            {
                var minExpectedInterval = (60d / context.FireRateRpm) * CadenceJitterGraceFactor;
                var actualInterval = context.Timestamp - prevTime;
                if (actualInterval < minExpectedInterval)
                {
                    return HandleFailure(
                        mode,
                        "CMB_FIRE_RATE_VIOLATION",
                        $"Weapon '{weaponKey}' shot interval {actualInterval:F4}s < allowed {minExpectedInterval:F4}s.",
                        context.Timestamp);
                }
            }

            lastShotTimestamps[weaponKey] = context.Timestamp;
            return true;
        }

        private bool HandleFailure(SecurityRuntimeMode mode, string code, string detail, double timestamp)
        {
            var severity = mode == SecurityRuntimeMode.Protected
                ? SecurityEventSeverity.Violation
                : SecurityEventSeverity.Warning;

            logger.Emit(mode, SecurityEventCategory.Combat, severity, code, detail, timestamp);
            return mode == SecurityRuntimeMode.Research;
        }
    }
}
