# Hướng dẫn nghiên cứu Metadata & IL2CPP ARM64 — Cyber Arena Lab

## 1. Phạm vi & Nguyên tắc đạo đức
Tài liệu này hướng dẫn quy trình phân tích **chính tệp APK do dự án Cyber Arena Lab biên dịch** (`CyberArenaLab-arm64-research.apk` và `CyberArenaLab-arm64-protected.apk`).

- **Không tạo offset giả**: Mọi địa chỉ RVA/VA trong bài thực hành đều phải được đọc trực tiếp từ bản build thực tế của bạn (ký hiệu `<RVA_FROM_DUMP>`).
- **Không bypass Anti-Cheat**: Không sửa đổi, vá nhị phân hoặc vô hiệu hóa kiểm tra bảo mật.
- **Không can thiệp game bên thứ ba**: Toàn bộ các bước chỉ áp dụng cho `com.cyberarenalab.android`.

---

## 2. Cấu trúc bên trong Android APK biên dịch bằng IL2CPP ARM64

Sau khi build bằng `CyberArena > Build > Build Android APK (Research Mode)`, tệp `.apk` là một kho nén ZIP chứa các thành phần cốt lõi sau:

| Đường dẫn trong APK | Vai trò |
| --- | --- |
| `lib/arm64-v8a/libil2cpp.so` | Thư viện mã máy ARM64 (AArch64 ELF) được biên dịch từ mã C# sang C++ qua `il2cpp.exe` + Android NDK |
| `lib/arm64-v8a/libunity.so` | Nhân Unity Engine cho kiến trúc ARM64 |
| `assets/bin/Data/Managed/Metadata/global-metadata.dat` | Cơ sở dữ liệu metadata IL2CPP: tên assembly, class, struct, field, property, method signature, generic definitions, custom attributes, string literals |
| `AndroidManifest.xml` & `classes.dex` | Khai báo gói Android (`com.cyberarenalab.android`), cờ `android:debuggable`, hướng Landscape |

---

## 3. Công cụ phân tích phù hợp

1. **Giải nén & kiểm tra tệp APK**: `unzip` (hoặc 7-Zip), `aapt2` / `apkanalyzer`.
2. **Kiểm tra header & symbol ELF ARM64**: `llvm-readelf`, `llvm-objdump` (có sẵn trong Android NDK) hoặc `readelf`.
3. **Phân tích metadata IL2CPP hợp pháp trên APK tự biên dịch**: `Il2CppDumper` (đầu vào là `libil2cpp.so` + `global-metadata.dat` giải nén từ APK của dự án).
4. **Dịch ngược & đối chiếu mã máy ARM64**: **Ghidra** (hoặc IDA Pro) nạp `libil2cpp.so` kèm script `ghidra_with_struct.py` sinh ra từ dump của chính bản build đó.

---

## 4. Quy trình thực hành 5 bước trên `CyberArenaLab-arm64-research.apk`

### Bước 1: Giải nén `libil2cpp.so` và `global-metadata.dat`
```bash
mkdir -p analysis_out
unzip -o Builds/Android/CyberArenaLab-arm64-research.apk \
  "lib/arm64-v8a/libil2cpp.so" \
  "assets/bin/Data/Managed/Metadata/global-metadata.dat" \
  -d analysis_out
```

### Bước 2: Xác minh kiến trúc ARM64-v8a & Build ID của `libil2cpp.so`
```bash
llvm-readelf -h analysis_out/lib/arm64-v8a/libil2cpp.so
```
Kiểm tra các trường bắt buộc:
- `Class`: `ELF64`
- `Machine`: `AArch64`
- `Type`: `DYN (Shared object file)`

### Bước 3: Trích xuất ánh xạ Metadata → RVA bằng Il2CppDumper
Chạy `Il2CppDumper` trỏ tới đúng cặp tệp vừa giải nén:
- Binary: `analysis_out/lib/arm64-v8a/libil2cpp.so`
- Metadata: `analysis_out/assets/bin/Data/Managed/Metadata/global-metadata.dat`

Kết quả thu được gồm: `dump.cs`, `script.json`, `il2cpp.h`, `stringliteral.json`.

### Bước 4: Đối chiếu 8 chủ đề nghiên cứu trong `CyberArena.IL2CPPResearch`

Mở tệp `dump.cs` vừa sinh ra và tìm kiếm theo bảng ánh xạ dưới đây:

| # | Chủ đề IL2CPP | Kiểu/Ký hiệu thật trong dự án để kiểm tra | Điểm cần quan sát trong `dump.cs` / Ghidra |
| --- | --- | --- | --- |
| 1 | **Assembly metadata** | `CyberArena.IL2CPPResearch.dll`, `CyberArena.Core.dll` | Header danh sách assembly và `AssemblyMetadataReport` |
| 2 | **Class & Struct** | `ResearchEntityBase`, `ArenaDroneEntity` (class) vs `ResearchTelemetryStruct` (struct) | `ResearchTelemetryStruct` có `[StructLayout(LayoutKind.Sequential)]`, không kế thừa `Il2CppObject` header khi nằm inline |
| 3 | **Fields & Properties** | `entityId`, `globalEntityCounter`, `ThreatTier`, `BaseHealth` | Property sinh ra `<ThreatTier>k__BackingField` cùng cặp `get_*` / `set_*` |
| 4 | **Methods** | `ComputeDiagnosticScore`, `SpeedMagnitudeSquared` | `RVA: <RVA_FROM_DUMP> Offset: <OFFSET_FROM_DUMP>` gắn với từng method |
| 5 | **Generic Types** | `ResearchRingBuffer<int>`, `ResearchRingBuffer<ResearchTelemetryStruct>`, `ResearchRingBuffer<ArenaDroneEntity>` | Quan sát specialization cho value type (`int`, struct) vs chia sẻ code cho reference type (`ArenaDroneEntity`) |
| 6 | **Interfaces** | `IResearchSerializable`, `IResearchDiagnosticNode` | Interface method table & dispatch qua `InterfaceOffset` |
| 7 | **Attributes** | `[ResearchSymbol("...", "...")]` | Token `CustomAttribute` trong `global-metadata.dat` (nhờ `Assets/link.xml` giữ lại) |
| 8 | **Native method mapping** | `NativeMappingSample.ComputeArenaChecksum`, `OnNativeDiagnosticPing`, `AndroidGetPid` | Mở RVA `<RVA_FROM_DUMP>` của `ComputeArenaChecksum` trong Ghidra để thấy lệnh nhân/XOR hằng số `0x9E3779B9` trên thanh ghi `w0..w8` của ARM64; xem thuộc tính `[MonoPInvokeCallback]` và stub P/Invoke tới `libc.getpid` |

### Bước 5: So sánh Research Mode vs. Protected Mode
Biên dịch thêm bản `CyberArenaLab-arm64-protected.apk` và chạy lại Bước 1–3 để quan sát sự khác biệt:
- Trong **Protected Mode**: `ManagedStrippingLevel.Medium` và `AndroidCreateSymbols.Disabled` khiến một số symbol debug không còn xuất hiện trong `libil2cpp.so` symbol table, đồng thời `CYBER_ARENA_PROTECTED` kích hoạt hành vi cưỡng chế ở tầng Anti-Cheat.
- Trong **Research Mode**: `ManagedStrippingLevel.Minimal` + `Assets/link.xml` + `AndroidCreateSymbols.Public` giúp giữ đầy đủ chữ ký phục vụ học tập và đối chiếu mã nguồn C#.
