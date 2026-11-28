using UnityEngine;

namespace CyberArena.IL2CPPResearch
{
    /// <summary>
    /// Abstract base class illustrating instance fields, static fields, properties,
    /// and virtual method vtable dispatch under IL2CPP.
    /// </summary>
    [ResearchSymbol("ClassHierarchy", "Abstract base class for IL2CPP vtable and field inspection")]
    public abstract class ResearchEntityBase : IResearchDiagnosticNode
    {
        private static int globalEntityCounter;

        [SerializeField]
        private int entityId;

        protected string internalCodeName;

        public static int TotalEntitiesCreated => globalEntityCounter;
        public int NodeId => entityId;
        public string NodeLabel { get; protected set; }
        public float BaseHealth { get; set; }

        protected ResearchEntityBase(int id, string label, float health)
        {
            entityId = id;
            NodeLabel = label;
            internalCodeName = $"ENTITY_{id}";
            BaseHealth = health;
            globalEntityCounter++;
        }

        public virtual float ComputeDiagnosticScore(float weight)
        {
            return BaseHealth * weight;
        }
    }

    /// <summary>
    /// Sealed concrete class illustrating overridden methods, backing fields, and custom attributes.
    /// </summary>
    [ResearchSymbol("ClassHierarchy", "Sealed derived class for devirtualized vs virtual method inspection")]
    public sealed class ArenaDroneEntity : ResearchEntityBase, IResearchSerializable
    {
        private readonly float armorFactor;

        [ResearchSymbol("Property", "Read-only auto-property with backing field")]
        public int ThreatTier { get; }

        public ArenaDroneEntity(int id, string label, float health, float armor, int threatTier)
            : base(id, label, health)
        {
            armorFactor = armor;
            ThreatTier = threatTier;
        }

        [ResearchSymbol("Method", "Overridden virtual diagnostic scoring method")]
        public override float ComputeDiagnosticScore(float weight)
        {
            return (BaseHealth + armorFactor * 10f) * weight * ThreatTier;
        }

        public string SerializeSummary()
        {
            return $"{internalCodeName} ({NodeLabel}) Tier={ThreatTier} HP={BaseHealth:F1}";
        }
    }
}
