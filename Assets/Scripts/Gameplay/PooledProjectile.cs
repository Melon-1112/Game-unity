using System;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.Gameplay
{
    /// <summary>
    /// Pooled visual projectile tracer returned to <see cref="IObjectPool{T}"/> on lifetime expiry.
    /// </summary>
    public sealed class PooledProjectile : MonoBehaviour, IPoolable
    {
        private Vector3 velocity;
        private float remainingLifetime;
        private Action<PooledProjectile> returnCallback;
        private bool isActive;

        public void Launch(
            Vector3 origin,
            Vector3 direction,
            float speed,
            float lifetimeSeconds,
            Action<PooledProjectile> onReturn)
        {
            transform.position = origin;
            transform.rotation = Quaternion.LookRotation(direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward);
            velocity = direction.normalized * Mathf.Max(5f, speed);
            remainingLifetime = Mathf.Max(0.05f, lifetimeSeconds);
            returnCallback = onReturn;
            isActive = true;
        }

        private void Update()
        {
            if (!isActive)
            {
                return;
            }

            transform.position += velocity * Time.deltaTime;
            remainingLifetime -= Time.deltaTime;
            if (remainingLifetime <= 0f)
            {
                Release();
            }
        }

        public void OnRentFromPool()
        {
            isActive = true;
        }

        public void OnReturnToPool()
        {
            isActive = false;
            velocity = Vector3.zero;
            remainingLifetime = 0f;
        }

        private void Release()
        {
            if (!isActive)
            {
                return;
            }

            isActive = false;
            returnCallback?.Invoke(this);
        }
    }
}
