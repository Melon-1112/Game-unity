using System;
using UnityEngine;

namespace CyberArena.Core.Contracts
{
    /// <summary>
    /// Tunable parameters for gameplay-integrated aim assist.
    /// </summary>
    [Serializable]
    public struct AimAssistConfig
    {
        public bool Enabled;
        public float AimFovDegrees;
        public float AimStrength;
        public float SlowdownFactor;
        public float TrackingStrength;
        public float MaxDistance;
        public bool RequireLineOfSight;
        public float TargetSwitchCooldownSeconds;

        public static AimAssistConfig CreateDefault()
        {
            return new AimAssistConfig
            {
                Enabled = true,
                AimFovDegrees = 12f,
                AimStrength = 0.55f,
                SlowdownFactor = 0.45f,
                TrackingStrength = 0.40f,
                MaxDistance = 45f,
                RequireLineOfSight = true,
                TargetSwitchCooldownSeconds = 0.25f
            };
        }
    }

    /// <summary>
    /// Immutable evaluation snapshot for a candidate target inside the aim assist cone.
    /// </summary>
    public readonly struct AimAssistTargetSnapshot
    {
        public int TargetId { get; }
        public Vector3 WorldPosition { get; }
        public Vector3 AimPoint { get; }
        public Vector3 Velocity { get; }
        public float Distance { get; }
        public float AngleFromCrosshairDegrees { get; }
        public bool IsVisible { get; }

        public AimAssistTargetSnapshot(
            int targetId,
            Vector3 worldPosition,
            Vector3 aimPoint,
            Vector3 velocity,
            float distance,
            float angleFromCrosshairDegrees,
            bool isVisible)
        {
            TargetId = targetId;
            WorldPosition = worldPosition;
            AimPoint = aimPoint;
            Velocity = velocity;
            Distance = distance;
            AngleFromCrosshairDegrees = angleFromCrosshairDegrees;
            IsVisible = isVisible;
        }
    }

    /// <summary>
    /// Output applied by the player camera controller on each frame.
    /// </summary>
    public readonly struct AimAssistOutput
    {
        public bool HasTarget { get; }
        public int ActiveTargetId { get; }
        public float SensitivityScale { get; }
        public Vector2 RotationalCorrectionDegrees { get; }

        public AimAssistOutput(
            bool hasTarget,
            int activeTargetId,
            float sensitivityScale,
            Vector2 rotationalCorrectionDegrees)
        {
            HasTarget = hasTarget;
            ActiveTargetId = activeTargetId;
            SensitivityScale = sensitivityScale;
            RotationalCorrectionDegrees = rotationalCorrectionDegrees;
        }
    }

    /// <summary>
    /// Implemented by targetable arena actors (e.g., training bots) that can be tracked by aim assist.
    /// </summary>
    public interface IAimAssistTarget
    {
        int TargetId { get; }
        bool IsTargetable { get; }
        Vector3 GetAimPoint();
        Vector3 GetVelocity();
    }

    /// <summary>
    /// Contract implemented by the Phase 4 gameplay aim assist module.
    /// </summary>
    public interface IAimAssistProcessor
    {
        AimAssistConfig Config { get; set; }
        AimAssistOutput Evaluate(
            Vector3 cameraPosition,
            Vector3 cameraForward,
            Vector2 rawLookDelta,
            float deltaTime);
    }
}
