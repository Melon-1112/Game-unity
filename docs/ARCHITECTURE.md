# Kiến trúc Android — Cyber Arena Lab

## 1. Mục tiêu hệ thống & Ngưỡng phần cứng mục tiêu

**Cyber Arena Lab** là dự án game bắn súng góc nhìn thứ nhất/đấu trường 3D chạy độc lập trên Android (standalone `.apk`), được thiết kế như một môi trường nghiên cứu kỹ thuật phần mềm hợp pháp cho:
1. Điều khiển cảm ứng di động (Touchscreen Mobile Controls & Configurable HUD).
2. Aim Assist tích hợp trực tiếp trong gameplay code của dự án.
3. Hệ thống Anti-Cheat tích hợp hai chế độ vận hành: **Protected Mode** và **Research Mode**.
4. Nghiên cứu cấu trúc biên dịch **IL2CPP ARM64-v8a** (`global-metadata.dat` và `libil2cpp.so`) trên chính APK do dự án tạo ra.

### Ngưỡng phần cứng & Nền tảng mục tiêu
- **Engine**: Unity 2022.3 LTS (`2022.3.55f1`), Universal Render Pipeline (URP `14.0.11`).
- **Ngôn ngữ & Scripting Backend**: C# biên dịch qua **IL2CPP**, kiến trúc **ARM64-v8a** (`AndroidArchitecture.ARM64`).
- **Android API**: Min SDK `24` (Android 7.0), Target SDK `34` (Android 14).
- **Hướng màn hình**: Landscape-only (`LandscapeLeft` / `LandscapeRight`), có xử lý `Screen.safeArea`.
- **Thiết bị phổ thông mục tiêu**: Điện thoại Android tầm trung (RAM 4 GB+, Snapdragon 6xx/7xx hoặc tương đương), mục tiêu ổn định **60 FPS** (hoặc fallback **30–45 FPS** trên Low tier), ngân sách frame ≤ 16.6 ms, không cấp phát GC trong hot path bắn/di chuyển.

### Ranh giới an toàn & đạo đức nghiên cứu
- Toàn bộ mã nguồn, metadata, lớp thử nghiệm IL2CPP và công cụ phân tích chỉ áp dụng cho **APK do chính dự án Cyber Arena Lab biên dịch**.
- Không tạo offset giả, không triển khai bypass Anti-Cheat và không can thiệp vào game hoặc ứng dụng của bên thứ ba.

---

## 2. Kiến trúc Assembly (`asmdef`) & Đồ thị phụ thuộc (DAG)

Dự án chia thành các Assembly Definition độc lập theo cấu trúc **Directed Acyclic Graph (DAG)** để:
- Tránh vòng lặp phụ thuộc (circular dependency).
- Tăng tốc độ biên dịch tăng dần (incremental compile) và tối ưu IL2CPP code stripping.
- Cô lập mã `UnityEditor` khỏi runtime APK build.

```mermaid
flowchart TD
    App["CyberArena.App (Composition Root)"]
    Core["CyberArena.Core (Contracts, Config, EventBus, ServiceRegistry)"]
    Editor["CyberArena.Editor (AndroidApkBuilder - Editor Only)"]
    Tests["CyberArena.Tests.EditMode (NUnit - Editor Only)"]

    MobileInput["CyberArena.MobileInput (Phase 2)"]
    Performance["CyberArena.Performance (Phase 2/3)"]
    Gameplay["CyberArena.Gameplay (Phase 3)"]
    AimAssist["CyberArena.AimAssist (Phase 4)"]
    AntiCheat["CyberArena.AntiCheat (Phase 5)"]
    Research["CyberArena.IL2CPPResearch (Phase 6)"]

    App --> Core
    App --> MobileInput
    App --> Performance
    App --> Gameplay
    App --> AimAssist
    App --> AntiCheat
    App --> Research

    MobileInput --> Core
    Performance --> Core
    Gameplay --> Core
    AimAssist --> Core
    AntiCheat --> Core
    Research --> Core

    Editor --> Core
    Tests --> Core
```

### Trạng thái triển khai theo từng Assembly
- **Tất cả các Assembly (Phases 1–6) đều đã được triển khai đầy đủ**:
  - `CyberArena.Core`: `RuntimeMode`, `GameConfig`, `ServiceRegistry`, `EventBus`, `AndroidPlatformBootstrapper` và toàn bộ contracts.
  - `CyberArena.Performance`: `ObjectPool<T>`, `GameObjectPool<T>`, `MobilePerformanceMonitor`, `QualitySettingsController`, `ProceduralLodConfigurator`.
  - `CyberArena.MobileInput`: `VirtualJoystick`, `TouchLookPad`, `TouchActionButton`, `HudLayoutElement`, `HudLayoutManager`, `SensitivitySettingsStore`, `MobileInputController`, `MobileHudBuilder`, `SafeAreaFitter`.
  - `CyberArena.Gameplay`: `ArenaPlayerController`, `WeaponController`, `WeaponDefinition`, `PooledProjectile`, `ArenaTargetBot`, `ArenaWorldBuilder`, `GameplayEvents`.
  - `CyberArena.AimAssist`: `AimAssistProcessor`, `AimAssistTargetRegistry`, `PhysicsVisibilityChecker`, `AimAssistConfigStore`.
  - `CyberArena.AntiCheat`: `AntiCheatManager`, `MovementValidator`, `CombatValidator`, `AimBehaviorAnalyzer`, `IntegrityChecker`, `RuntimeAnomalyDetector`, `SecurityEventLogger`.
  - `CyberArena.IL2CPPResearch`: `ResearchSymbolAttribute`, `IResearchContracts`, `ResearchTelemetryStruct`, `ResearchEntityHierarchy`, `ResearchRingBuffer<T>`, `NativeMappingSample`, `Il2CppResearchHost`.
  - `CyberArena.App`: `ArenaBootstrap` (Composition Root + bảng `Lab Settings` / Telemetry / Research Viewer).
  - `CyberArena.Editor`: `AndroidBuildProfile`, `AndroidApkBuilder`, `AndroidAssetOptimizationRules`.
  - `CyberArena.Tests.EditMode`: 8 bộ test NUnit (`EventBusTests`, `ServiceRegistryTests`, `CoreContractsTests`, `ObjectPoolTests`, `MobileInputConfigTests`, `AimAssistProcessorTests`, `AntiCheatValidatorsTests`, `Il2CppResearchTests`).

---

## 3. Thiết kế các phân hệ chính

### 3.1. Android Platform & URP Mobile Pipeline (Phase 1 & Tối ưu hiệu năng)
- **Khởi tạo nền tảng** ([AndroidPlatformBootstrapper.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/Core/AndroidPlatformBootstrapper.cs)):
  - Khóa hướng màn hình ngang (`LandscapeLeft` / `LandscapeRight`), tắt xoay dọc.
  - Tắt VSync (`QualitySettings.vSyncCount = 0`) để `Application.targetFrameRate` kiểm soát nhịp khung hình (mặc định 60 FPS).
  - Giữ màn hình luôn sáng (`SleepTimeout.NeverSleep`) và đọc `Screen.safeArea` cho các máy có notch/camera đục lỗ.
- **Đồ họa & URP 3 bậc chất lượng**:
  - `URP_Mobile_Low.asset`: MSAA tắt (1x), Render Scale `0.75`, bóng đổ `512`, khoảng cách bóng `25 m`, SRP Batcher bật.
  - `URP_Mobile_Medium.asset` (Mặc định Android): MSAA `2x`, Render Scale `0.90`, bóng đổ `1024`, khoảng cách bóng `40 m`, SRP Batcher bật.
  - `URP_Mobile_High.asset`: MSAA `4x`, Render Scale `1.00`, bóng đổ `2048`, khoảng cách bóng `60 m`, SRP Batcher bật.
- **Graphics API & Tài nguyên di động**:
  - Thứ tự ưu tiên: **OpenGLES3** trước, **Vulkan** kế tiếp (ổn định rộng trên Android phổ thông).
  - Định dạng nén texture mặc định trên Android: **ASTC** (`Android` compression format), giảm dung lượng VRAM và băng thông bộ nhớ.
  - Bật `mobileMTRendering` và `Incremental GC`.
  - Chiến lược **Object Pooling** (`IObjectPool<T>` / `IPoolable`), **LOD Group** cho nhân vật/vật cản và **FPS + CPU/GPU `FrameTimingManager`** (`IPerformanceMetricsProvider`) sẽ hoàn thiện ở Phase 2–3.

### 3.2. Mobile Controls & Configurable HUD Architecture (Phase 2)
- Đầu vào cảm ứng tách khỏi logic gameplay thông qua contract `IMobileInputSource`:
  - **Virtual Joystick** (vùng trái màn hình, hỗ trợ floating/fixed origin và `JoystickDeadzone`).
  - **Camera Touch Drag** (vùng phải màn hình, đa chạm độc lập theo `fingerId`, lọc chạm nằm ngoài HUD button).
  - **Nút hành động**: Fire, Jump, Crouch, Reload, Weapon Switch.
  - **Configurable HUD Layout**: Chuẩn hóa tọa độ theo tỷ lệ màn hình + `Screen.safeArea` thông qua `HudLayoutProfile` (`HudElementLayout[]`), lưu/đọc JSON trong `Application.persistentDataPath`.
  - **Sensitivity Settings**: `ControlSensitivityConfig` tách riêng `LookSensitivityX`, `LookSensitivityY`, `AimDownSightsMultiplier`, `InvertY`.

### 3.3. Gameplay-Driven Aim Assist Pipeline (Phase 4)
Toàn bộ Aim Assist được thực thi **bên trong mã nguồn gameplay** (`IAimAssistProcessor` & `IAimAssistTarget`), không dùng module ngoài:
1. **Target Selection**: Quét danh sách `IAimAssistTarget` đang hoạt động trong bán kính `MaxDistance` và góc lệch tâm ngắm ≤ `AimFovDegrees`.
2. **Visibility Check**: Raycast từ vị trí camera tới `GetAimPoint()` qua layer `Obstacle` (`Layer 8`) để đảm bảo không khóa mục tiêu xuyên tường.
3. **Target Switching Hysteresis**: Áp dụng `TargetSwitchCooldownSeconds` và điểm ưu tiên góc/khoảng cách để tránh giật tâm qua lại khi hai mục tiêu cắt ngang nhau.
4. **Aim Slowdown**: Giảm tốc độ xoay từ `LookDelta` bằng `SlowdownFactor` khi tâm ngắm đi vào vùng `AimFovDegrees` của mục tiêu hợp lệ.
5. **Aim Tracking**: Tính góc bù quay nhẹ (`RotationalCorrectionDegrees`) theo vận tốc mục tiêu `GetVelocity()` và `AimStrength` / `TrackingStrength`, chỉ kích hoạt khi có chuyển động tay hoặc trạng thái ngắm hợp lệ.

### 3.4. Anti-Cheat Architecture: Protected Mode vs. Research Mode (Phase 5)
Hệ thống Anti-Cheat dùng tập hợp `ISecurityValidator` độc lập, đẩy sự kiện chuẩn hóa `SecurityEvent` vào `ISecurityEventSink`:

| Thành phần | Chức năng kiểm tra | Protected Mode (`CYBER_ARENA_PROTECTED`) | Research Mode (`CYBER_ARENA_RESEARCH`) |
| --- | --- | --- | --- |
| **Movement Validation** | Kiểm tra vận tốc ngang, dịch chuyển tức thời (teleport), nhảy bất thường dựa trên `FixedDeltaTime = 0.02s` | Ghi nhận + kẹp/rollback vị trí bất hợp lệ | Ghi nhận đầy đủ telemetry để phân tích ngưỡng, không chặn chuyển động |
| **Combat Validation** | Kiểm tra tốc độ bắn (fire rate), đạn khả dụng, thời gian nạp đạn, tính hợp lệ tia bắn/hit | Từ chối phát bắn/sát thương vi phạm + phát `Violation` | Ghi log chi tiết sai lệch timing, vẫn cho phép quan sát hành vi |
| **Aim Behavior Analysis** | Phân tích gia tốc góc bất thường, snap góc tức thời, mẫu khóa tâm không tự nhiên | Đánh dấu cảnh báo/vi phạm khi vượt ngưỡng liên tiếp | Xuất chuỗi mẫu góc để đối chiếu với Aim Assist hợp lệ |
| **Integrity Checking** | Kiểm tra chữ ký APK / cờ debuggable / tính toàn vẹn cấu hình runtime trên Android | Báo `Critical` khi phát hiện thay đổi bất thường | Ghi nhận trạng thái môi trường nghiên cứu |
| **Runtime Anomaly Detection** | Theo dõi sai lệch `Time.timeScale`, chênh lệch đồng hồ đơn điệu (`realtimeSinceStartup` vs `Time.time`) | Kích hoạt cảnh báo và khôi phục `timeScale` | Ghi log bất thường vào JSONL + overlay |
| **Security Event Logging** | Ring buffer trong RAM + file log JSONL + bảng sự kiện trên màn hình | Lưu log nội bộ an toàn, không lộ chi tiết debug nhạy cảm | Mở đầy đủ bảng sự kiện real-time và xuất file dễ đọc |

### 3.5. IL2CPP ARM64 Research Architecture (Phase 6)
Khi biên dịch Android bằng **IL2CPP ARM64**:
- Mã C# được chuyển đổi sang C++ qua `il2cpp.exe` rồi biên dịch bằng Android NDK thành thư viện native **`lib/arm64-v8a/libil2cpp.so`**.
- Toàn bộ mô tả kiểu, chuỗi, field, method signature, generic definitions và custom attributes được đóng gói trong **`assets/bin/Data/Managed/Metadata/global-metadata.dat`**.
- Phase 6 sẽ tạo assembly chuyên biệt `CyberArena.IL2CPPResearch` chứa các mẫu thiết kế rõ ràng để sinh viên/nhà nghiên cứu đối chiếu trực tiếp giữa mã nguồn C# và dữ liệu trong APK:
  - **Classes & Structs** (kèm layout memory, reference vs. value type).
  - **Fields & Properties** (backing fields, static fields, `[SerializeField]`).
  - **Methods** (instance, static, virtual override, devirtualization).
  - **Generic Types** (`GenericPool<T>`, generic constraints và IL2CPP generic sharing).
  - **Interfaces** (interface dispatch table / RGCTX).
  - **Custom Attributes** (ví dụ `[ResearchTagAttribute]`).
  - **Native Method Mapping** (đối chiếu RVA trong `libil2cpp.so` ARM64 ELF với tên phương thức thật của dự án bằng các công cụ như Il2CppDumper / Ghidra / IDA / readelf trên chính APK do dự án tạo ra).

---

## 4. Quy tắc kỹ thuật IL2CPP & AOT

1. **Không dùng `System.Reflection.Emit` hay `dynamic`**: Mọi cơ chế DI (`ServiceRegistry`), event (`EventBus`), pooling đều dùng generics tĩnh tương thích AOT.
2. **Bảo toàn metadata theo chế độ build**:
   - **Protected Mode**: `ManagedStrippingLevel.Medium`, `stripEngineCode = true`, `AndroidCreateSymbols.Disabled`.
   - **Research Mode**: `ManagedStrippingLevel.Minimal`, xuất Public Symbols (`AndroidCreateSymbols.Public`), kết hợp `link.xml` ở Phase 6 để giữ nguyên các kiểu nghiên cứu IL2CPP khỏi bị linker cắt bỏ.
3. **Cách ly Editor API**: Mọi mã tham chiếu `UnityEditor` phải nằm trong `Assets/Scripts/Editor/` với `"includePlatforms": ["Editor"]`.

---

## 5. Ánh xạ 9 Deliverables của dự án

| # | Deliverable theo yêu cầu | Vị trí trong repository | Trạng thái |
| --- | --- | --- | --- |
| 1 | Unity source project | Toàn bộ thư mục gốc `CyberArenaAndroid/` | **Đã hoàn thành** |
| 2 | Android APK (Protected & Research) | `Builds/Android/*.apk` (xuất qua `AndroidApkBuilder` trên Unity 2022.3 LTS) | **Pipeline sẵn sàng (cần Unity Editor để build)** |
| 3 | IL2CPP build configuration | `ProjectSettings/ProjectSettings.asset`, `Assets/Scripts/Editor/AndroidApkBuilder.cs`, `Assets/link.xml` | **Đã hoàn thành** |
| 4 | README | [README.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/README.md) | **Đã hoàn thành** |
| 5 | Architecture documentation | [docs/ARCHITECTURE.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/ARCHITECTURE.md) | **Đã hoàn thành** |
| 6 | Anti-Cheat documentation | [docs/ANTI_CHEAT.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/ANTI_CHEAT.md) | **Đã hoàn thành** |
| 7 | Aim Assist documentation | [docs/AIM_ASSIST.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/AIM_ASSIST.md) | **Đã hoàn thành** |
| 8 | Metadata research guide | [docs/METADATA_RESEARCH_GUIDE.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/METADATA_RESEARCH_GUIDE.md) | **Đã hoàn thành** |
| 9 | Test cases | [docs/TEST_CASES.md](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/docs/TEST_CASES.md) + `Assets/Tests/EditMode/` | **Đã hoàn thành** |
