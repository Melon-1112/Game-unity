using System;
using CyberArena.Core;
using NUnit.Framework;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class EventBusTests
    {
        private readonly struct SampleEvent : IGameEvent
        {
            public int Value { get; }

            public SampleEvent(int value)
            {
                Value = value;
            }
        }

        [Test]
        public void Publish_DeliversPayloadToSubscribedHandler()
        {
            var bus = new EventBus();
            var receivedValue = 0;

            bus.Subscribe<SampleEvent>(evt => receivedValue = evt.Value);
            bus.Publish(new SampleEvent(42));

            Assert.AreEqual(42, receivedValue);
        }

        [Test]
        public void Unsubscribe_StopsFutureDeliveries()
        {
            var bus = new EventBus();
            var callCount = 0;

            void Handler(SampleEvent evt) => callCount++;

            bus.Subscribe<SampleEvent>(Handler);
            bus.Publish(new SampleEvent(1));
            bus.Unsubscribe<SampleEvent>(Handler);
            bus.Publish(new SampleEvent(2));

            Assert.AreEqual(1, callCount);
        }

        [Test]
        public void Publish_WhenHandlerUnsubscribesSelfDuringDispatch_DoesNotThrowAndInvokesOthers()
        {
            var bus = new EventBus();
            var firstCalls = 0;
            var secondCalls = 0;

            Action<SampleEvent> firstHandler = null;
            firstHandler = _ =>
            {
                firstCalls++;
                bus.Unsubscribe(firstHandler);
            };

            bus.Subscribe(firstHandler);
            bus.Subscribe<SampleEvent>(_ => secondCalls++);

            Assert.DoesNotThrow(() => bus.Publish(new SampleEvent(7)));
            bus.Publish(new SampleEvent(8));

            Assert.AreEqual(1, firstCalls);
            Assert.AreEqual(2, secondCalls);
        }

        [Test]
        public void Publish_WithNoSubscribers_IsSafe()
        {
            var bus = new EventBus();
            Assert.DoesNotThrow(() => bus.Publish(new SampleEvent(99)));
        }
    }
}
