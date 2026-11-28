using System;
using System.Collections.Generic;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using CyberArena.Gameplay;
using UnityEngine;

namespace CyberArena.AntiCheat
{
    /// <summary>
    /// Coordinates all Phase 5 Anti-Cheat validators in Protected Mode or Research Mode
    /// and binds EventBus streams and authoritative callbacks.
    /// </summary>
    public sealed class AntiCheatManager : MonoBehaviour
    {
        private EventBus eventBus;
        private readonly List<ISecurityValidator> validators = new List<ISecurityValidator>();

        public SecurityRuntimeMode ActiveMode { get; private set; } = SecurityRuntimeMode.Protected;
        public SecurityEventLogger EventLogger { get; private set; }
        public MovementValidator Movement { get; private set; }
        public CombatValidator Combat { get; private set; }
        public AimBehaviorAnalyzer AimAnalyzer { get; private set; }
        public IntegrityChecker Integrity { get; private set; }
        public RuntimeAnomalyDetector AnomalyDetector { get; private set; }

        public void Initialize(
            EventBus bus,
            SecurityRuntimeMode mode,
            Action<Vector3> playerRollbackCallback)
        {
            eventBus = bus;
            ActiveMode = mode;
            EventLogger = new SecurityEventLogger(bus, maxHistoryEntries: 200, enableDiskLogging: true);

            Movement = new MovementValidator(EventLogger, playerRollbackCallback);
            Combat = new CombatValidator(EventLogger);
            AimAnalyzer = new AimBehaviorAnalyzer(EventLogger);
            Integrity = new IntegrityChecker(EventLogger);
            AnomalyDetector = new RuntimeAnomalyDetector(EventLogger);

            validators.Clear();
            validators.Add(Movement);
            validators.Add(Combat);
            validators.Add(AimAnalyzer);
            validators.Add(Integrity);
            validators.Add(AnomalyDetector);

            if (eventBus != null)
            {
                eventBus.Subscribe<PlayerMovementSampleEvent>(OnMovementSample);
                eventBus.Subscribe<AimSampleEvent>(OnAimSample);
            }

            EventLogger.Emit(
                ActiveMode,
                SecurityEventCategory.Lifecycle,
                SecurityEventSeverity.Info,
                "AC_INITIALIZED",
                $"AntiCheatManager initialized with {validators.Count} validators in {ActiveMode} Mode.");
        }

        public bool AuthorizeShot(WeaponShotValidationContext context)
        {
            return Combat == null || Combat.ValidateShot(context, ActiveMode);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            for (var i = 0; i < validators.Count; i++)
            {
                validators[i].TickValidation(dt, ActiveMode);
            }
        }

        private void OnDestroy()
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<PlayerMovementSampleEvent>(OnMovementSample);
                eventBus.Unsubscribe<AimSampleEvent>(OnAimSample);
            }
        }

        private void OnMovementSample(PlayerMovementSampleEvent sample)
        {
            Movement?.ValidateSample(sample, ActiveMode);
        }

        private void OnAimSample(AimSampleEvent sample)
        {
            AimAnalyzer?.AnalyzeSample(sample, ActiveMode);
        }
    }
}
