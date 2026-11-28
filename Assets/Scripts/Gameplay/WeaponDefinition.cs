using System;

namespace CyberArena.Gameplay
{
    /// <summary>
    /// Immutable weapon specification used by <see cref="WeaponController"/> and Combat Validation.
    /// </summary>
    [Serializable]
    public struct WeaponDefinition
    {
        public string WeaponId;
        public string DisplayName;
        public float FireRateRpm;
        public float Damage;
        public int MagazineSize;
        public float ReloadSeconds;
        public float ProjectileSpeed;
        public float MaxRange;
        public bool IsAutomatic;

        public float MinShotIntervalSeconds => FireRateRpm > 0f ? 60f / FireRateRpm : 0.25f;

        public static WeaponDefinition CreateCyberRifle()
        {
            return new WeaponDefinition
            {
                WeaponId = "cyber_rifle",
                DisplayName = "Cyber Pulse Rifle",
                FireRateRpm = 600f,
                Damage = 25f,
                MagazineSize = 30,
                ReloadSeconds = 1.6f,
                ProjectileSpeed = 95f,
                MaxRange = 80f,
                IsAutomatic = true
            };
        }

        public static WeaponDefinition CreateCyberPistol()
        {
            return new WeaponDefinition
            {
                WeaponId = "cyber_pistol",
                DisplayName = "Cyber Sidearm",
                FireRateRpm = 300f,
                Damage = 35f,
                MagazineSize = 12,
                ReloadSeconds = 1.2f,
                ProjectileSpeed = 85f,
                MaxRange = 60f,
                IsAutomatic = false
            };
        }
    }
}
