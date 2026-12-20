$spec=Get-Content docs/SPEC.md -Raw
$previous='—'
$state=Get-Content docs/status.json -Raw | ConvertFrom-Json -AsHashtable
$spec.Substring(0,$spec.IndexOf('# XI.')) -split '(?m)(?=^## TASK-)' | ForEach-Object -Begin {'# Theo dõi công việc'} -Process {
 if($_ -match '^## TASK-(\d+).*'){
 $id=$Matches[1]
 $priority=if([int]$id -lt 300){'P0'}else{'P1'}
 $info=$state[$id] ?? 'TODO | — | chưa build | chưa test | — | Chờ giai đoạn trước'
 $head,$body=$_ -split "`n",2
 "$head`n`nƯu tiên | Sau | Trạng thái | Tệp | Build | Test | Commit | Còn lại`n---|---|---|---|---|---|---|---`n$priority | $previous | $info`n$body"
 $previous="TASK-$id"
 }
} | Set-Content TASKS.md
