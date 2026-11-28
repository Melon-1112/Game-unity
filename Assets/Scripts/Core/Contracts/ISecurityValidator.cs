namespace CyberArena.Core.Contracts
{
    public enum SecurityEventCategory
    {
        Movement = 0,
        Combat = 1,
        AimBehavior = 2,
        Integrity = 3,
        RuntimeAnomaly = 4,
        Lifecycle = 5
    }

    public enum SecurityEventSeverity
    {
        Info = 0,
        Warning = 1,
        Violation = 2,
        Critical = 3
    }

    /// <summary>
    /// Structured security telemetry record emitted by Anti-Cheat validators.
    /// </summary>
    public readonly struct SecurityEvent
    {
        public long SequenceId { get; }
        public double MonotonicTimeSeconds { get; }
        public SecurityRuntimeMode Mode { get; }
        public SecurityEventCategory Category { get; }
        public SecurityEventSeverity Severity { get; }
        public string Code { get; }
        public string Detail { get; }

        public SecurityEvent(
            long sequenceId,
            double monotonicTimeSeconds,
            SecurityRuntimeMode mode,
            SecurityEventCategory category,
            SecurityEventSeverity severity,
            string code,
            string detail)
        {
            SequenceId = sequenceId;
            MonotonicTimeSeconds = monotonicTimeSeconds;
            Mode = mode;
            Category = category;
            Severity = severity;
            Code = code;
            Detail = detail;
        }
    }

    /// <summary>
    /// Sink receiving structured security events (ring buffer, JSONL file logger, UI overlay).
    /// </summary>
    public interface ISecurityEventSink
    {
        void Record(in SecurityEvent securityEvent);
    }

    /// <summary>
    /// Contract implemented by Phase 5 Anti-Cheat validators (movement, combat, aim, integrity, anomaly).
    /// </summary>
    public interface ISecurityValidator
    {
        string ValidatorName { get; }
        bool IsEnabled { get; set; }
        void TickValidation(float deltaTime, SecurityRuntimeMode mode);
    }
}
