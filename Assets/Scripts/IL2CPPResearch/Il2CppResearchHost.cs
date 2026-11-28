using System;
using System.Reflection;
using CyberArena.Core;

namespace CyberArena.IL2CPPResearch
{
    public readonly struct AssemblyMetadataReport
    {
        public string AssemblyName { get; }
        public int ExportedTypeCount { get; }
        public uint SampleChecksum { get; }
        public int HostPid { get; }
        public float SampleDroneScore { get; }
        public string LatestStructSummary { get; }

        public AssemblyMetadataReport(
            string assemblyName,
            int exportedTypeCount,
            uint sampleChecksum,
            int hostPid,
            float sampleDroneScore,
            string latestStructSummary)
        {
            AssemblyName = assemblyName;
            ExportedTypeCount = exportedTypeCount;
            SampleChecksum = sampleChecksum;
            HostPid = hostPid;
            SampleDroneScore = sampleDroneScore;
            LatestStructSummary = latestStructSummary;
        }
    }

    /// <summary>
    /// Exercises all IL2CPP research types at runtime so code stripping does not eliminate
    /// study targets and provides an inspectable runtime metadata summary.
    /// </summary>
    public sealed class Il2CppResearchHost
    {
        public AssemblyMetadataReport LatestReport { get; private set; }

        public AssemblyMetadataReport RunDiagnostics(SecurityRuntimeMode mode)
        {
            var (_, latestStruct, latestDrone) = ResearchGenericInstantiations.ExerciseAll();
            var checksum = NativeMappingSample.ComputeArenaChecksum(0xC7B3A1u, 16);
            var pid = NativeMappingSample.GetHostProcessIdSafe();
            var ping = NativeMappingSample.OnNativeDiagnosticPing(42);
            var score = latestDrone != null ? latestDrone.ComputeDiagnosticScore(1.5f) : 0f;

            var asm = typeof(Il2CppResearchHost).Assembly;
            var exportedCount = asm.GetExportedTypes().Length;
            var hasAttribute = typeof(ArenaDroneEntity).GetCustomAttribute<ResearchSymbolAttribute>() != null;

            var summary = $"{latestStruct.SerializeSummary()} | Attr={hasAttribute} | Ping={ping} | Mode={mode}";
            LatestReport = new AssemblyMetadataReport(
                asm.GetName().Name,
                exportedCount,
                checksum,
                pid,
                score,
                summary);

            return LatestReport;
        }
    }
}
