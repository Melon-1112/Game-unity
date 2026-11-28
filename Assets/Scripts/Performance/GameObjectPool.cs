using System;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.Performance
{
    /// <summary>
    /// Unity component pool backed by <see cref="ObjectPool{T}"/> that manages GameObject
    /// activation and hierarchy parenting under a shared container transform.
    /// </summary>
    public sealed class GameObjectPool<TComponent> : IObjectPool<TComponent> where TComponent : Component
    {
        private readonly ObjectPool<TComponent> innerPool;
        private readonly Transform poolRoot;

        public int ActiveCount => innerPool.ActiveCount;
        public int PooledCount => innerPool.PooledCount;

        public GameObjectPool(
            Func<TComponent> factory,
            Transform poolRoot = null,
            int prewarmCount = 0,
            int maxCapacity = 128)
        {
            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            this.poolRoot = poolRoot;
            innerPool = new ObjectPool<TComponent>(
                factory: () =>
                {
                    var instance = factory();
                    if (instance != null && this.poolRoot != null)
                    {
                        instance.transform.SetParent(this.poolRoot, false);
                    }

                    return instance;
                },
                onRent: item =>
                {
                    if (item != null)
                    {
                        item.gameObject.SetActive(true);
                    }
                },
                onReturn: item =>
                {
                    if (item != null)
                    {
                        item.gameObject.SetActive(false);
                        if (this.poolRoot != null)
                        {
                            item.transform.SetParent(this.poolRoot, false);
                        }
                    }
                },
                maxCapacity: maxCapacity);

            if (prewarmCount > 0)
            {
                Prewarm(prewarmCount);
            }
        }

        public GameObjectPool(
            TComponent prefab,
            Transform poolRoot = null,
            int prewarmCount = 0,
            int maxCapacity = 128)
            : this(
                () =>
                {
                    if (prefab == null)
                    {
                        throw new ArgumentNullException(nameof(prefab));
                    }

                    return UnityEngine.Object.Instantiate(prefab, poolRoot);
                },
                poolRoot,
                prewarmCount,
                maxCapacity)
        {
        }

        public TComponent Rent() => innerPool.Rent();

        public void Return(TComponent item) => innerPool.Return(item);

        public void Prewarm(int count) => innerPool.Prewarm(count);
    }
}
