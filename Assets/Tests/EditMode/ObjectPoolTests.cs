using CyberArena.Core.Contracts;
using CyberArena.Performance;
using NUnit.Framework;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class ObjectPoolTests
    {
        private sealed class FakePoolable : IPoolable
        {
            public int RentCalls { get; private set; }
            public int ReturnCalls { get; private set; }

            public void OnRentFromPool() => RentCalls++;
            public void OnReturnToPool() => ReturnCalls++;
        }

        [Test]
        public void PrewarmRentAndReturn_ReusesInstancesAndTracksCounts()
        {
            var created = 0;
            var pool = new ObjectPool<FakePoolable>(() =>
            {
                created++;
                return new FakePoolable();
            }, maxCapacity: 8);

            pool.Prewarm(3);
            Assert.AreEqual(3, created);
            Assert.AreEqual(3, pool.PooledCount);
            Assert.AreEqual(0, pool.ActiveCount);

            var first = pool.Rent();
            Assert.AreEqual(1, first.RentCalls);
            Assert.AreEqual(2, pool.PooledCount);
            Assert.AreEqual(1, pool.ActiveCount);

            pool.Return(first);
            Assert.AreEqual(2, first.ReturnCalls); // 1 during Prewarm + 1 on Return
            Assert.AreEqual(3, pool.PooledCount);
            Assert.AreEqual(0, pool.ActiveCount);
        }

        [Test]
        public void Return_DuplicateReturnIsIgnored()
        {
            var pool = new ObjectPool<FakePoolable>(() => new FakePoolable(), maxCapacity: 4);
            var item = pool.Rent();

            pool.Return(item);
            pool.Return(item);

            Assert.AreEqual(0, pool.ActiveCount);
            Assert.AreEqual(1, pool.PooledCount);
            Assert.AreEqual(1, item.ReturnCalls);
        }
    }
}
