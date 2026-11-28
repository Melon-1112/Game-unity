using System;

namespace CyberArena.IL2CPPResearch
{
    /// <summary>
    /// Custom attribute preserved in global-metadata.dat to demonstrate how IL2CPP
    /// stores attribute constructors and metadata tokens.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Field, Inherited = false)]
    public sealed class ResearchSymbolAttribute : Attribute
    {
        public string Category { get; }
        public string Description { get; }
        public int SchemaVersion { get; }

        public ResearchSymbolAttribute(string category, string description, int schemaVersion = 1)
        {
            Category = category;
            Description = description;
            SchemaVersion = schemaVersion;
        }
    }
}
