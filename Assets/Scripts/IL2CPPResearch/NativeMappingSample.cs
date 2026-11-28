using System.Runtime.InteropServices;

namespace CyberArena.IL2CPPResearch
{
    public delegate int NativeDiagnosticCallback(int inputCode);

    /// <summary>
    /// Demonstrates deterministic managed-to-ARM64 method mapping, AOT MonoPInvokeCallback
    /// reverse-P/Invoke registration, and Android libc P/Invoke declaration.
    /// </summary>
    [ResearchSymbol("NativeMapping", "Managed and P/Invoke targets for ARM64 symbol/RVA mapping")]
    public static class NativeMappingSample
    {
        /// <summary>
        /// Deterministic loop compiled into a recognizable ARM64 leaf/simple function in libil2cpp.so.
        /// </summary>
        [ResearchSymbol("Method", "Deterministic checksum method for ARM64 disassembly study")]
        public static uint ComputeArenaChecksum(uint seed, int iterations)
        {
            var acc = seed ^ 0x9E3779B9u;
            var count = iterations > 0 ? iterations : 1;
            for (var i = 0; i < count; i++)
            {
                acc = (acc * 1664525u) + 1013904223u + (uint)i;
            }

            return acc;
        }

        [AOT.MonoPInvokeCallback(typeof(NativeDiagnosticCallback))]
        public static int OnNativeDiagnosticPing(int inputCode)
        {
            return inputCode ^ 0x5A5A;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        [DllImport("libc", EntryPoint = "getpid")]
        private static extern int AndroidGetPid();
#endif

        public static int GetHostProcessIdSafe()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                return AndroidGetPid();
            }
            catch
            {
                return -1;
            }
#else
            return 0;
#endif
        }
    }
}
