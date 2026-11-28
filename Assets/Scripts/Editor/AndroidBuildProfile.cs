using CyberArena.Core;
using UnityEditor;

namespace CyberArena.Editor
{
    /// <summary>
    /// Immutable Android IL2CPP ARM64 build profile defining scripting symbols,
    /// stripping behavior, symbol export, and APK output path.
    /// </summary>
    public sealed class AndroidBuildProfile
    {
        public BuildProfileKind ProfileKind { get; }
        public string DisplayName { get; }
        public string ScriptingDefine { get; }
        public ManagedStrippingLevel StrippingLevel { get; }
        public bool DevelopmentBuild { get; }
        public AndroidCreateSymbols CreateSymbols { get; }
        public string OutputApkRelativePath { get; }

        private AndroidBuildProfile(
            BuildProfileKind profileKind,
            string displayName,
            string scriptingDefine,
            ManagedStrippingLevel strippingLevel,
            bool developmentBuild,
            AndroidCreateSymbols createSymbols,
            string outputApkRelativePath)
        {
            ProfileKind = profileKind;
            DisplayName = displayName;
            ScriptingDefine = scriptingDefine;
            StrippingLevel = strippingLevel;
            DevelopmentBuild = developmentBuild;
            CreateSymbols = createSymbols;
            OutputApkRelativePath = outputApkRelativePath;
        }

        public static AndroidBuildProfile Protected { get; } = new AndroidBuildProfile(
            BuildProfileKind.ProtectedRelease,
            "Protected Mode",
            "CYBER_ARENA_PROTECTED",
            ManagedStrippingLevel.Medium,
            developmentBuild: false,
            AndroidCreateSymbols.Disabled,
            "Builds/Android/CyberArenaLab-arm64-protected.apk");

        public static AndroidBuildProfile Research { get; } = new AndroidBuildProfile(
            BuildProfileKind.ResearchDiagnostic,
            "Research Mode",
            "CYBER_ARENA_RESEARCH",
            ManagedStrippingLevel.Minimal,
            developmentBuild: true,
            AndroidCreateSymbols.Public,
            "Builds/Android/CyberArenaLab-arm64-research.apk");
    }
}
