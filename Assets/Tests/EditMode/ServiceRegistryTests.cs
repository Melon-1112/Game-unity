using System;
using CyberArena.Core;
using NUnit.Framework;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class ServiceRegistryTests
    {
        private sealed class DummyService
        {
            public string Label { get; }

            public DummyService(string label)
            {
                Label = label;
            }
        }

        [Test]
        public void RegisterAndResolve_ReturnsRegisteredInstance()
        {
            var registry = new ServiceRegistry();
            var instance = new DummyService("alpha");

            registry.Register(instance);

            Assert.IsTrue(registry.TryResolve<DummyService>(out var tryResolved));
            Assert.AreSame(instance, tryResolved);
            Assert.AreSame(instance, registry.Resolve<DummyService>());
        }

        [Test]
        public void Register_DuplicateWithoutOverride_ThrowsInvalidOperationException()
        {
            var registry = new ServiceRegistry();
            registry.Register(new DummyService("first"));

            Assert.Throws<InvalidOperationException>(() => registry.Register(new DummyService("second")));

            var replacement = new DummyService("replacement");
            registry.Register(replacement, allowOverride: true);
            Assert.AreSame(replacement, registry.Resolve<DummyService>());
        }

        [Test]
        public void UnregisterAndClear_RemovesRegisteredServices()
        {
            var registry = new ServiceRegistry();
            registry.Register(new DummyService("temp"));

            Assert.IsTrue(registry.Unregister<DummyService>());
            Assert.IsFalse(registry.TryResolve<DummyService>(out _));
            Assert.Throws<InvalidOperationException>(() => registry.Resolve<DummyService>());

            registry.Register(new DummyService("readded"));
            registry.Clear();
            Assert.IsFalse(registry.TryResolve<DummyService>(out _));
        }
    }
}
