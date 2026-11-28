using CyberArena.Core;
using CyberArena.IL2CPPResearch;
using NUnit.Framework;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class Il2CppResearchTests
    {
        [Test]
        public void Il2CppResearchHost_RunDiagnostics_ExercisesAllMetadataConstructs()
        {
            var host = new Il2CppResearchHost();
            var report = host.RunDiagnostics(SecurityRuntimeMode.Research);

            Assert.AreEqual("CyberArena.IL2CPPResearch", report.AssemblyName);
            Assert.GreaterOrEqual(report.ExportedTypeCount, 8);
            Assert.AreNotEqual(0u, report.SampleChecksum);
            Assert.Greater(report.SampleDroneScore, 0f);
            Assert.IsTrue(report.LatestStructSummary.Contains("Attr=True"));
            Assert.IsTrue(report.LatestStructSummary.Contains("Mode=Research"));
        }

        [Test]
        public void NativeMappingSample_ComputeArenaChecksum_IsDeterministic()
        {
            var first = NativeMappingSample.ComputeArenaChecksum(0x12345678u, 32);
            var second = NativeMappingSample.ComputeArenaChecksum(0x12345678u, 32);

            Assert.AreEqual(first, second);
            Assert.AreEqual(42 ^ 0x5A5A, NativeMappingSample.OnNativeDiagnosticPing(42));
        }
    }
}
