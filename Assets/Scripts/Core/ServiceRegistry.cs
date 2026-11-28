using System;
using System.Collections.Generic;

namespace CyberArena.Core
{
    /// <summary>
    /// Lightweight, AOT-safe service locator scoped to the application composition root.
    /// Avoids reflection-based DI containers for predictable IL2CPP startup performance.
    /// </summary>
    public sealed class ServiceRegistry
    {
        private readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

        public void Register<TService>(TService instance, bool allowOverride = false) where TService : class
        {
            if (instance == null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            var serviceType = typeof(TService);
            if (!allowOverride && services.ContainsKey(serviceType))
            {
                throw new InvalidOperationException($"Service of type {serviceType.FullName} is already registered.");
            }

            services[serviceType] = instance;
        }

        public bool TryResolve<TService>(out TService service) where TService : class
        {
            if (services.TryGetValue(typeof(TService), out var raw) && raw is TService typed)
            {
                service = typed;
                return true;
            }

            service = null;
            return false;
        }

        public TService Resolve<TService>() where TService : class
        {
            if (TryResolve<TService>(out var service))
            {
                return service;
            }

            throw new InvalidOperationException($"Service of type {typeof(TService).FullName} is not registered.");
        }

        public bool Unregister<TService>() where TService : class
        {
            return services.Remove(typeof(TService));
        }

        public void Clear()
        {
            services.Clear();
        }
    }
}
