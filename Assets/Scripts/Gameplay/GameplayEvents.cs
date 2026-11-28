using CyberArena.Core;
using UnityEngine;

namespace CyberArena.Gameplay
{
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }

    public readonly struct WeaponShotValidationContext
    {
        public string WeaponId { get; }
        public Vector3 ShotOrigin { get; }
        public Vector3 PlayerPosition { get; }
        public float FireRateRpm { get; }
        public int RemainingAmmoBeforeShot { get; }
        public double Timestamp { get; }

        public WeaponShotValidationContext(
            string weaponId,
            Vector3 shotOrigin,
            Vector3 playerPosition,
            float fireRateRpm,
            int remainingAmmoBeforeShot,
            double timestamp)
        {
            WeaponId = weaponId;
            ShotOrigin = shotOrigin;
            PlayerPosition = playerPosition;
            FireRateRpm = fireRateRpm;
            RemainingAmmoBeforeShot = remainingAmmoBeforeShot;
            Timestamp = timestamp;
        }
    }

    public readonly struct PlayerMovementSampleEvent : IGameEvent
    {
        public Vector3 Position { get; }
        public Vector3 Velocity { get; }
        public bool IsGrounded { get; }
        public bool IsCrouching { get; }
        public float DeltaTime { get; }
        public double Timestamp { get; }

        public PlayerMovementSampleEvent(
            Vector3 position,
            Vector3 velocity,
            bool isGrounded,
            bool isCrouching,
            float deltaTime,
            double timestamp)
        {
            Position = position;
            Velocity = velocity;
            IsGrounded = isGrounded;
            IsCrouching = isCrouching;
            DeltaTime = deltaTime;
            Timestamp = timestamp;
        }
    }

    public readonly struct WeaponShotEvent : IGameEvent
    {
        public string WeaponId { get; }
        public Vector3 Origin { get; }
        public Vector3 Direction { get; }
        public int RemainingAmmo { get; }
        public float FireRateRpm { get; }
        public double Timestamp { get; }
        public bool WasHit { get; }
        public int HitTargetId { get; }

        public WeaponShotEvent(
            string weaponId,
            Vector3 origin,
            Vector3 direction,
            int remainingAmmo,
            float fireRateRpm,
            double timestamp,
            bool wasHit,
            int hitTargetId)
        {
            WeaponId = weaponId;
            Origin = origin;
            Direction = direction;
            RemainingAmmo = remainingAmmo;
            FireRateRpm = fireRateRpm;
            Timestamp = timestamp;
            WasHit = wasHit;
            HitTargetId = hitTargetId;
        }
    }

    public readonly struct WeaponReloadEvent : IGameEvent
    {
        public string WeaponId { get; }
        public float ReloadDurationSeconds { get; }
        public bool Completed { get; }
        public double Timestamp { get; }

        public WeaponReloadEvent(
            string weaponId,
            float reloadDurationSeconds,
            bool completed,
            double timestamp)
        {
            WeaponId = weaponId;
            ReloadDurationSeconds = reloadDurationSeconds;
            Completed = completed;
            Timestamp = timestamp;
        }
    }

    public readonly struct AimSampleEvent : IGameEvent
    {
        public Vector2 RawInputDelta { get; }
        public Vector2 AimAssistDelta { get; }
        public Vector2 AppliedRotationDelta { get; }
        public float DeltaTime { get; }
        public double Timestamp { get; }

        public AimSampleEvent(
            Vector2 rawInputDelta,
            Vector2 aimAssistDelta,
            Vector2 appliedRotationDelta,
            float deltaTime,
            double timestamp)
        {
            RawInputDelta = rawInputDelta;
            AimAssistDelta = aimAssistDelta;
            AppliedRotationDelta = appliedRotationDelta;
            DeltaTime = deltaTime;
            Timestamp = timestamp;
        }
    }

    public readonly struct TargetHitEvent : IGameEvent
    {
        public int TargetId { get; }
        public float Damage { get; }
        public float RemainingHealth { get; }
        public bool Eliminated { get; }

        public TargetHitEvent(
            int targetId,
            float damage,
            float remainingHealth,
            bool eliminated)
        {
            TargetId = targetId;
            Damage = damage;
            RemainingHealth = remainingHealth;
            Eliminated = eliminated;
        }
    }
}
