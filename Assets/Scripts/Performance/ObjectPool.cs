using System;
using System.Collections.Generic;
using CyberArena.Core.Contracts;

namespace CyberArena.Performance
{
    /// <summary>
    /// Allocation-conscious generic object pool implementing <see cref="IObjectPool{T}"/>.
    /// Guards against duplicate returns and enforces an upper pool capacity.
    /// </summary>
    public sealed class ObjectPool<T> : IObjectPool<T> where T : class
    {
        private readonly Func<T> factory;
        private readonly Action<T> onRent;
        private readonly Action<T> onReturn;
        private readonly int maxCapacity;
        private readonly Stack<T> pooled = new Stack<T>();
        private readonly HashSet<T> active = new HashSet<T>();

        public int ActiveCount => active.Count;
        public int PooledCount => pooled.Count;

        public ObjectPool(
            Func<T> factory,
            Action<T> onRent = null,
            Action<T> onReturn = null,
            int maxCapacity = 256)
        {
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
            this.onRent = onRent;
            this.onReturn = onReturn;
            this.maxCapacity = maxCapacity > 0 ? maxCapacity : 256;
        }

        public void Prewarm(int count)
        {
            if (count <= 0)
            {
                return;
            }

            var targetTotal = Math.Min(count, maxCapacity);
            while (pooled.Count < targetTotal)
            {
                var item = factory();
                if (item == null)
                {
                    break;
                }

                if (item is IPoolable poolable)
                {
                    poolable.OnReturnToPool();
                }

                onReturn?.Invoke(item);
                pooled.Push(item);
            }
        }

        public T Rent()
        {
            var item = pooled.Count > 0 ? pooled.Pop() : factory();
            if (item == null)
            {
                throw new InvalidOperationException($"ObjectPool<{typeof(T).Name}> factory returned null.");
            }

            active.Add(item);
            if (item is IPoolable poolable)
            {
                poolable.OnRentFromPool();
            }

            onRent?.Invoke(item);
            return item;
        }

        public void Return(T item)
        {
            if (item == null)
            {
                return;
            }

            // Ignore returns for items not currently tracked as active to prevent double-push bugs.
            if (!active.Remove(item))
            {
                return;
            }

            if (item is IPoolable poolable)
            {
                poolable.OnReturnToPool();
            }

            onReturn?.Invoke(item);

            if (pooled.Count < maxCapacity)
            {
                pooled.Push(item);
            }
        }
    }
}
