$spec=Get-Content docs/SPEC.md -Raw
$previous='—'
$state=Get-Content docs/status.json -Raw | ConvertFrom-Json -AsHashtable
$spec.Substring(0,$spec.IndexOf('# XI.')) -split '(?m)(?=^## TASK-)' | ForEach-Object -Begin {'# Theo dõi công việc'} -Process {
 if($_ -match '^## TASK-(\d+).*'){
 $id=$Matches[1]
 $priority=if([int]$id -lt 300){'P0'}else{'P1'}
 $info=$state[$id] ?? 'TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước'
 $head,$body=$_ -split "`n",2
 if($info.StartsWith("DONE")){$body=$body.Replace("- [ ]","- [x]")}
 elseif($state.ContainsKey($id)){
  $body=$body -replace "(?m)^- \[ \] (?=(Tạo hệ thống layer trang phục|Tạo hệ thống layer tóc|Tạo hệ thống layer pháp bảo|Tạo hệ thống biểu cảm|Tạo tài nguyên placeholder có thể thay thế|Animation Transition|Nhận diện mép cửa sổ|Nhận diện vị trí chuột|Đọc tên icon|Theo dõi thay đổi vị trí cửa sổ|Ngồi trên icon|Đi bộ trên mép cửa sổ|Ngồi đung đưa chân|Ngự kiếm phi hành|Tự đi dạo|Tự đả tọa|Tự ngủ|Tự khám phá icon|Hiệu ứng linh khí|Hiệu ứng kiếm khí|Hiệu ứng ngự kiếm|Hiệu ứng ánh sáng|Tùy chỉnh chất lượng hiệu ứng|Hiệu ứng hoa sen|Hiệu ứng trái tim|Hiệu ứng đám mây|Hiệu ứng pháp trận|Hiệu ứng thiên lôi|Hiện/ẩn nhân vật|Mở hồ sơ nhân vật|Tính thời gian còn lại|Phát hiện đủ điều kiện đột phá|Hoạt ảnh đả tọa|Hiệu ứng hội tụ linh khí|Hiệu ứng thiên kiếp|Mở khóa phần thưởng|Lưu dữ liệu ngay lập tức|Trang phục mặc định|Thay đổi màu sắc|Thay trang phục|Linh kiếm cơ bản|Ảnh đại diện|Thời gian đến tầng tiếp theo|Thời gian đến cảnh giới tiếp theo|Phần thưởng tiếp theo|Lịch sử đột phá|Trạng thái bộ đếm|Nguyên nhân tạm dừng tính tu vi|Tạo cấu trúc quản lý Sprite|Tạo cấu trúc quản lý Animation|Chuẩn hóa định dạng tài nguyên nhân vật|Sprite Sheet Loader|Frame Scheduler|Kiểm tra tài nguyên thiếu hoặc lỗi|Tạo Character Manifest|Cửa sổ không viền|Nền trong suốt|Animation Controller|Animation Loop|Lật hướng nhân vật|Nhận diện vị trí icon Desktop|Nhận diện kích thước icon|Nhận diện vùng màn hình khả dụng|Tự lựa chọn hành động|Sử dụng monotonic clock|Theo dõi thời gian phiên hiện tại|Theo dõi tổng thời gian|Không cộng thời gian offline|Tính tu vi|Tính cảnh giới|Tính tầng hiện tại|Đọc cấu hình cảnh giới từ JSON|Tự động tăng tầng|Quản lý lịch sử đột phá|SQLite schema|Transaction|Checkpoint|Backup|Tên nhân vật|Tổng tu vi|Thời gian hôm nay|Thời gian phiên hiện tại|Thanh tiến trình)\.)","- [x] "
 }
 "$head`n`nƯu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại`n---|---|---|---|---|---|---|---`n$priority | $previous | $info`n$body"
 $previous="TASK-$id"
 }
} | Set-Content TASKS.md
