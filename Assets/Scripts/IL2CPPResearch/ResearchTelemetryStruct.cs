using System.Runtime.InteropServices;

namespace CyberArena.IL2CPPResearch
{
    /// <summary>
    /// Sequential-layout value type used to study struct field offsets, alignment,
    /// and interface boxing behavior in IL2CPP ARM64 builds.
    /// </summary>
    [ResearchSymbol("Struct", "Sequential telemetry struct for IL2CPP field offset inspection")]
    [StructLayout(LayoutKind.Sequential)]
    public struct ResearchTelemetryStruct : IResearchSerializable
    {
        public int Sequence;
        public float VelocityX;
        public float VelocityY;
        public double Timestamp;

        public ResearchTelemetryStruct(int sequence, float velocityX, float velocityY, double timestamp)
        {
            Sequence = sequence;
            VelocityX = velocityX;
            VelocityY = velocityY;
            Timestamp = timestamp;
        }

        public float SpeedMagnitudeSquared()
        {
            return VelocityX * VelocityX + VelocityY * VelocityY;
        }

        public string SerializeSummary()
        {
            return $"Seq={Sequence}, V=({VelocityX:F2},{VelocityY:F2}), T={Timestamp:F3}";
        }
    }
}
