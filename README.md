# Cyber Arena Lab — Android APK Edition

Dự án **Cyber Arena Lab** chạy độc lập trên Android dưới dạng `.apk` (Unity `2022.3 LTS`, URP, C#, IL2CPP, ARM64-v8a), bao gồm đầy đủ: điều khiển cảm ứng di động & HUD tùy biến, gameplay đấu trường 3D tối ưu di động, Aim Assist tích hợp trong mã nguồn gameplay, Anti-Cheat 2 chế độ (**Protected Mode** và **Research Mode**), và module nghiên cứu cấu trúc biên dịch **IL2CPP ARM64**.

> **Trạng thái hiện tại:** Đã hoàn thành triển khai **toàn bộ 6 Phase** (mã nguồn C#, cấu hình Unity LTS + URP + IL2CPP ARM64, bộ unit test EditMode và toàn bộ tài liệu kỹ thuật).

---

## 9 Deliverables của dự án

1. **Unity source project:** Thư mục dự án đầy đủ tại `CyberArenaAndroid/` (10 assembly definitions theo cấu trúc DAG).
2. **Android APK:** Xuất ra `Builds/Android/CyberArenaLab-arm64-protected.apk` và `Builds/Android/CyberArenaLab-arm64-research.apk` bằng Unity 2022.3 LTS qua [AndroidApkBuilder.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/Editor/AndroidApkBuilder.cs).
3. **IL2CPP build configuration:** [ProjectSettings.asset](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/ProjectSettings/ProjectSettings.asset), [AndroidBuildProfile.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/Editor/AndroidBuildProfile.cs), [link.xml](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/link.xml).
4. **README:** Tài liệu này ([README.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/README.md)).
5. **Architecture documentation:** [docs/ARCHITECTURE.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/ARCHITECTURE.md) và [docs/PHASE_PLAN.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/PHASE_PLAN.md).
6. **Anti-Cheat documentation:** [docs/ANTI_CHEAT.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/ANTI_CHEAT.md).
7. **Aim Assist documentation:** [docs/AIM_ASSIST.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/AIM_ASSIST.md).
8. **Metadata research guide:** [docs/METADATA_RESEARCH_GUIDE.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/METADATA_RESEARCH_GUIDE.md).
9. **Test cases:** [docs/TEST_CASES.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/TEST_CASES.md) và bộ NUnit EditMode tests trong `Assets/Tests/EditMode/`.

---

## Cấu trúc thư mục dự án

```text
CyberArenaAndroid/
├── Assets/
│   ├── Scenes/ArenaMain.unity
│   ├── Scripts/
│   │   ├── Core/              # Config, Contracts, ServiceRegistry, EventBus, Bootstrapper
│   │   ├── Performance/       # ObjectPool, GameObjectPool, FrameTiming monitor, Quality, LOD
│   │   ├── MobileInput/       # VirtualJoystick, TouchLookPad, ActionButtons, HUD Layout & Sensitivity
│   │   ├── Gameplay/          # PlayerController, WeaponController, PooledProjectile, TargetBots
│   │   ├── AimAssist/         # AimAssistProcessor, VisibilityChecker, TargetRegistry, ConfigStore
│   │   ├── AntiCheat/         # Movement, Combat, AimBehavior, Integrity, RuntimeAnomaly, Logger
│   │   ├── IL2CPPResearch/    # Class/Struct/Generic/Interface/Attribute/NativeMapping targets
│   │   ├── App/               # ArenaBootstrap composition root + in-game Lab Settings UI
│   │   └── Editor/            # AndroidApkBuilder & AndroidAssetOptimizationRules (ASTC 6x6)
│   ├── Settings/              # CyberArenaGameConfig & URP_Mobile Low/Medium/High
│   ├── Shaders/               # CyberArenaMobileLit.shader (URP Mobile)
│   ├── Tests/EditMode/        # 8 NUnit test suites
│   └── link.xml               # Bảo toàn metadata nghiên cứu IL2CPP
├── Packages/manifest.json
├── ProjectSettings/
└── docs/
```

---

## Yêu cầu môi trường & Hướng dẫn Build APK

1. Cài **Unity Hub** và **Unity `2022.3.55f1` LTS** (hoặc 2022.3 LTS tương đương) kèm module **Android Build Support** (Android SDK, NDK, OpenJDK, IL2CPP).
2. Mở thư mục `C:\Users\Admin\.gemini\antigravity\scratch\CyberArenaAndroid` bằng Unity Hub.
   - *Lưu ý lần mở đầu:* Nếu Unity báo cần gán lại script cho các file `Assets/Settings/URP_Mobile_*.asset`, hãy tạo hoặc gán lại `UniversalRendererData` và `UniversalRenderPipelineAsset` trong `Assets/Settings/` tại `Project Settings > Graphics` và `Quality`.
3. Chạy Unit Tests: **Window > General > Test Runner > EditMode > Run All**.
4. Build APK từ Editor Menu:
   - **Protected Mode:** `CyberArena > Build > Build Android APK (Protected Mode)` -> `Builds/Android/CyberArenaLab-arm64-protected.apk`
   - **Research Mode:** `CyberArena > Build > Build Android APK (Research Mode)` -> `Builds/Android/CyberArenaLab-arm64-research.apk`
5. Hoặc Build từ CLI (Unity Batchmode):
```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.55f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\Admin\.gemini\antigravity\scratch\CyberArenaAndroid" `
  -buildTarget Android `
  -executeMethod CyberArena.Editor.AndroidApkBuilder.BuildResearchFromCli `
  -logFile "Builds\Android\build-research.log"
```
Thay `BuildResearchFromCli` bằng `BuildProtectedFromCli` để xuất bản **Protected Mode**.

### Cách 3: Build APK trên Cloud bằng GitHub Actions (GameCI)
Nếu máy hiện tại chưa cài Unity Editor/Android SDK, xem hướng dẫn từng bước tại [docs/CLOUD_BUILD_GUIDE.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/CLOUD_BUILD_GUIDE.md) để dùng 2 workflow trong `.github/workflows/`.
