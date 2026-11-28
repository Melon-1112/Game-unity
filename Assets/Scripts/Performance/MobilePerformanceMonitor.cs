using System;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.Performance
{
    /// <summary>
    /// Samples smoothed FPS, frame time, CPU/GPU timings via FrameTimingManager,
    /// and managed heap usage for mobile performance diagnostics.
    /// </summary>
    public sealed class MobilePerformanceMonitor : MonoBehaviour, IPerformanceMetricsProvider
    {
        private const float SmoothingFactor = 0.1f;

        private readonly FrameTiming[] frameTimings = new FrameTiming[1];
        private float smoothedDeltaSeconds;

        public PerformanceSnapshot LatestSnapshot { get; private set; }

        private void Update()
        {
            Sample(Time.unscaledDeltaTime);
        }

        public void Sample(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            smoothedDeltaSeconds = smoothedDeltaSeconds <= 0f
                ? deltaTime
                : Mathf.Lerp(smoothedDeltaSeconds, deltaTime, SmoothingFactor);

            var fps = smoothedDeltaSeconds > 0.0001f ? 1f / smoothedDeltaSeconds : 0f;
            var frameTimeMs = smoothedDeltaSeconds * 1000f;

            FrameTimingManager.CaptureFrameTimings();
            var captured = FrameTimingManager.GetLatestTimings(1u, frameTimings);

            var cpuMs = captured > 0 ? (float)frameTimings[0].cpuFrameTime : frameTimeMs;
            var gpuMs = captured > 0 ? (float)frameTimings[0].gpuFrameTime : 0f;
            var managedHeapMb = GC.GetTotalMemory(false) / (1024f * 1024f);

            LatestSnapshot = new PerformanceSnapshot(fps, frameTimeMs, cpuMs, gpuMs, managedHeapMb);
        }
    }
}
