using CyberArena.Core;
using CyberArena.Core.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class CoreContractsTests
    {
        [Test]
        public void GameConfig_ResolveActiveSecurityMode_HonorsDefinesOrDefault()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                var resolved = config.ResolveActiveSecurityMode();
#if CYBER_ARENA_PROTECTED && !CYBER_ARENA_RESEARCH
                Assert.AreEqual(SecurityRuntimeMode.Protected, resolved);
#elif CYBER_ARENA_RESEARCH && !CYBER_ARENA_PROTECTED
                Assert.AreEqual(SecurityRuntimeMode.Research, resolved);
#else
                Assert.AreEqual(config.DefaultSecurityMode, resolved);
#endif
                Assert.GreaterOrEqual(config.TargetFrameRate, 30);
                Assert.LessOrEqual(config.TargetFrameRate, 120);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void AimAssistConfig_CreateDefault_ProducesValidPositiveRanges()
        {
            var config = AimAssistConfig.CreateDefault();

            Assert.IsTrue(config.Enabled);
            Assert.Greater(config.AimFovDegrees, 0f);
            Assert.Greater(config.AimStrength, 0f);
            Assert.Greater(config.MaxDistance, 0f);
            Assert.Greater(config.SlowdownFactor, 0f);
            Assert.LessOrEqual(config.SlowdownFactor, 1f);
            Assert.IsTrue(config.RequireLineOfSight);
        }

        [Test]
        public void SecurityEvent_PreservesAllTelemetryFields()
        {
            var evt = new SecurityEvent(
                sequenceId: 101,
                monotonicTimeSeconds: 12.5,
                mode: SecurityRuntimeMode.Research,
                category: SecurityEventCategory.Movement,
                severity: SecurityEventSeverity.Warning,
                code: "MOV_SPEED_SPIKE",
                detail: "Horizontal velocity exceeded threshold");

            Assert.AreEqual(101, evt.SequenceId);
            Assert.AreEqual(12.5, evt.MonotonicTimeSeconds, 0.0001);
            Assert.AreEqual(SecurityRuntimeMode.Research, evt.Mode);
            Assert.AreEqual(SecurityEventCategory.Movement, evt.Category);
            Assert.AreEqual(SecurityEventSeverity.Warning, evt.Severity);
            Assert.AreEqual("MOV_SPEED_SPIKE", evt.Code);
            Assert.AreEqual("Horizontal velocity exceeded threshold", evt.Detail);
        }
    }
}
