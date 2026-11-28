# Bộ Test Cases — Cyber Arena Lab (Android APK)

Tài liệu này tổng hợp danh sách test cases bao phủ toàn bộ 6 Phase: Unit Tests tự động (EditMode) và Kiểm thử tích hợp/thiết bị Android thật.

---

## Phần A: Unit Tests tự động (`Assets/Tests/EditMode/`)

| ID | Suite | Nội dung kiểm thử | Trạng thái |
| --- | --- | --- | --- |
| **TC-01** | `EventBusTests` | `Publish` truyền đúng payload tới subscriber | Đã cài đặt |
| **TC-02** | `EventBusTests` | `Unsubscribe` ngừng nhận sự kiện và an toàn khi tự hủy đăng ký trong lúc `Publish` | Đã cài đặt |
| **TC-03** | `ServiceRegistryTests` | `Register`/`Resolve`/`TryResolve`, chặn trùng lặp trừ khi `allowOverride = true`, `Clear` | Đã cài đặt |
| **TC-04** | `CoreContractsTests` | `GameConfig.ResolveActiveSecurityMode()`, `AimAssistConfig.CreateDefault()`, `SecurityEvent` | Đã cài đặt |
| **TC-05** | `ObjectPoolTests` | `Prewarm`, `Rent`, `Return`, gọi `IPoolable`, chống trả trùng (`double-return`) | Đã cài đặt |
| **TC-06** | `MobileInputConfigTests` | `SensitivitySettingsStore.Clamp`, lưu/đọc JSON, `HudLayoutManager` default profile & JSON persistence | Đã cài đặt |
| **TC-07** | `AimAssistProcessorTests` | Lọc `MaxDistance` & `AimFovDegrees`, `Visibility Check`, `Aim Slowdown`, `Aim Tracking`, `TargetSwitchCooldown` | Đã cài đặt |
| **TC-08** | `AntiCheatValidatorsTests` | `MovementValidator` (teleport/speed + rollback ở Protected vs log-only ở Research) | Đã cài đặt |
| **TC-09** | `AntiCheatValidatorsTests` | `CombatValidator` (fire rate, empty mag, origin desync: chặn ở Protected vs cho phép quan sát ở Research) | Đã cài đặt |
| **TC-10** | `AntiCheatValidatorsTests` | `AimBehaviorAnalyzer` (miễn trừ Aim Assist hợp lệ, cảnh báo snap bất thường) & `RuntimeAnomalyDetector` | Đã cài đặt |
| **TC-11** | `Il2CppResearchTests` | `Il2CppResearchHost.RunDiagnostics` kiểm chứng struct, hierarchy, generic instantiations, attribute & checksum | Đã cài đặt |

---

## Phần B: Kiểm thử trên thiết bị Android thật (APK Integration QA)

| ID | Phân hệ | Kịch bản kiểm thử | Kết quả mong đợi |
| --- | --- | --- | --- |
| **TC-12** | **Platform & Orientation** | Cài APK lên máy Android, xoay máy 90° / 180° / dựng đứng | Game khóa hướng **Landscape** (`LandscapeLeft`/`Right`), không xoay dọc, HUD nằm gọn trong `Screen.safeArea` |
| **TC-13** | **Mobile Controls** | Dùng ngón trái kéo Virtual Joystick, ngón phải vuốt TouchLookPad, nhấn Fire/Jump/Crouch/Reload/Swap cùng lúc | Đa chạm mượt mà, nhân vật di chuyển + xoay camera + bắn/nhảy/ngồi/nạp đạn/đổi súng đồng thời |
| **TC-14** | **Configurable HUD** | Mở `Settings > Edit HUD Layout`, kéo Fire Button và Joystick sang vị trí mới, nhấn `Save Layout`, khởi động lại app | Vị trí mới được lưu vào `hud_layout.json` và khôi phục chính xác sau khi mở lại |
| **TC-15** | **Sensitivity Settings** | Thay đổi `Look Sensitivity X/Y`, bật `Invert Y` | Tốc độ xoay camera và chiều trục Y thay đổi tức thì và lưu sau khi tắt app |
| **TC-16** | **Aim Assist — Slowdown & Tracking** | Rà tâm qua `TrainingBot` đang di chuyển trong phạm vi `AimFovDegrees` | Tốc độ xoay giảm nhẹ theo `SlowdownFactor` và tâm bám mượt theo bot |
| **TC-17** | **Aim Assist — Visibility Check** | Đứng sau `CoverBlock_North`, hướng tâm về bot bị tường che | `HasLineOfSight` trả về `false`, Aim Assist không khóa xuyên tường |
| **TC-18** | **Aim Assist — Target Switching** | Để 2 bot cắt ngang nhau trong nón FOV | Tâm giữ ổn định theo mục tiêu cũ trong suốt `TargetSwitchCooldownSeconds`, không giật loạn |
| **TC-19** | **Protected Mode Anti-Cheat** | Cài `CyberArenaLab-arm64-protected.apk`, kích hoạt trường hợp vượt tốc độ bắn/di chuyển hoặc thay đổi `timeScale` | Vị trí bị rollback / phát bắn bị từ chối / `timeScale` khôi phục `1.0`, ghi `Violation` trong log |
| **TC-20** | **Research Mode Anti-Cheat** | Cài `CyberArenaLab-arm64-research.apk`, lặp lại thao tác bất thường | Hệ thống ghi đầy đủ `Warning` vào `security_events.jsonl` và Diagnostics panel, không chặn thao tác quan sát |
| **TC-21** | **Performance & Quality** | Chuyển Quality giữa `Low` / `Medium` / `High` và mục tiêu 30/60 FPS | FPS, Frame Time (ms), CPU/GPU ms cập nhật liên tục; bắn liên tục không gây spike GC lớn nhờ Object Pool |
| **TC-22** | **LOD Culling** | Di chuyển ra xa `TrainingBot` vượt ngưỡng kích thước màn hình | `LODGroup` tắt renderer mượt khi ở rất xa |
| **TC-23** | **APK Architecture Check** | Chạy `unzip -l` và `llvm-readelf -h` trên `libil2cpp.so` | Chỉ chứa `lib/arm64-v8a/libil2cpp.so` (`ELF64`, `AArch64`), không chứa Mono `Assembly-CSharp.dll` |
| **TC-24** | **IL2CPP Metadata Research** | Chạy `Il2CppDumper` trên cặp tệp của `CyberArenaLab-arm64-research.apk` | `dump.cs` chứa đủ class, struct, fields, properties, methods, generics, interfaces, attributes của `CyberArena.IL2CPPResearch` |
