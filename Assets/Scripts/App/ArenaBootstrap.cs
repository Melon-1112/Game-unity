using System;
using CyberArena.AimAssist;
using CyberArena.AntiCheat;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using CyberArena.Gameplay;
using CyberArena.IL2CPPResearch;
using CyberArena.MobileInput;
using CyberArena.Performance;
using UnityEngine;

namespace CyberArena.App
{
    /// <summary>
    /// Full application composition root for Cyber Arena Lab (Phases 1-6).
    /// Wires platform bootstrap, mobile touchscreen controls, 3D arena gameplay,
    /// gameplay Aim Assist, Anti-Cheat validators, performance monitoring, and IL2CPP research.
    /// </summary>
    public sealed class ArenaBootstrap : MonoBehaviour
    {
        [SerializeField]
        private AndroidPlatformBootstrapper platformBootstrapper;

        [SerializeField]
        private GameConfig gameConfig;

        [SerializeField]
        private bool showStatusOverlay = true;

        private QualitySettingsController qualityController;
        private MobilePerformanceMonitor performanceMonitor;
        private MobileInputController mobileInputController;
        private AimAssistTargetRegistry targetRegistry;
        private AimAssistConfigStore aimAssistConfigStore;
        private AimAssistProcessor aimAssistProcessor;
        private ArenaWorldBuilder.ArenaWorldHandle worldHandle;
        private AntiCheatManager antiCheatManager;
        private Il2CppResearchHost researchHost;

        private bool showSettingsPanel;
        private GUIStyle overlayStyle;
        private GUIStyle panelStyle;
        private GUIStyle buttonStyle;

        public ServiceRegistry Services { get; private set; }
        public EventBus Events { get; private set; }
        public SecurityRuntimeMode ActiveSecurityMode =>
            platformBootstrapper != null ? platformBootstrapper.ActiveSecurityMode : SecurityRuntimeMode.Protected;

        private void Awake()
        {
            if (platformBootstrapper == null)
            {
                platformBootstrapper = GetComponent<AndroidPlatformBootstrapper>();
            }

            if (platformBootstrapper == null)
            {
                platformBootstrapper = gameObject.AddComponent<AndroidPlatformBootstrapper>();
            }

            platformBootstrapper.InitializePlatform(gameConfig);

            Services = new ServiceRegistry();
            Events = new EventBus();

            Services.Register(platformBootstrapper);
            Services.Register(Events);
            if (gameConfig != null)
            {
                Services.Register(gameConfig);
            }

            RegisterPhaseSubsystems();

            if (gameConfig != null)
            {
                showStatusOverlay = gameConfig.ShowBootstrapDiagnosticsOverlay;
            }

            Events.Publish(new ArenaBootstrappedEvent(
                platformBootstrapper.ActiveSecurityMode,
                qualityController != null ? qualityController.CurrentTier : platformBootstrapper.AppliedQualityTier,
                qualityController != null ? qualityController.CurrentTargetFrameRate : platformBootstrapper.AppliedTargetFrameRate,
                DateTime.UtcNow));
        }

        private void OnDestroy()
        {
            targetRegistry?.Clear();
            Events?.Clear();
            Services?.Clear();
        }

        private void RegisterPhaseSubsystems()
        {
            // Phase 2: Performance monitor & quality tier controller
            var defaultTier = gameConfig != null ? gameConfig.DefaultQualityTier : QualityTier.Medium;
            var defaultFps = gameConfig != null ? gameConfig.TargetFrameRate : 60;
            qualityController = new QualitySettingsController(defaultTier, defaultFps);
            performanceMonitor = gameObject.AddComponent<MobilePerformanceMonitor>();
            Services.Register(qualityController);
            Services.Register<IPerformanceMetricsProvider>(performanceMonitor);

            // Phase 2: Mobile touchscreen controls & configurable HUD
            mobileInputController = MobileHudBuilder.BuildHud(transform);
            Services.Register<IMobileInputSource>(mobileInputController);

            // Phase 4: Gameplay Aim Assist
            targetRegistry = new AimAssistTargetRegistry();
            aimAssistConfigStore = new AimAssistConfigStore();
            aimAssistProcessor = new AimAssistProcessor(
                targetRegistry,
                new PhysicsVisibilityChecker(),
                aimAssistConfigStore.LoadOrDefault());
            Services.Register(targetRegistry);
            Services.Register<IAimAssistProcessor>(aimAssistProcessor);

            // Phase 3: 3D Arena gameplay, weapons & target bots
            worldHandle = ArenaWorldBuilder.BuildArenaWorld(
                mobileInputController,
                aimAssistProcessor,
                Events,
                target => targetRegistry.Register(target));
            Services.Register(worldHandle.PlayerController);
            Services.Register(worldHandle.WeaponController);

            // Phase 5: Anti-Cheat (Protected Mode vs. Research Mode)
            antiCheatManager = gameObject.AddComponent<AntiCheatManager>();
            antiCheatManager.Initialize(
                Events,
                platformBootstrapper.ActiveSecurityMode,
                worldHandle.PlayerController.ApplyAuthoritativeCorrection);
            worldHandle.WeaponController.SetShotAuthorizer(antiCheatManager.AuthorizeShot);
            Services.Register(antiCheatManager);

            // Phase 6: IL2CPP ARM64 research host
            researchHost = new Il2CppResearchHost();
            researchHost.RunDiagnostics(platformBootstrapper.ActiveSecurityMode);
            Services.Register(researchHost);
        }

        private void OnGUI()
        {
            if (!showStatusOverlay || platformBootstrapper == null)
            {
                return;
            }

            EnsureGuiStyles();

            var perf = performanceMonitor != null ? performanceMonitor.LatestSnapshot : default;
            var weapon = worldHandle?.WeaponController;
            var weaponText = weapon != null
                ? $"{weapon.ActiveWeapon.DisplayName} | Ammo: {weapon.CurrentAmmo}/{weapon.ActiveWeapon.MagazineSize}" +
                  (weapon.IsReloading ? " (Reloading)" : string.Empty) +
                  $" | Pool: {weapon.ActiveProjectileCount}/{weapon.PooledProjectileCount}"
                : "Weapon: N/A";

            var assistTarget = aimAssistProcessor != null && aimAssistProcessor.LastEvaluatedTarget.TargetId != 0
                ? $"Lock Bot #{aimAssistProcessor.LastEvaluatedTarget.TargetId} ({aimAssistProcessor.LastEvaluatedTarget.Distance:0.0}m)"
                : "Idle";

            var violations = antiCheatManager != null && antiCheatManager.EventLogger != null
                ? antiCheatManager.EventLogger.ViolationCount
                : 0;

            var tier = qualityController != null ? qualityController.CurrentTier : platformBootstrapper.AppliedQualityTier;
            var hudText =
                $"Cyber Arena Lab | Mode: {platformBootstrapper.ActiveSecurityMode} | Quality: {tier}\n" +
                $"FPS: {perf.Fps:0.0} ({perf.FrameTimeMs:0.1} ms) | CPU: {perf.CpuFrameTimeMs:0.1} ms | GPU: {perf.GpuFrameTimeMs:0.1} ms | Heap: {perf.ManagedHeapMb:0.1} MB\n" +
                $"{weaponText}\n" +
                $"AimAssist: {assistTarget} | AntiCheat Violations: {violations}";

            GUI.Box(new Rect(18f, 18f, 700f, 114f), hudText, overlayStyle);

            var toggleLabel = showSettingsPanel ? "Close Lab Settings" : "Lab Settings";
            if (GUI.Button(new Rect(Screen.width - 210f, 18f, 190f, 44f), toggleLabel, buttonStyle))
            {
                showSettingsPanel = !showSettingsPanel;
            }

            if (showSettingsPanel)
            {
                DrawSettingsPanel();
            }
        }

        private void DrawSettingsPanel()
        {
            var panelWidth = Mathf.Min(560f, Screen.width - 40f);
            var panelHeight = Mathf.Min(580f, Screen.height - 90f);
            var rect = new Rect(Screen.width - panelWidth - 20f, 72f, panelWidth, panelHeight);

            GUI.Box(rect, string.Empty, panelStyle);
            GUILayout.BeginArea(new Rect(rect.x + 14f, rect.y + 12f, rect.width - 28f, rect.height - 24f));

            GUILayout.Label($"Cyber Arena Lab — {platformBootstrapper.ActiveSecurityMode} Mode");

            DrawQualityControls();
            DrawSensitivityControls();
            DrawAimAssistControls();
            DrawHudLayoutControls();
            DrawResearchAndSecuritySummary();

            GUILayout.EndArea();
        }

        private void DrawQualityControls()
        {
            if (qualityController == null)
            {
                return;
            }

            GUILayout.Space(6f);
            GUILayout.Label($"Quality Tier: {qualityController.CurrentTier} | Target FPS: {qualityController.CurrentTargetFrameRate}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Low")) qualityController.ApplyQualityTier(QualityTier.Low);
            if (GUILayout.Button("Medium")) qualityController.ApplyQualityTier(QualityTier.Medium);
            if (GUILayout.Button("High")) qualityController.ApplyQualityTier(QualityTier.High);
            if (GUILayout.Button("30 FPS")) qualityController.ApplyTargetFrameRate(30);
            if (GUILayout.Button("60 FPS")) qualityController.ApplyTargetFrameRate(60);
            GUILayout.EndHorizontal();
        }

        private void DrawSensitivityControls()
        {
            if (mobileInputController == null)
            {
                return;
            }

            var sens = mobileInputController.Sensitivity;
            GUILayout.Space(6f);
            GUILayout.Label($"Touch Look Sens X: {sens.LookSensitivityX:0.00} | Y: {sens.LookSensitivityY:0.00} | Deadzone: {sens.JoystickDeadzone:0.00}");
            sens.LookSensitivityX = GUILayout.HorizontalSlider(sens.LookSensitivityX, 0.05f, 1.0f);
            sens.LookSensitivityY = GUILayout.HorizontalSlider(sens.LookSensitivityY, 0.05f, 1.0f);

            GUILayout.BeginHorizontal();
            sens.InvertY = GUILayout.Toggle(sens.InvertY, "Invert Y");
            if (GUILayout.Button("Save Sensitivity"))
            {
                mobileInputController.SaveSensitivity(sens);
            }
            GUILayout.EndHorizontal();

            mobileInputController.Sensitivity = sens;
        }

        private void DrawAimAssistControls()
        {
            if (aimAssistProcessor == null)
            {
                return;
            }

            var cfg = aimAssistProcessor.Config;
            GUILayout.Space(6f);
            cfg.Enabled = GUILayout.Toggle(cfg.Enabled, $"Aim Assist Enabled (FOV: {cfg.AimFovDegrees:0} deg, Str: {cfg.AimStrength:0.00}, Dist: {cfg.MaxDistance:0}m)");
            cfg.AimFovDegrees = GUILayout.HorizontalSlider(cfg.AimFovDegrees, 4f, 30f);
            cfg.AimStrength = GUILayout.HorizontalSlider(cfg.AimStrength, 0f, 1f);

            GUILayout.BeginHorizontal();
            cfg.RequireLineOfSight = GUILayout.Toggle(cfg.RequireLineOfSight, "Visibility Check");
            if (GUILayout.Button("Save Aim Assist"))
            {
                cfg = aimAssistConfigStore.Save(cfg);
            }
            GUILayout.EndHorizontal();

            aimAssistProcessor.Config = cfg;
        }

        private void DrawHudLayoutControls()
        {
            if (mobileInputController == null || mobileInputController.LayoutManager == null)
            {
                return;
            }

            var mgr = mobileInputController.LayoutManager;
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            var editLabel = mgr.IsEditMode ? "Exit HUD Edit" : "Edit HUD Layout";
            if (GUILayout.Button(editLabel))
            {
                mobileInputController.SetHudEditMode(!mgr.IsEditMode);
            }

            if (GUILayout.Button("Save HUD"))
            {
                mgr.CaptureAndSave();
                mobileInputController.SetHudEditMode(false);
            }

            if (GUILayout.Button("Reset HUD"))
            {
                mgr.ResetToDefault();
                mobileInputController.SetHudEditMode(false);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawResearchAndSecuritySummary()
        {
            GUILayout.Space(6f);
            if (researchHost != null)
            {
                var rep = researchHost.LatestReport;
                GUILayout.Label($"IL2CPP Research: {rep.AssemblyName} | Types: {rep.ExportedTypeCount} | Checksum: 0x{rep.SampleChecksum:X8}");
            }

            if (antiCheatManager != null && antiCheatManager.EventLogger != null)
            {
                var recent = antiCheatManager.EventLogger.GetRecentEvents(3);
                GUILayout.Label($"Recent Security Events ({recent.Length}):");
                for (var i = 0; i < recent.Length; i++)
                {
                    var evt = recent[i];
                    var detailText = platformBootstrapper.ActiveSecurityMode == SecurityRuntimeMode.Research
                        ? evt.Detail
                        : "(Protected Mode detail redacted)";
                    GUILayout.Label($"[{evt.Severity}] {evt.Code}: {detailText}");
                }
            }
        }

        private void EnsureGuiStyles()
        {
            if (overlayStyle == null)
            {
                overlayStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 18,
                    normal = { textColor = Color.white }
                };
            }

            if (panelStyle == null)
            {
                panelStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 16
                };
            }

            if (buttonStyle == null)
            {
                buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold
                };
            }
        }
    }
}
