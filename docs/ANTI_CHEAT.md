# Tài liệu Anti-Cheat — Cyber Arena Lab

## 1. Mục tiêu & Ranh giới nghiên cứu
Hệ thống Anti-Cheat của **Cyber Arena Lab** ([AntiCheatManager.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AntiCheat/AntiCheatManager.cs)) được xây dựng cho APK Android chạy độc lập, nhằm:
1. Kiểm chứng tính hợp lệ của di chuyển, chiến đấu, góc ngắm, toàn vẹn ứng dụng và đồng hồ runtime.
2. Cung cấp 2 chế độ vận hành rõ ràng: **Protected Mode** (thực thi bảo vệ) và **Research Mode** (quan sát telemetry cho nghiên cứu).
3. Không triển khai bất kỳ cơ chế bypass Anti-Cheat nào và không can thiệp vào phần mềm/game của bên thứ ba.

---

## 2. Sáu thành phần Anti-Cheat

1. **Movement Validation** ([MovementValidator.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AntiCheat/MovementValidator.cs))
   - Theo dõi từng mẫu `PlayerMovementSampleEvent` theo chu kỳ `FixedUpdate` (`0.02s`).
   - Phát hiện:
     - `MOV_TELEPORT_STEP`: bước dịch chuyển ngang đơn lẻ vượt `2.5 m`.
     - `MOV_SPEED_EXCEEDED`: vận tốc ngang suy ra vượt `9.5 m/s`.
     - `MOV_AIRBORNE_ANOMALY`: trạng thái lơ lửng liên tục vượt `3.5 s`.
2. **Combat Validation** ([CombatValidator.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AntiCheat/CombatValidator.cs))
   - Gắn trực tiếp vào `WeaponController.SetShotAuthorizer(...)`.
   - Phát hiện:
     - `CMB_EMPTY_MAG_FIRE`: bắn khi băng đạn `<= 0`.
     - `CMB_ORIGIN_DESYNC`: vị trí điểm bắn lệch quá `3.5 m` so với nhân vật.
     - `CMB_FIRE_RATE_VIOLATION`: khoảng cách hai phát bắn ngắn hơn `(60 / FireRateRpm) * 0.82`.
3. **Aim Behavior Analysis** ([AimBehaviorAnalyzer.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AntiCheat/AimBehaviorAnalyzer.cs))
   - Tách phần xoay tay thuần túy của người chơi: `playerOnlyDelta = AppliedRotationDelta - AimAssistDelta`.
   - Ngăn chặn cảnh báo giả (false positive) từ hệ thống Aim Assist hợp lệ của game.
   - Phát hiện `AIM_ANGULAR_SPIKE` khi góc snap vượt `48°/frame` hoặc tốc độ góc vượt `1440°/s`.
4. **Integrity Checking** ([IntegrityChecker.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AntiCheat/IntegrityChecker.cs))
   - Kiểm tra sự nhất quán giữa `Debug.isDebugBuild` và `Protected Mode` (`INT_DEBUG_BUILD_IN_PROTECTED`).
   - Kiểm tra `Application.identifier` khớp `com.cyberarenalab.android` (`INT_PACKAGE_MISMATCH`).
   - Trên thiết bị Android thật (`UNITY_ANDROID && !UNITY_EDITOR`), kiểm tra cờ `ApplicationInfo.FLAG_DEBUGGABLE` qua JNI (`INT_ANDROID_FLAG_DEBUGGABLE`).
5. **Runtime Anomaly Detection** ([RuntimeAnomalyDetector.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AntiCheat/RuntimeAnomalyDetector.cs))
   - Giám sát sai lệch `Time.timeScale` khác `1.0` (`ANM_TIMESCALE_TAMPER`).
   - Giám sát độ trôi giữa đồng hồ thực đơn điệu (`realtimeSinceStartupAsDouble`) và đồng hồ game (`Time.timeAsDouble`) (`ANM_CLOCK_DRIFT`).
6. **Security Event Logging** ([SecurityEventLogger.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AntiCheat/SecurityEventLogger.cs))
   - Gán `SequenceId` tăng đơn điệu thread-safe, lưu trong ring buffer (tối đa 200 sự kiện) và ghi nối tiếp vào `Application.persistentDataPath/security_events.jsonl`.
   - Phát `SecurityEventLoggedEvent` qua `EventBus` để UI chẩn đoán hiển thị theo thời gian thực.

---

## 3. So sánh Protected Mode vs. Research Mode

| Tiêu chí | Protected Mode (`CYBER_ARENA_PROTECTED`) | Research Mode (`CYBER_ARENA_RESEARCH`) |
| --- | --- | --- |
| **Profile Build APK** | Release (`Development = false`, Stripping `Medium`, Symbols `Disabled`) | Diagnostic (`Development = true`, Stripping `Minimal`, Symbols `Public`) |
| **Movement Violation** | Ghi `Violation` + rollback vị trí về tọa độ hợp lệ gần nhất | Ghi `Warning` telemetry, không cưỡng chế rollback |
| **Combat Violation** | Từ chối phát bắn (`ValidateShot` trả về `false`) + ghi `Violation` | Ghi `Warning` telemetry, cho phép quan sát chuỗi sự kiện |
| **TimeScale Tamper** | Ghi `Violation` + tự động khôi phục `Time.timeScale = 1.0f` | Ghi `Warning` telemetry để đo độ trôi đồng hồ |
| **Integrity Check** | Cảnh báo `Critical` nếu APK có cờ debuggable | Ghi nhận môi trường nghiên cứu hợp lệ |
| **Log & Diagnostics** | Lưu JSONL nội bộ + đếm tổng vi phạm | Hiển thị đầy đủ stream log chi tiết trên bảng Diagnostics |

---

## 4. Định dạng bản ghi `security_events.jsonl`
Mỗi dòng JSONL có cấu trúc:
```json
{"seq":1,"t":0.142,"mode":"Research","cat":"Lifecycle","sev":"Info","code":"AC_INITIALIZED","detail":"AntiCheatManager initialized with 5 validators in Research Mode."}
```

---

## 5. Kiểm thử liên quan
Xem bộ unit test tự động tại [AntiCheatValidatorsTests.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Tests/EditMode/AntiCheatValidatorsTests.cs).
