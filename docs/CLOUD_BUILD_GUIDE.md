# Hướng dẫn Build APK trên Cloud bằng GitHub Actions (GameCI)

Khi máy tính hiện tại chưa cài Unity Editor hoặc Android SDK/NDK, bạn có thể đẩy dự án lên GitHub để **GitHub Actions + GameCI** tự động chạy Unit Test và biên dịch ra tệp `.apk` IL2CPP ARM64 hoàn chỉnh trên cloud.

---

## Các workflow đã cấu hình sẵn
1. [request-unity-activation.yml](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/.github/workflows/request-unity-activation.yml): Xuất tệp kích hoạt `.alf` để lấy license Unity Personal miễn phí.
2. [build-android-apk.yml](file:///C:/Users/Admin/.gemini/antigravity/scratch/CyberArenaAndroid/.github/workflows/build-android-apk.yml): Chạy **NUnit EditMode Tests** và build **Android APK (IL2CPP ARM64-v8a)** cho cả **Protected Mode** và **Research Mode**.

---

## Quy trình 5 bước để nhận file `.apk`

### Bước 1: Đẩy mã nguồn lên một Repository GitHub (Public hoặc Private)
```powershell
cd C:\Users\Admin\.gemini\antigravity\scratch\CyberArenaAndroid
git init
git add .
git commit -m "Cyber Arena Lab Android APK (Phases 1-6 + GameCI)"
git branch -M main
git remote add origin https://github.com/<USERNAME>/<REPO_NAME>.git
git push -u origin main
```

### Bước 2: Lấy tệp kích hoạt Unity (`.alf`)
1. Trên GitHub, mở tab **Actions** → chọn workflow **Request Unity Activation File** → nhấn **Run workflow**.
2. Chờ workflow chạy xong (~1 phút), tải artifact **UnityActivationFile** về máy và giải nén lấy tệp `Unity_v2022.3.55f1.alf`.

### Bước 3: Kích hoạt License Unity Personal miễn phí (`.ulf`)
1. Truy cập trang kích hoạt thủ công chính thức của Unity: `https://license.unity3d.com/manual`.
2. Đăng nhập tài khoản Unity của bạn và upload tệp `.alf`.
3. Chọn **Unity Personal Edition** → chọn lý do sử dụng hợp lệ → tải về tệp **`Unity_v2022.3.55f1.ulf`**.

### Bước 4: Thêm 3 GitHub Secrets cho Repository
Vào **Settings → Secrets and variables → Actions → New repository secret** và thêm:
- `UNITY_LICENSE`: Dán **toàn bộ nội dung text** bên trong tệp `Unity_v2022.3.55f1.ulf`.
- `UNITY_EMAIL`: Email tài khoản Unity của bạn.
- `UNITY_PASSWORD`: Mật khẩu tài khoản Unity của bạn.

### Bước 5: Chạy Build & Tải APK về điện thoại Android
1. Mở tab **Actions** → chọn **Build Android APK (IL2CPP ARM64)** → nhấn **Run workflow** (có thể chọn `both`, `protected` hoặc `research`).
2. Sau khi hoàn tất, mở mục **Artifacts** ở cuối trang run để tải:
   - `CyberArenaLab-arm64-protected-apk` → chứa `CyberArenaLab-arm64-protected.apk`
   - `CyberArenaLab-arm64-research-apk` → chứa `CyberArenaLab-arm64-research.apk` (kèm file symbols nếu xuất ra để nghiên cứu IL2CPP).
3. Chép tệp `.apk` vào điện thoại Android (Android 7.0+ / ARM64) và cài đặt để test.
