using System;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.AimAssist
{
    /// <summary>
    /// Gameplay-integrated Aim Assist processor implementing Target Selection, Visibility Check,
    /// Target Switching hysteresis, Aim Slowdown, and bounded Aim Tracking.
    /// </summary>
    public sealed class AimAssistProcessor : IAimAssistProcessor
    {
        private const float SwitchHysteresisBonus = 0.25f;
        private const float MaxCorrectionDegreesPerSecond = 90f;

        private readonly AimAssistTargetRegistry registry;
        private readonly IVisibilityChecker visibilityChecker;
        private readonly Func<double> clockSeconds;

        private AimAssistConfig config;
        private int activeTargetId;
        private double lastTargetSwitchTimeSeconds = -999d;

        public AimAssistConfig Config
        {
            get => config;
            set => config = AimAssistConfigStore.Clamp(value);
        }

        public AimAssistTargetSnapshot LastEvaluatedTarget { get; private set; }

        public AimAssistProcessor(
            AimAssistTargetRegistry targetRegistry,
            IVisibilityChecker lineOfSightChecker = null,
            AimAssistConfig? initialConfig = null,
            Func<double> monotonicClockSeconds = null)
        {
            registry = targetRegistry ?? throw new ArgumentNullException(nameof(targetRegistry));
            visibilityChecker = lineOfSightChecker ?? new PhysicsVisibilityChecker();
            config = AimAssistConfigStore.Clamp(initialConfig ?? AimAssistConfig.CreateDefault());
            clockSeconds = monotonicClockSeconds ?? (() => Time.realtimeSinceStartupAsDouble);
        }

        public AimAssistOutput Evaluate(
            Vector3 cameraPosition,
            Vector3 cameraForward,
            Vector2 rawLookDelta,
            float deltaTime)
        {
            if (!config.Enabled || deltaTime <= 0f || cameraForward.sqrMagnitude < 0.0001f)
            {
                ResetActiveTarget();
                return new AimAssistOutput(false, 0, 1f, Vector2.zero);
            }

            var forward = cameraForward.normalized;
            var now = clockSeconds();
            var candidates = registry.Targets;

            var hasBest = false;
            var bestScore = float.MaxValue;
            AimAssistTargetSnapshot bestSnapshot = default;

            var hasCurrentCandidate = false;
            var currentScore = float.MaxValue;
            AimAssistTargetSnapshot currentSnapshot = default;

            for (var i = 0; i < candidates.Count; i++)
            {
                var target = candidates[i];
                if (target == null || !target.IsTargetable)
                {
                    continue;
                }

                var aimPoint = target.GetAimPoint();
                var toTarget = aimPoint - cameraPosition;
                var distance = toTarget.magnitude;
                if (distance < 0.25f || distance > config.MaxDistance)
                {
                    continue;
                }

                var dirToTarget = toTarget / distance;
                var angleDeg = Vector3.Angle(forward, dirToTarget);
                if (angleDeg > config.AimFovDegrees)
                {
                    continue;
                }

                var isVisible = !config.RequireLineOfSight ||
                    visibilityChecker.HasLineOfSight(cameraPosition, aimPoint, target.TargetId);
                if (!isVisible)
                {
                    continue;
                }

                var normalizedAngle = angleDeg / Mathf.Max(1f, config.AimFovDegrees);
                var normalizedDist = distance / Mathf.Max(1f, config.MaxDistance);
                var score = normalizedAngle * 0.78f + normalizedDist * 0.22f;

                var snapshot = new AimAssistTargetSnapshot(
                    target.TargetId,
                    aimPoint,
                    aimPoint,
                    target.GetVelocity(),
                    distance,
                    angleDeg,
                    isVisible);

                if (target.TargetId == activeTargetId)
                {
                    hasCurrentCandidate = true;
                    currentSnapshot = snapshot;
                    currentScore = score - SwitchHysteresisBonus;
                }

                if (score < bestScore)
                {
                    hasBest = true;
                    bestScore = score;
                    bestSnapshot = snapshot;
                }
            }

            if (!hasBest)
            {
                ResetActiveTarget();
                return new AimAssistOutput(false, 0, 1f, Vector2.zero);
            }

            var selected = SelectTargetWithSwitchingRules(
                hasCurrentCandidate,
                currentSnapshot,
                currentScore,
                bestSnapshot,
                bestScore,
                now);

            LastEvaluatedTarget = selected;

            var closeness = 1f - Mathf.Clamp01(selected.AngleFromCrosshairDegrees / Mathf.Max(1f, config.AimFovDegrees));
            var slowdownBlend = closeness * config.AimStrength;
            var sensitivityScale = Mathf.Lerp(1f, config.SlowdownFactor, slowdownBlend);

            var correction = ComputeRotationalTracking(
                cameraPosition,
                forward,
                selected,
                rawLookDelta,
                closeness,
                deltaTime);

            return new AimAssistOutput(true, selected.TargetId, sensitivityScale, correction);
        }

        private AimAssistTargetSnapshot SelectTargetWithSwitchingRules(
            bool hasCurrentCandidate,
            AimAssistTargetSnapshot currentSnapshot,
            float currentScore,
            AimAssistTargetSnapshot bestSnapshot,
            float bestScore,
            double now)
        {
            if (activeTargetId == 0)
            {
                activeTargetId = bestSnapshot.TargetId;
                lastTargetSwitchTimeSeconds = now;
                return bestSnapshot;
            }

            if (!hasCurrentCandidate)
            {
                activeTargetId = bestSnapshot.TargetId;
                lastTargetSwitchTimeSeconds = now;
                return bestSnapshot;
            }

            if (bestSnapshot.TargetId == activeTargetId)
            {
                return currentSnapshot;
            }

            var elapsedSinceSwitch = now - lastTargetSwitchTimeSeconds;
            if (elapsedSinceSwitch >= config.TargetSwitchCooldownSeconds && bestScore < currentScore)
            {
                activeTargetId = bestSnapshot.TargetId;
                lastTargetSwitchTimeSeconds = now;
                return bestSnapshot;
            }

            return currentSnapshot;
        }

        private Vector2 ComputeRotationalTracking(
            Vector3 cameraPosition,
            Vector3 cameraForward,
            in AimAssistTargetSnapshot target,
            Vector2 rawLookDelta,
            float closeness,
            float deltaTime)
        {
            // Apply subtle lead prediction based on target velocity and distance.
            var leadTime = Mathf.Clamp(target.Distance / 95f, 0.01f, 0.14f);
            var predictedPoint = target.AimPoint + target.Velocity * leadTime;
            var desiredDir = (predictedPoint - cameraPosition).normalized;

            var currentAngles = Quaternion.LookRotation(cameraForward, Vector3.up).eulerAngles;
            var desiredAngles = Quaternion.LookRotation(desiredDir, Vector3.up).eulerAngles;

            var yawDelta = Mathf.DeltaAngle(currentAngles.y, desiredAngles.y);
            // ArenaPlayerController subtracts applied.y from pitchDegrees (positive look up -> pitch decreases).
            var pitchDelta = -Mathf.DeltaAngle(currentAngles.x, desiredAngles.x);

            var inputEngagement = rawLookDelta.sqrMagnitude > 0.0001f ? 1f : 0.45f;
            var trackingGain = config.AimStrength * config.TrackingStrength * closeness * inputEngagement;
            var stepRatio = Mathf.Clamp01(trackingGain * Mathf.Min(deltaTime * 12f, 1f));

            var maxStep = MaxCorrectionDegreesPerSecond * config.AimStrength * deltaTime;
            var yawCorrection = Mathf.Clamp(yawDelta * stepRatio, -maxStep, maxStep);
            var pitchCorrection = Mathf.Clamp(pitchDelta * stepRatio, -maxStep, maxStep);

            return new Vector2(yawCorrection, pitchCorrection);
        }

        private void ResetActiveTarget()
        {
            activeTargetId = 0;
            LastEvaluatedTarget = default;
        }
    }
}
