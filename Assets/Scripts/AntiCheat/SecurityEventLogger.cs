using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.AntiCheat
{
    public readonly struct SecurityEventLoggedEvent : IGameEvent
    {
        public SecurityEvent Event { get; }

        public SecurityEventLoggedEvent(SecurityEvent securityEvent)
        {
            Event = securityEvent;
        }
    }

    /// <summary>
    /// Thread-safe security event sink maintaining a bounded ring buffer and optional JSONL file log.
    /// </summary>
    public sealed class SecurityEventLogger : ISecurityEventSink
    {
        private readonly int maxHistory;
        private readonly List<SecurityEvent> history = new List<SecurityEvent>();
        private readonly object gate = new object();
        private readonly EventBus eventBus;
        private readonly string jsonlPath;
        private readonly bool persistToDisk;

        private long nextSequenceId;
        private int violationCount;

        public int ViolationCount
        {
            get
            {
                lock (gate)
                {
                    return violationCount;
                }
            }
        }

        public string LogFilePath => jsonlPath;

        public SecurityEventLogger(
            EventBus bus = null,
            int maxHistoryEntries = 200,
            bool enableDiskLogging = true,
            string customLogPath = null)
        {
            eventBus = bus;
            maxHistory = Math.Max(16, maxHistoryEntries);
            persistToDisk = enableDiskLogging;
            jsonlPath = string.IsNullOrEmpty(customLogPath)
                ? Path.Combine(Application.persistentDataPath, "security_events.jsonl")
                : customLogPath;
        }

        public SecurityEvent Emit(
            SecurityRuntimeMode mode,
            SecurityEventCategory category,
            SecurityEventSeverity severity,
            string code,
            string detail,
            double monotonicTimeSeconds = -1d)
        {
            var seq = Interlocked.Increment(ref nextSequenceId);
            var timestamp = monotonicTimeSeconds >= 0d
                ? monotonicTimeSeconds
                : Time.realtimeSinceStartupAsDouble;

            var evt = new SecurityEvent(seq, timestamp, mode, category, severity, code, detail);
            Record(evt);
            return evt;
        }

        public void Record(in SecurityEvent securityEvent)
        {
            lock (gate)
            {
                if (history.Count >= maxHistory)
                {
                    history.RemoveAt(0);
                }

                history.Add(securityEvent);
                if (securityEvent.Severity >= SecurityEventSeverity.Violation)
                {
                    violationCount++;
                }

                if (persistToDisk && !string.IsNullOrEmpty(jsonlPath))
                {
                    TryAppendJsonLine(securityEvent);
                }
            }

            eventBus?.Publish(new SecurityEventLoggedEvent(securityEvent));
        }

        public SecurityEvent[] GetRecentEvents(int maxCount = 20)
        {
            lock (gate)
            {
                if (history.Count == 0 || maxCount <= 0)
                {
                    return Array.Empty<SecurityEvent>();
                }

                var count = Math.Min(maxCount, history.Count);
                var result = new SecurityEvent[count];
                var startIndex = history.Count - count;
                for (var i = 0; i < count; i++)
                {
                    result[i] = history[startIndex + i];
                }

                return result;
            }
        }

        private void TryAppendJsonLine(in SecurityEvent evt)
        {
            try
            {
                var dir = Path.GetDirectoryName(jsonlPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var line =
                    $"{{\"seq\":{evt.SequenceId},\"t\":{evt.MonotonicTimeSeconds:F3},\"mode\":\"{evt.Mode}\"," +
                    $"\"cat\":\"{evt.Category}\",\"sev\":\"{evt.Severity}\",\"code\":\"{EscapeJson(evt.Code)}\"," +
                    $"\"detail\":\"{EscapeJson(evt.Detail)}\"}}\n";
                File.AppendAllText(jsonlPath, line);
            }
            catch
            {
                // Keep security telemetry non-fatal if filesystem is read-only.
            }
        }

        private static string EscapeJson(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            return raw.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
