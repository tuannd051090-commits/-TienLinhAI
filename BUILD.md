# Build Windows x64

Dùng .NET 10 SDK với Windows Desktop. Tại thư mục gốc chạy PowerShell. Nếu dùng SDK đã cài toàn máy, bỏ qua hai dòng đầu.

```powershell
$env:DOTNET_ROOT="$PWD\.tools\dotnet"
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet publish src/Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o dist/Portable
Get-FileHash dist/Portable/TienLinhAI.exe -Algorithm SHA256
```

NuGet cần mạng trong lần khôi phục đầu. Các JSON cấu hình được nhúng khi biên dịch. SQLite dùng winsqlite3 của Windows. Chạy scripts/tasks.ps1 trong PowerShell 7 để tạo lại TASKS.md từ docs/SPEC.md và docs/status.json.

## Dự phòng

scripts/offline.ps1 dùng Roslyn đi kèm PowerShell 7.7 trên máy phát triển và .NET Framework 4.8. Script biên dịch riêng vào dist, nạp XAML lúc chạy và thay DI bằng khởi tạo trực tiếp. Dùng để kiểm tra hình ảnh và logic khi không tải được SDK. Bản phân phối chính nằm riêng ở dist/Portable.
