# Tiên Linh AI Desktop • Bản thử nghiệm offline

Mở **dist/ThanhY-Assets/TienLinhAI.exe** trên Windows x64. Không cần tài khoản hay tải runtime cho bản tự chứa. File chưa ký số. Tiểu Thanh Y hiện gần góc dưới bên phải ở lần đầu.

- Kéo nhân vật để di chuyển. Nhấp đúp để mở hồ sơ, chỉnh kích thước và độ rõ. Nhấp phải để điều khiển.
- Biểu tượng ứng dụng trong khay hệ thống cho phép hiện lại nhân vật, tắt xuyên chuột, ngự kiếm, thăm icon, đậu trên cửa sổ, đả tọa, ngủ và thoát. Nếu không đọc được icon hoặc thiếu khoảng trống phía trên, nhân vật đi dạo trong vùng làm việc.
- Tạm dừng di chuyển vẫn tính tu vi nếu nhân vật hiện. Ẩn nhân vật để dừng tính. Một giây đủ điều kiện tương ứng một điểm. Tầng chia đều khoảng giữa hai cảnh giới. Đạo Tổ được coi là mốc cuối, tầng 10.
- Bốn bảng màu tiên y và kiếm mở theo bốn cảnh giới đầu. Hồ sơ tự cập nhật danh sách khi đột phá. Hình xem trước hiển thị bộ tiên y và kiếm đã chọn.

## Dữ liệu

Dữ liệu nằm tại `%LOCALAPPDATA%\TienLinhAI`. Chọn **Sao lưu tiến trình** trong khay. Để phục hồi, thoát ứng dụng, đổi tên pet.db hiện có để giữ lại, rồi sao chép bản backup mong muốn thành pet.db trong cùng thư mục. Không thay file đang mở. Log chẩn đoán nằm trong events.jsonl nếu phát sinh lỗi.

## Phạm vi

Hình chibi vector phân lớp là bản tạm theo mô tả. Một số trạng thái chung tư thế. Tiểu Thanh Y cập nhật mép cửa sổ khi bám và quét lại các icon khi đậu. Có thể chậm vài giây khi đổi vị trí icon. Hai biểu tượng trùng tên được phân biệt theo vị trí gần nhất. Kiểm tra che khuất dựa trên vùng trung tâm và hình chữ nhật cửa sổ, bỏ qua cửa sổ layered. Có thể tính sai với hiệu ứng trong suốt, màn hình phụ tắt riêng, game hoặc desktop ảo. Khoảng gián đoạn trên hai giây bị loại để tránh cộng thời gian ngủ. Có thể mất phần chưa lưu trong khoảng 30 giây nếu ứng dụng bị dừng đột ngột.

Chưa phát hành installer. AI, Agent, MCP và giọng nói chờ nghiệm thu bản offline. Xem [đặc tả](docs/SPEC.md), [cách build](BUILD.md), [kiểm thử](TESTING.md) và [trạng thái](TASKS.md).


## Tương tác Desktop
- **Ghé con trỏ** bay tới gần vị trí con trỏ tại thời điểm gọi, chừa khoảng trống cho chuột.
- **Thăm biểu tượng** tìm các icon gần nhân vật có đủ chỗ để ngồi. Nếu không có chỗ, nhân vật bay về vùng dưới màn hình. Biểu tượng nằm sau cửa sổ khác vẫn có thể được chọn.
- **Đậu trên cửa sổ** lấy cửa sổ vừa hoạt động có đủ chỗ ở phía trên. Thử với một cửa sổ thu nhỏ kích thước và kéo nó xuống thấp trước khi ra lệnh. Nhân vật đậu, di chuyển theo mép rồi đi ngang. Nếu cửa sổ đóng hoặc không còn đủ chỗ, nhân vật rơi về phía dưới. Khi không tìm được cửa sổ phù hợp, nhân vật thử tìm icon.
- **Yên tĩnh** ẩn hạt sáng và pháp trận, ngừng tự đi dạo. Khi tạm dừng di chuyển, hãy bỏ tạm dừng trước khi ra lệnh di chuyển mới.
- Bản cũ vẫn ở dist/Portable. Hai bản dùng chung thư mục dữ liệu và mutex. Hãy thoát bản đang chạy trong khay trước khi mở bản kia.


## Tài nguyên ngoài và xem trước
Đọc [ASSET_SPEC.md](ASSET_SPEC.md). Chạy dist/ThanhY-Assets/Preview.cmd hoặc TienLinhAI.exe --preview. Cửa sổ này không ghi tu vi. Khi chạy EXE trong dự án, thư mục mặc định là assets/characters/thanh-y ở gốc dự án. Đọc đường dẫn thực tế trong cửa sổ trước khi chép ảnh. Tên tệp kích hoạt là animations.json. Không ghi đè manifest.json. Khi chuyển riêng EXE ra ngoài dự án, chép cây assets cạnh EXE.

Chạy scripts/package-assets.ps1 bằng PowerShell 7 để kiểm tra schema và tạo dist/ThanhY-DesignKit.zip. Bộ này chỉ gồm tài liệu, thư mục và mẫu JSON. Phần đồ họa do ChatGPT thiết kế riêng. Bản cũ ThanhY-02 không có bộ nạp này.
