using CyberArena.AntiCheat;
using CyberArena.Core;
using CyberArena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class AntiCheatValidatorsTests
    {
        [Test]
        public void MovementValidator_ProtectedTriggersRollback_ResearchLogsOnly()
        {
            var logger = new SecurityEventLogger(enableDiskLogging: false);
            var rollbackCount = 0;
            Vector3 rolledBackPos = default;

            var validator = new MovementValidator(logger, pos =>
            {
                rollbackCount++;
                rolledBackPos = pos;
            });

            Assert.IsTrue(validator.ValidateSample(
                new PlayerMovementSampleEvent(Vector3.zero, Vector3.zero, true, false, 0.02f, 1.0d),
                SecurityRuntimeMode.Protected));

            // Simulate teleport step (> 2.5m in single step)
            Assert.IsFalse(validator.ValidateSample(
                new PlayerMovementSampleEvent(new Vector3(12f, 0f, 0f), Vector3.zero, true, false, 0.02f, 1.02d),
                SecurityRuntimeMode.Protected));

            Assert.AreEqual(1, rollbackCount);
            Assert.AreEqual(Vector3.zero, rolledBackPos);

            // Research mode logs telemetry without triggering rollback
            Assert.IsFalse(validator.ValidateSample(
                new PlayerMovementSampleEvent(new Vector3(12f, 0f, 0f), Vector3.zero, true, false, 0.02f, 1.04d),
                SecurityRuntimeMode.Research));
            Assert.AreEqual(1, rollbackCount);
            Assert.AreEqual(2, logger.GetRecentEvents(10).Length);
        }

        [Test]
        public void CombatValidator_EnforcesFireRateInProtected_AllowsObservationInResearch()
        {
            var logger = new SecurityEventLogger(enableDiskLogging: false);
            var combat = new CombatValidator(logger);

            var firstShot = new WeaponShotValidationContext("cyber_rifle", Vector3.zero, Vector3.zero, 600f, 30, 10.00d);
            var rapidShot = new WeaponShotValidationContext("cyber_rifle", Vector3.zero, Vector3.zero, 600f, 29, 10.01d);

            Assert.IsTrue(combat.ValidateShot(firstShot, SecurityRuntimeMode.Protected));
            Assert.IsFalse(combat.ValidateShot(rapidShot, SecurityRuntimeMode.Protected));
            Assert.IsTrue(combat.ValidateShot(rapidShot, SecurityRuntimeMode.Research));
        }

        [Test]
        public void AimBehaviorAnalyzer_DiscountsValidAimAssist_FlagsExtremeRawSnap()
        {
            var logger = new SecurityEventLogger(enableDiskLogging: false);
            var analyzer = new AimBehaviorAnalyzer(logger);

            // Valid small player delta + bounded Aim Assist delta should pass
            var normalSample = new AimSampleEvent(
                new Vector2(2f, 0.5f),
                new Vector2(0.8f, 0.1f),
                new Vector2(2.8f, 0.6f),
                0.016f,
                5.0d);
            Assert.IsTrue(analyzer.AnalyzeSample(normalSample, SecurityRuntimeMode.Protected));

            // Sudden huge player-only snap should be flagged
            var spikeSample = new AimSampleEvent(
                new Vector2(85f, 12f),
                Vector2.zero,
                new Vector2(85f, 12f),
                0.016f,
                5.02d);
            Assert.IsFalse(analyzer.AnalyzeSample(spikeSample, SecurityRuntimeMode.Protected));
        }

        [Test]
        public void RuntimeAnomalyDetector_FlagsTimeScaleDeviation()
        {
            var logger = new SecurityEventLogger(enableDiskLogging: false);
            var detector = new RuntimeAnomalyDetector(logger);

            Assert.IsTrue(detector.EvaluateClockState(1.0f, 1.0d, 1.0d, SecurityRuntimeMode.Research));
            Assert.IsFalse(detector.EvaluateClockState(2.5f, 1.1d, 1.35d, SecurityRuntimeMode.Research));
            Assert.GreaterOrEqual(logger.GetRecentEvents(10).Length, 1);
        }
    }
}
