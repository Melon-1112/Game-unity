namespace CyberArena.IL2CPPResearch
{
    /// <summary>
    /// Demonstrates IL2CPP interface method slot dispatch on both value types and reference types.
    /// </summary>
    public interface IResearchSerializable
    {
        string SerializeSummary();
    }

    /// <summary>
    /// Demonstrates multi-method interface dispatch and property metadata.
    /// </summary>
    public interface IResearchDiagnosticNode
    {
        int NodeId { get; }
        string NodeLabel { get; }
        float ComputeDiagnosticScore(float weight);
    }
}
