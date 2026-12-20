# Kiến trúc bản offline

- src/Core/Progress.cs nhận mẫu thời gian đơn điệu và điều kiện hiển thị. Không lưu mốc đồng hồ qua phiên. Stage tra ngưỡng trong config/realms.json. Mỗi ngày có khóa ngày cục bộ riêng.
- src/Core/Store.cs dùng SQLite qua winsqlite3. Một giao dịch thay toàn bộ checkpoint gồm tổng thời gian, lịch sử và trang bị. Khi mở, đối chiếu tổng các ngày và quyền mở khóa. Sao lưu bằng VACUUM INTO.
- src/Desktop/Program.cs dựng DI, điều khiển vòng lặp DispatcherTimer, trạng thái chuyển động, session và thông báo nguồn điện. Khóa mutex giới hạn một phiên trên desktop hiện tại.
- Native.cs đọc UI Automation ngoài luồng UI và truy vấn Win32. Vị trí tính bằng pixel vật lý. Fairy.xaml cùng manifest là tài nguyên dựng hình. Các phép xoay và dịch chuyển tác động riêng lên từng bộ phận.
- ProfileModel thông báo thay đổi qua INotifyPropertyChanged. Cửa sổ và khay gọi lại bộ điều khiển Pet. Không có kết nối AI hoặc hệ thống tự động điều khiển ứng dụng khác.
