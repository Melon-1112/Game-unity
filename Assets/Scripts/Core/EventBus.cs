using System;
using System.Collections.Generic;

namespace CyberArena.Core
{
    /// <summary>
    /// Marker interface for strongly typed events published through <see cref="EventBus"/>.
    /// </summary>
    public interface IGameEvent
    {
    }

    /// <summary>
    /// Emitted once the Android platform bootstrapper and core services finish initialization.
    /// </summary>
    public readonly struct ArenaBootstrappedEvent : IGameEvent
    {
        public SecurityRuntimeMode ActiveMode { get; }
        public QualityTier AppliedQualityTier { get; }
        public int TargetFrameRate { get; }
        public DateTime UtcTimestamp { get; }

        public ArenaBootstrappedEvent(
            SecurityRuntimeMode activeMode,
            QualityTier appliedQualityTier,
            int targetFrameRate,
            DateTime utcTimestamp)
        {
            ActiveMode = activeMode;
            AppliedQualityTier = appliedQualityTier;
            TargetFrameRate = targetFrameRate;
            UtcTimestamp = utcTimestamp;
        }
    }

    /// <summary>
    /// Synchronous, IL2CPP-friendly typed event bus for decoupling gameplay, UI, and security subsystems.
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, List<Delegate>> subscribers = new Dictionary<Type, List<Delegate>>();

        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var eventType = typeof(TEvent);
            if (!subscribers.TryGetValue(eventType, out var handlers))
            {
                handlers = new List<Delegate>();
                subscribers[eventType] = handlers;
            }

            if (!handlers.Contains(handler))
            {
                handlers.Add(handler);
            }
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
        {
            if (handler == null)
            {
                return;
            }

            var eventType = typeof(TEvent);
            if (!subscribers.TryGetValue(eventType, out var handlers))
            {
                return;
            }

            handlers.Remove(handler);
            if (handlers.Count == 0)
            {
                subscribers.Remove(eventType);
            }
        }

        public void Publish<TEvent>(in TEvent gameEvent) where TEvent : struct, IGameEvent
        {
            var eventType = typeof(TEvent);
            if (!subscribers.TryGetValue(eventType, out var handlers) || handlers.Count == 0)
            {
                return;
            }

            // Snapshot handlers so listeners can safely subscribe or unsubscribe during dispatch.
            var snapshot = handlers.ToArray();
            for (var i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i] is Action<TEvent> typedHandler)
                {
                    typedHandler(gameEvent);
                }
            }
        }

        public void Clear()
        {
            subscribers.Clear();
        }
    }
}
