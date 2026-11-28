# Tài liệu Aim Assist — Cyber Arena Lab

## 1. Nguyên tắc thiết kế
Hệ thống **Aim Assist** của Cyber Arena Lab được triển khai hoàn toàn bên trong mã nguồn gameplay ([CyberArena.AimAssist](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AimAssist/AimAssistProcessor.cs)), phục vụ trực tiếp cho trải nghiệm cảm ứng màn hình nhỏ trên Android.

- **Không sử dụng hook/module ngoài hay can thiệp bộ nhớ**: `ArenaPlayerController` gọi trực tiếp `IAimAssistProcessor.Evaluate(...)` mỗi khung hình trước khi xoay camera.
- **Có ranh giới tự nhiên**: Mọi hiệu chỉnh góc quay đều bị giới hạn bởi `AimStrength`, `AimFovDegrees`, `MaxDistance`, `Visibility Check`, và ngưỡng tốc độ góc tối đa `MaxCorrectionDegreesPerSecond = 90 deg/s`.
- **Tương thích Anti-Cheat**: `ArenaPlayerController` tách rõ `RawInputDelta` và `AimAssistDelta` trong `AimSampleEvent` để bộ phân tích `AimBehaviorAnalyzer` (Phase 5) phân biệt được Aim Assist hợp lệ với hành vi snap bất thường.

---

## 2. Luồng xử lý theo từng khung hình (Pipeline)

```mermaid
flowchart LR
    T["Danh sách IAimAssistTarget (AimAssistTargetRegistry)"] --> F["Lọc Distance <= MaxDistance & Angle <= AimFovDegrees"]
    F --> V["Visibility Check (Physics.Linecast trên Layer Obstacle)"]
    V --> S["Target Selection & Switching Hysteresis"]
    S --> D["Aim Slowdown (SensitivityScale)"]
    S --> R["Aim Tracking (RotationalCorrectionDegrees)"]
    D --> C["ArenaPlayerController áp dụng góc xoay Camera"]
    R --> C
```

---

## 3. Chi tiết các tính năng yêu cầu

| Tính năng | Triển khai kỹ thuật trong `AimAssistProcessor` |
| --- | --- |
| **Target Selection** | Tính điểm ứng viên theo công thức `score = 0.78 * (angle / AimFovDegrees) + 0.22 * (distance / MaxDistance)`. Điểm càng nhỏ càng ưu tiên gần tâm ngắm. |
| **Visibility Check** | Khi `RequireLineOfSight = true`, `PhysicsVisibilityChecker.HasLineOfSight` bắn `Physics.Linecast` từ camera tới `target.GetAimPoint()` trên layer `Obstacle` (`Layer 8`). Nếu bị tường/cover chắn sẽ loại bỏ ứng viên. |
| **Target Switching** | Duy trì `activeTargetId` với phần thưởng hysteresis (`SwitchHysteresisBonus = 0.25`) và bắt buộc qua `TargetSwitchCooldownSeconds` trước khi đổi sang mục tiêu mới, trừ khi mục tiêu hiện tại bị khuất, chết hoặc ra khỏi FOV. |
| **Aim Slowdown** | Tính hệ số gần tâm `closeness = 1 - (angle / AimFovDegrees)`, sau đó nội suy `SensitivityScale = Mathf.Lerp(1f, SlowdownFactor, closeness * AimStrength)`. Người chơi xoay camera mượt và chính xác hơn khi rà tâm ngang mục tiêu. |
| **Aim Tracking** | Dự đoán nhẹ điểm ngắm theo vận tốc bot (`predictedPoint = aimPoint + velocity * leadTime` với `leadTime ∈ [0.01, 0.14]s`), tính góc lệch yaw/pitch và giới hạn bước bù theo `AimStrength * TrackingStrength * closeness * deltaTime`, tối đa `90°/s * AimStrength`. |
| **Configurable Aim FOV** | `AimFovDegrees` giới hạn `[2°, 35°]` (mặc định `12°`). |
| **Aim Strength** | `AimStrength` giới hạn `[0.0, 1.0]` (mặc định `0.55`), điều tiết đồng thời cả Slowdown và Tracking. |
| **Maximum Distance** | `MaxDistance` giới hạn `[5m, 120m]` (mặc định `45m`). |

---

## 4. Bảng cấu hình mặc định & Lưu trữ
Cấu hình được lưu dạng JSON tại `Application.persistentDataPath/aim_assist_config.json` qua [AimAssistConfigStore.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Scripts/AimAssist/AimAssistConfigStore.cs):

| Tham số (`AimAssistConfig`) | Mặc định | Khoảng hợp lệ | Ý nghĩa |
| --- | --- | --- | --- |
| `Enabled` | `true` | `true / false` | Bật/tắt toàn bộ Aim Assist |
| `AimFovDegrees` | `12°` | `2° – 35°` | Bán kính nón FOV quanh tâm ngắm |
| `AimStrength` | `0.55` | `0.0 – 1.0` | Cường độ tổng thể |
| `SlowdownFactor` | `0.45` | `0.15 – 1.0` | Tỷ lệ giảm độ nhạy khi tâm vào vùng mục tiêu |
| `TrackingStrength` | `0.40` | `0.0 – 1.0` | Mức độ bám theo mục tiêu đang di chuyển |
| `MaxDistance` | `45 m` | `5 – 120 m` | Tầm hoạt động tối đa |
| `RequireLineOfSight` | `true` | `true / false` | Bắt buộc kiểm tra che khuất vật cản |
| `TargetSwitchCooldownSeconds` | `0.25 s` | `0.05 – 2.0 s` | Độ trễ tối thiểu khi chuyển mục tiêu |

---

## 5. Kiểm thử liên quan
Xem bộ test đơn vị tại [AimAssistProcessorTests.cs](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/Assets/Tests/EditMode/AimAssistProcessorTests.cs) kiểm chứng FOV, khoảng cách tối đa, Visibility Check, Slowdown, Tracking và Target Switching hysteresis.
