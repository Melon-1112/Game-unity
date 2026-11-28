namespace CyberArena.Core.Contracts
{
    /// <summary>
    /// Lifecycle callbacks for pooled projectiles, effects, and arena actors.
    /// </summary>
    public interface IPoolable
    {
        void OnRentFromPool();
        void OnReturnToPool();
    }

    /// <summary>
    /// Generic object pool contract to eliminate per-shot GC allocations on mobile.
    /// </summary>
    public interface IObjectPool<T> where T : class
    {
        int ActiveCount { get; }
        int PooledCount { get; }
        T Rent();
        void Return(T item);
        void Prewarm(int count);
    }
}
