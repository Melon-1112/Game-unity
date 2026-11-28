namespace CyberArena.Core.Contracts
{
    /// <summary>
    /// Frame timing and memory snapshot captured for mobile profiling and HUD telemetry.
    /// </summary>
    public readonly struct PerformanceSnapshot
    {
        public float Fps { get; }
        public float FrameTimeMs { get; }
        public float CpuFrameTimeMs { get; }
        public float GpuFrameTimeMs { get; }
        public float ManagedHeapMb { get; }

        public PerformanceSnapshot(
            float fps,
            float frameTimeMs,
            float cpuFrameTimeMs,
            float gpuFrameTimeMs,
            float managedHeapMb)
        {
            Fps = fps;
            FrameTimeMs = frameTimeMs;
            CpuFrameTimeMs = cpuFrameTimeMs;
            GpuFrameTimeMs = gpuFrameTimeMs;
            ManagedHeapMb = managedHeapMb;
        }
    }

    /// <summary>
    /// Contract implemented by the mobile FPS and CPU/GPU FrameTimingManager monitor.
    /// </summary>
    public interface IPerformanceMetricsProvider
    {
        PerformanceSnapshot LatestSnapshot { get; }
        void Sample(float deltaTime);
    }
}
