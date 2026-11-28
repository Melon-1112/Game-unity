namespace CyberArena.Core
{
    /// <summary>
    /// Security operating mode compiled or configured for Cyber Arena Lab.
    /// </summary>
    public enum SecurityRuntimeMode
    {
        /// <summary>
        /// Enforces strict anti-cheat thresholds, stripped symbols, and violation actions.
        /// </summary>
        Protected = 0,

        /// <summary>
        /// Logs telemetry and anomalies without punitive blocking to support IL2CPP and security research.
        /// </summary>
        Research = 1
    }

    /// <summary>
    /// Graphics quality tiers mapped to QualitySettings and mobile URP pipeline assets.
    /// </summary>
    public enum QualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>
    /// Android APK build profile classification.
    /// </summary>
    public enum BuildProfileKind
    {
        ProtectedRelease = 0,
        ResearchDiagnostic = 1
    }
}
