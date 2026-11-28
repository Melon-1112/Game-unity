using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace CyberArena.Editor
{
    /// <summary>
    /// Automates validation and standalone ARM64 IL2CPP APK builds for Cyber Arena Lab.
    /// Supports both Editor menu triggers and Unity batchmode CLI invocations.
    /// </summary>
    public static class AndroidApkBuilder
    {
        private const string ProtectedDefine = "CYBER_ARENA_PROTECTED";
        private const string ResearchDefine = "CYBER_ARENA_RESEARCH";

        [MenuItem("CyberArena/Build/Validate Android IL2CPP Settings")]
        public static void ValidateSettingsMenu()
        {
            ApplyCommonAndroidPlayerSettings();
            var enabledScenes = GetEnabledScenePaths();
            Debug.Log(
                $"[CyberArena] Android IL2CPP validation passed | Backend={PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android)} | " +
                $"Arch={PlayerSettings.Android.targetArchitectures} | MinSDK={PlayerSettings.Android.minSdkVersion} | " +
                $"Scenes={string.Join(", ", enabledScenes)}");
        }

        [MenuItem("CyberArena/Build/Build Android APK (Protected Mode)")]
        public static void BuildProtectedMenu()
        {
            BuildApk(AndroidBuildProfile.Protected);
        }

        [MenuItem("CyberArena/Build/Build Android APK (Research Mode)")]
        public static void BuildResearchMenu()
        {
            BuildApk(AndroidBuildProfile.Research);
        }

        /// <summary>
        /// Batchmode entry point:
        /// -executeMethod CyberArena.Editor.AndroidApkBuilder.BuildProtectedFromCli
        /// </summary>
        public static void BuildProtectedFromCli()
        {
            BuildFromCli(AndroidBuildProfile.Protected);
        }

        /// <summary>
        /// Batchmode entry point:
        /// -executeMethod CyberArena.Editor.AndroidApkBuilder.BuildResearchFromCli
        /// </summary>
        public static void BuildResearchFromCli()
        {
            BuildFromCli(AndroidBuildProfile.Research);
        }

        public static BuildReport BuildApk(AndroidBuildProfile profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            var scenes = GetEnabledScenePaths();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings. Expected Assets/Scenes/ArenaMain.unity.");
            }

            EnsureAndroidTargetActive();
            ApplyCommonAndroidPlayerSettings();
            ApplyProfileSettings(profile);

            var outputFullPath = Path.GetFullPath(profile.OutputApkRelativePath);
            var outputDirectory = Path.GetDirectoryName(outputFullPath);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = profile.OutputApkRelativePath,
                target = BuildTarget.Android,
                options = profile.DevelopmentBuild
                    ? BuildOptions.Development | BuildOptions.AllowDebugging
                    : BuildOptions.None
            };

            Debug.Log($"[CyberArena] Starting Android IL2CPP ARM64 build ({profile.DisplayName}) -> {profile.OutputApkRelativePath}");
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Android APK build failed ({profile.DisplayName}): Result={summary.result}, Errors={summary.totalErrors}");
            }

            var sizeMb = File.Exists(outputFullPath)
                ? new FileInfo(outputFullPath).Length / (1024f * 1024f)
                : 0f;

            Debug.Log(
                $"[CyberArena] Build succeeded | Mode={profile.DisplayName} | Output={profile.OutputApkRelativePath} | " +
                $"FullPath={outputFullPath} | Size={sizeMb:0.00} MB | Duration={summary.totalTime.TotalSeconds:0.0}s | " +
                $"Backend=IL2CPP | Arch=ARM64");

            return report;
        }

        private static void BuildFromCli(AndroidBuildProfile profile)
        {
            try
            {
                BuildApk(profile);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                else
                {
                    throw;
                }
            }
        }

        private static void EnsureAndroidTargetActive()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                var switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    throw new InvalidOperationException("Failed to switch active build target to Android. Verify Android Build Support is installed.");
                }
            }
        }

        private static void ApplyCommonAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "CyberArenaLab";
            PlayerSettings.productName = "Cyber Arena Lab";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.cyberarenalab.android");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.OpenGLES3,
                GraphicsDeviceType.Vulkan
            });

            PlayerSettings.stripEngineCode = true;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        }

        private static void ApplyProfileSettings(AndroidBuildProfile profile)
        {
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, profile.StrippingLevel);
            EditorUserBuildSettings.androidCreateSymbols = profile.CreateSymbols;

            var existingDefines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
            var updatedDefines = UpdateModeDefine(existingDefines, profile.ScriptingDefine);
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, updatedDefines);
        }

        private static string UpdateModeDefine(string rawDefines, string targetDefine)
        {
            var tokens = string.IsNullOrWhiteSpace(rawDefines)
                ? new List<string>()
                : rawDefines.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(token => token.Trim())
                    .Where(token => !string.IsNullOrEmpty(token))
                    .ToList();

            tokens.RemoveAll(token => token == ProtectedDefine || token == ResearchDefine);
            if (!tokens.Contains(targetDefine))
            {
                tokens.Add(targetDefine);
            }

            return string.Join(";", tokens);
        }

        private static string[] GetEnabledScenePaths()
        {
            return EditorBuildSettings.scenes
                .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
                .Select(scene => scene.path)
                .ToArray();
        }
    }
}
