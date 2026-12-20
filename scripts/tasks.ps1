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
  $body=$body -replace "(?m)^- \[ \] (?=(Tạo Character Manifest|Cửa sổ không viền|Nền trong suốt|Animation Controller|Animation Loop|Lật hướng nhân vật|Nhận diện vị trí icon Desktop|Nhận diện kích thước icon|Nhận diện vùng màn hình khả dụng|Tự lựa chọn hành động|Sử dụng monotonic clock|Theo dõi thời gian phiên hiện tại|Theo dõi tổng thời gian|Không cộng thời gian offline|Tính tu vi|Tính cảnh giới|Tính tầng hiện tại|Đọc cấu hình cảnh giới từ JSON|Tự động tăng tầng|Quản lý lịch sử đột phá|SQLite schema|Transaction|Checkpoint|Backup|Tên nhân vật|Tổng tu vi|Thời gian hôm nay|Thời gian phiên hiện tại|Thanh tiến trình)\.)","- [x] "
 }
 "$head`n`nƯu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại`n---|---|---|---|---|---|---|---`n$priority | $previous | $info`n$body"
 $previous="TASK-$id"
 }
} | Set-Content TASKS.md

