using CyberArena.AimAssist;
using CyberArena.Core.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class AimAssistProcessorTests
    {
        private sealed class StubTarget : IAimAssistTarget
        {
            public int TargetId { get; }
            public bool IsTargetable { get; set; } = true;
            public Vector3 AimPoint { get; set; }
            public Vector3 Velocity { get; set; }

            public StubTarget(int id, Vector3 aimPoint, Vector3 velocity = default)
            {
                TargetId = id;
                AimPoint = aimPoint;
                Velocity = velocity;
            }

            public Vector3 GetAimPoint() => AimPoint;
            public Vector3 GetVelocity() => Velocity;
        }

        private sealed class StubVisibilityChecker : IVisibilityChecker
        {
            private readonly int occludedTargetId;

            public StubVisibilityChecker(int occludedTargetId = -1)
            {
                this.occludedTargetId = occludedTargetId;
            }

            public bool HasLineOfSight(Vector3 origin, Vector3 targetPoint, int targetIdHint)
            {
                return targetIdHint != occludedTargetId;
            }
        }

        [Test]
        public void Evaluate_TargetInsideFovAndVisible_AppliesSlowdownAndTracking()
        {
            var registry = new AimAssistTargetRegistry();
            var target = new StubTarget(1, new Vector3(1.2f, 0f, 15f), new Vector3(2f, 0f, 0f));
            registry.Register(target);

            var processor = new AimAssistProcessor(registry, new StubVisibilityChecker());
            var output = processor.Evaluate(Vector3.zero, Vector3.forward, new Vector2(1f, 0f), 0.016f);

            Assert.IsTrue(output.HasTarget);
            Assert.AreEqual(1, output.ActiveTargetId);
            Assert.Less(output.SensitivityScale, 1f);
            Assert.Greater(output.RotationalCorrectionDegrees.x, 0f);
        }

        [Test]
        public void Evaluate_OccludedOrOutOfRangeTarget_IsIgnored()
        {
            var registry = new AimAssistTargetRegistry();
            registry.Register(new StubTarget(10, new Vector3(0f, 0f, 12f)));
            registry.Register(new StubTarget(11, new Vector3(0f, 0f, 120f)));

            var processor = new AimAssistProcessor(registry, new StubVisibilityChecker(occludedTargetId: 10));
            var output = processor.Evaluate(Vector3.zero, Vector3.forward, Vector2.zero, 0.016f);

            Assert.IsFalse(output.HasTarget);
            Assert.AreEqual(0, output.ActiveTargetId);
            Assert.AreEqual(1f, output.SensitivityScale, 0.001f);
        }

        [Test]
        public void Evaluate_TargetSwitchCooldown_PreventsImmediateJitterSwitch()
        {
            var currentTime = 10.0d;
            var registry = new AimAssistTargetRegistry();
            var first = new StubTarget(1, new Vector3(0.4f, 0f, 15f));
            var second = new StubTarget(2, new Vector3(1.6f, 0f, 15f));
            registry.Register(first);
            registry.Register(second);

            var cfg = AimAssistConfig.CreateDefault();
            cfg.TargetSwitchCooldownSeconds = 0.5f;

            var processor = new AimAssistProcessor(
                registry,
                new StubVisibilityChecker(),
                cfg,
                monotonicClockSeconds: () => currentTime);

            var initial = processor.Evaluate(Vector3.zero, Vector3.forward, Vector2.zero, 0.016f);
            Assert.AreEqual(1, initial.ActiveTargetId);

            // Move target 2 right onto crosshair while target 1 moves slightly off-center, before cooldown expires.
            first.AimPoint = new Vector3(2.4f, 0f, 15f);
            second.AimPoint = new Vector3(0.05f, 0f, 15f);
            currentTime += 0.1d;

            var duringCooldown = processor.Evaluate(Vector3.zero, Vector3.forward, Vector2.zero, 0.016f);
            Assert.AreEqual(1, duringCooldown.ActiveTargetId);

            currentTime += 0.6d;
            var afterCooldown = processor.Evaluate(Vector3.zero, Vector3.forward, Vector2.zero, 0.016f);
            Assert.AreEqual(2, afterCooldown.ActiveTargetId);
        }
    }
}
