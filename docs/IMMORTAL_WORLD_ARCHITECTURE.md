# Kiến trúc Interactive Immortal World (Tiên Cảnh Tương Tác)

## 1. Tổng quan & Nguyên tắc thiết kế

Interactive Immortal World biến Windows Desktop thành thế giới tu tiên thu nhỏ, đồng bộ trạng thái của Tiểu Thanh Y (`Character Engine`, `Movement Engine`, `SpellEngine`, `Progress`) với hình nền động nhiều lớp chạy độc lập bên dưới cửa sổ nhân vật.

Nguyên tắc cốt lõi:
- **Giữ nguyên nhân vật & dữ liệu:** Không thay đổi tạo hình chibi Thanh Y, không tự tạo nhân vật bằng SVG/XAML/AI, giữ nguyên `pet.db`, `realms.json`, `Progress.Tick`, Linh Lịch, Ghi chú, Combo Studio.
- **Độc lập giấy phép (GPL-3.0 Compliance):** Lively Wallpaper (GPL-3.0) được điều khiển **ngoài tiến trình (out-of-process)** qua CLI (`Lively.exe` / `livelycu`) và thư mục cấu hình chuẩn. Không sao chép mã nguồn GPL của Lively vào `TienLinhAI`.
- **Không chặn thao tác Windows:** Hình nền động chạy ở lớp desktop wallpaper; nhân vật dùng cơ chế xuyên chuột khi cần; không chiếm focus của người dùng.
- **Offline hoàn toàn:** Cầu nối đồng bộ thời gian thực dùng `127.0.0.1` WebSocket với token xác thực theo phiên, tự kết nối lại.

---

## 2. Đánh giá Lively Wallpaper

- **Repository chính thức:** `https://github.com/rocksdanister/lively`
- **Phiên bản kiểm chứng trên máy phát triển:** Lively Wallpaper `2.2.1.0` (`%LOCALAPPDATA%\Programs\Lively Wallpaper\Lively.exe`)
- **Giấy phép:** GPL-3.0
- **Khả năng CLI:**
  - `setwp --file "<path>" --monitor <index>`: Áp dụng MP4, WebM, GIF, hoặc thư mục/HTML có `LivelyInfo.json`.
  - `closewp --monitor <index>` (`-1` cho tất cả màn hình): Đóng hình nền đang chạy.
  - `app --play <true|false>`: Tạm dừng / tiếp tục phát.
  - `app --showApp <true|false>`: Ẩn / hiện cửa sổ quản lý Lively.
  - `app --layout <per|span|duplicate>`: Chế độ đa màn hình.
  - `app --volume <0-100>`: Âm lượng hình nền.
- **Giới hạn:** CLI của Lively không có kênh đẩy dữ liệu trạng thái nhân vật thời gian thực vào HTML/Canvas wallpaper. Do đó `TienLinhAI` cung cấp `WallpaperSyncBridge` (localhost WebSocket + token xác thực) để HTML/Canvas scene nhận trạng thái đồng bộ trực tiếp.

---

## 3. Các Module Kiến Trúc

| Module | Vị trí | Trách nhiệm |
|---|---|---|
| `IWallpaperEngine` & `WallpaperEngineAdapter` | `src/Core/WallpaperEngine.cs`, `src/Desktop/LivelyWallpaperAdapter.cs` | Trừu tượng hóa bộ máy hình nền, phát hiện/khởi chạy Lively, áp dụng/tạm dừng/khôi phục hình nền Windows & layout trước đó, hỗ trợ đa màn hình, nhập hình nền cá nhân |
| `WallpaperSyncBridge` | `src/Core/WallpaperSyncBridge.cs` | WebSocket server nội bộ (`127.0.0.1`) có xác thực token phiên, phát trạng thái nhân vật & môi trường theo đồng hồ đơn điệu |
| `SceneManager` & `SceneDefinition` | `src/Core/SceneModels.cs`, `src/Core/SceneManager.cs` | Quản lý danh sách tiên cảnh, tải `scene.json` (tọa độ chuẩn hóa `0..1`), kiểm tra điều kiện mở khóa theo cảnh giới |
| `SceneEventBus` | `src/Core/SceneEventBus.cs` | Bus sự kiện nhẹ giữa Character Engine, SpellEngine, WeatherEngine, DayNightEngine và SceneSyncEngine |
| `SceneSyncEngine` | `src/Core/SceneSyncEngine.cs` | Thu thập snapshot đồng bộ (tọa độ, màn hình, vận tốc, gia tốc, pose, cảnh giới, chiêu thức, phạm vi, linh khí, pause) dùng `Environment.TickCount64` |
| `SceneNavigationEngine` | `src/Core/SceneNavigationEngine.cs` | Điều hướng trên polygon đi bộ, tìm điểm đả tọa/ngủ/ngồi/đọc sách/ngự kiếm gần nhất, tìm đường bay giữa các tiên đảo |
| `WeatherEngine` & `DayNightEngine` | `src/Core/EnvironmentEngines.cs` | Quản lý thời tiết (Nắng nhẹ, Mưa phùn, Sương mù, Tuyết/Hoa rơi, Lôi kiếp) và chu kỳ ngày đêm |
| `EnvironmentVfxEngine` | `src/Desktop/EnvironmentVfxEngine.cs` | Đồng bộ tuyệt kỹ (`WanJian`, `ZiXiao`, `FaXiang`, `IceLotus`, `PurpleLotus`) và đột phá với lớp môi trường |
| `PerformanceManager` | `src/Core/PerformanceManager.cs` | Chế độ hiệu năng (Tiết kiệm, Cân bằng, Chất lượng cao, Trình diễn, Tự động), giới hạn FPS 15/30/60, auto-pause khi game/fullscreen/lock/sleep |
| `SceneAssetManager` | `src/Core/SceneAssetManager.cs` | Quản lý, kiểm tra tính hợp lệ và giải phóng tài nguyên tiên cảnh |
| `ComboStudioIntegration` | `src/Core/ComboStudioIntegration.cs` | Kết nối Combo Studio với môi trường tiên cảnh, kiểm tra an toàn cấu hình nhập từ ngoài |
| `ImmortalWorldWindow` & `SceneEditorWindow` | `src/Desktop/ImmortalWorldWindow.cs`, `src/Desktop/SceneEditorWindow.cs` | Giao diện quản lý Tiên Cảnh (cùng style tím/vàng cổ phong) và công cụ vẽ vùng tương tác trực quan |

---

## 4. Lộ trình 6 Giai đoạn

1. **Giai đoạn 1 — Wallpaper Engine (`TASK-801`):** `IWallpaperEngine`, `LivelyWallpaperAdapter`, `WallpaperSyncBridge`, lưu/khôi phục hình nền Windows, auto-pause khi fullscreen/game/lock/sleep, nhập hình nền cá nhân, tích hợp UI/Tray.
2. **Giai đoạn 2 — Thanh Vân Tiên Đảo (`TASK-802`):** Tiên cảnh mặc định nhiều lớp (HTML/Canvas/WebGL + tài nguyên phân lớp), mây trôi, thác nước, hoa đào rơi, `scene.json` tọa độ chuẩn hóa `0..1`.
3. **Giai đoạn 3 — Đồng bộ nhân vật (`TASK-803`):** `SceneSyncEngine`, `SceneNavigationEngine`, đồng bộ đi bộ/chạy/ngự kiếm/đả tọa/ngủ/đọc lịch/ghi chép, chuyển cảnh & DPI.
4. **Giai đoạn 4 — Pháp thuật & Combo Studio (`TASK-804`):** Đồng bộ tuyệt kỹ & đột phá với môi trường, mở rộng Timeline Editor, điều kiện tự chạy, kiểm tra an toàn file combo.
5. **Giai đoạn 5 — Mở rộng tiên cảnh & Scene Editor (`TASK-805`):** Liên Hoa Linh Trì, Trúc Lâm Tĩnh Viện, Nguyệt Cung Tiên Cảnh, Thiên Kiếp Linh Sơn, Scene Editor trực quan.
6. **Giai đoạn 6 — Hoàn thiện sản phẩm (`TASK-806`):** `PerformanceManager`, tối ưu CPU/GPU/RAM, kiểm thử Win10/11 & đa màn hình/DPI, đóng gói bộ cài & thông báo giấy phép GPL-3.0.
