using System;
using CyberArena.Core;
using CyberArena.Performance;
using UnityEngine;

namespace CyberArena.Gameplay
{
    /// <summary>
    /// Handles weapon inventory, fire cadence, reload timing, weapon switching,
    /// raycast hit detection, and pooled projectile tracers.
    /// </summary>
    public sealed class WeaponController : MonoBehaviour
    {
        private WeaponDefinition[] weapons;
        private int[] ammoInMag;
        private int activeIndex;
        private float nextFireTime;
        private float reloadEndTime;
        private bool isReloading;

        private EventBus eventBus;
        private Transform muzzleOrigin;
        private Transform playerRoot;
        private GameObjectPool<PooledProjectile> projectilePool;
        private Func<WeaponShotValidationContext, bool> shotAuthorizer;
        private LayerMask hitMask = ~0;

        public WeaponDefinition ActiveWeapon => weapons != null && weapons.Length > 0 ? weapons[activeIndex] : default;
        public int CurrentAmmo => ammoInMag != null && ammoInMag.Length > 0 ? ammoInMag[activeIndex] : 0;
        public bool IsReloading => isReloading;
        public int PooledProjectileCount => projectilePool?.PooledCount ?? 0;
        public int ActiveProjectileCount => projectilePool?.ActiveCount ?? 0;

        public void Initialize(
            EventBus bus,
            Transform muzzle,
            Transform ownerRoot,
            Material tracerMaterial = null,
            Func<WeaponShotValidationContext, bool> externalShotAuthorizer = null)
        {
            eventBus = bus;
            muzzleOrigin = muzzle != null ? muzzle : transform;
            playerRoot = ownerRoot != null ? ownerRoot : transform;
            shotAuthorizer = externalShotAuthorizer;

            weapons = new[]
            {
                WeaponDefinition.CreateCyberRifle(),
                WeaponDefinition.CreateCyberPistol()
            };

            ammoInMag = new int[weapons.Length];
            for (var i = 0; i < weapons.Length; i++)
            {
                ammoInMag[i] = weapons[i].MagazineSize;
            }

            var poolRoot = new GameObject("ProjectilePool").transform;
            projectilePool = new GameObjectPool<PooledProjectile>(
                factory: () => CreateProjectileInstance(tracerMaterial),
                poolRoot: poolRoot,
                prewarmCount: 24,
                maxCapacity: 96);
        }

        public void SetShotAuthorizer(Func<WeaponShotValidationContext, bool> authorizer)
        {
            shotAuthorizer = authorizer;
        }

        public void TickWeapon(
            bool fireHeld,
            bool firePressedThisFrame,
            bool reloadPressed,
            int weaponSwitchDelta,
            Vector3 aimOrigin,
            Vector3 aimDirection)
        {
            if (weapons == null || weapons.Length == 0)
            {
                return;
            }

            var now = Time.realtimeSinceStartupAsDouble;

            if (isReloading)
            {
                if (Time.time >= reloadEndTime)
                {
                    ammoInMag[activeIndex] = ActiveWeapon.MagazineSize;
                    isReloading = false;
                    eventBus?.Publish(new WeaponReloadEvent(ActiveWeapon.WeaponId, ActiveWeapon.ReloadSeconds, true, now));
                }

                return;
            }

            if (weaponSwitchDelta != 0)
            {
                SwitchWeapon(weaponSwitchDelta);
            }

            if (reloadPressed && ammoInMag[activeIndex] < ActiveWeapon.MagazineSize)
            {
                StartReload(now);
                return;
            }

            var wantsToFire = ActiveWeapon.IsAutomatic ? fireHeld : firePressedThisFrame;
            if (!wantsToFire || Time.time < nextFireTime)
            {
                return;
            }

            if (ammoInMag[activeIndex] <= 0)
            {
                StartReload(now);
                return;
            }

            FireSingleShot(aimOrigin, aimDirection, now);
        }

        private void SwitchWeapon(int delta)
        {
            isReloading = false;
            activeIndex = (activeIndex + delta) % weapons.Length;
            if (activeIndex < 0)
            {
                activeIndex += weapons.Length;
            }
        }

        private void StartReload(double now)
        {
            isReloading = true;
            reloadEndTime = Time.time + ActiveWeapon.ReloadSeconds;
            eventBus?.Publish(new WeaponReloadEvent(ActiveWeapon.WeaponId, ActiveWeapon.ReloadSeconds, false, now));
        }

        private void FireSingleShot(Vector3 aimOrigin, Vector3 aimDirection, double now)
        {
            var weapon = ActiveWeapon;
            var validationContext = new WeaponShotValidationContext(
                weapon.WeaponId,
                aimOrigin,
                playerRoot != null ? playerRoot.position : aimOrigin,
                weapon.FireRateRpm,
                ammoInMag[activeIndex],
                now);

            if (shotAuthorizer != null && !shotAuthorizer(validationContext))
            {
                return;
            }

            ammoInMag[activeIndex]--;
            nextFireTime = Time.time + weapon.MinShotIntervalSeconds;

            var hitTargetId = 0;
            var wasHit = false;
            var tracerDistance = weapon.MaxRange;

            if (Physics.Raycast(aimOrigin, aimDirection, out var hit, weapon.MaxRange, hitMask, QueryTriggerInteraction.Ignore))
            {
                tracerDistance = hit.distance;
                var damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    wasHit = true;
                    damageable.TakeDamage(weapon.Damage);
                    var bot = hit.collider.GetComponentInParent<ArenaTargetBot>();
                    if (bot != null)
                    {
                        hitTargetId = bot.TargetId;
                    }
                }
            }

            if (projectilePool != null)
            {
                var tracer = projectilePool.Rent();
                var spawnPos = muzzleOrigin != null ? muzzleOrigin.position : aimOrigin;
                var flightDir = (aimOrigin + aimDirection.normalized * tracerDistance - spawnPos).normalized;
                var life = Mathf.Clamp(tracerDistance / Mathf.Max(10f, weapon.ProjectileSpeed), 0.04f, 0.75f);
                tracer.Launch(spawnPos, flightDir, weapon.ProjectileSpeed, life, p => projectilePool.Return(p));
            }

            eventBus?.Publish(new WeaponShotEvent(
                weapon.WeaponId,
                aimOrigin,
                aimDirection,
                ammoInMag[activeIndex],
                weapon.FireRateRpm,
                now,
                wasHit,
                hitTargetId));
        }

        private static PooledProjectile CreateProjectileInstance(Material tracerMaterial)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "PooledProjectileTracer";
            go.transform.localScale = new Vector3(0.06f, 0.24f, 0.06f);
            go.layer = 9; // Projectile layer

            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && tracerMaterial != null)
            {
                renderer.sharedMaterial = tracerMaterial;
            }

            return go.AddComponent<PooledProjectile>();
        }
    }
}
