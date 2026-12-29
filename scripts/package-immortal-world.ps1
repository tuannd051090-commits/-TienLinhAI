param(
    [string]$OutputDir = "dist/ImmortalWorld"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    Write-Host "Publishing TienLinhAI self-contained win-x64 to $OutputDir..."
    dotnet publish src/Desktop -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -o $OutputDir

    Copy-Item "THIRD_PARTY_NOTICES.md" (Join-Path $OutputDir "THIRD_PARTY_NOTICES.md") -Force
    Copy-Item "README.md" (Join-Path $OutputDir "README.md") -Force

    # Ensure full character HD V3 sprites, VFX, spells, all Immortal Scenes, and wallpapers are copied cleanly
    $destChar = Join-Path $OutputDir "assets\characters\thanh-y"
    $destScenes = Join-Path $OutputDir "assets\scenes"
    $destWallpapers = Join-Path $OutputDir "assets\wallpapers"
    New-Item -ItemType Directory -Force -Path $destChar, $destScenes, $destWallpapers | Out-Null
    Copy-Item "assets\characters\thanh-y\*" $destChar -Recurse -Force
    Copy-Item "assets\scenes\*" $destScenes -Recurse -Force
    if (Test-Path "assets\wallpapers") {
        Copy-Item "assets\wallpapers\*" $destWallpapers -Recurse -Force
    }
    if (Test-Path "assets\audio") {
        $destAudio = Join-Path $OutputDir "assets\audio"
        New-Item -ItemType Directory -Force -Path $destAudio | Out-Null
        Copy-Item "assets\audio\*" $destAudio -Recurse -Force
    }

    # Generate clean startup and uninstall helper scripts
    $installCmd = @"
@echo off
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "TienLinhAI" /t REG_SZ /d "\"%~dp0TienLinhAI.exe\"" /f
echo Da dang ky khoi dong cung Windows.
"@
    Set-Content -Path (Join-Path $OutputDir "Install-Startup.cmd") -Value $installCmd -Encoding ASCII

    $uninstallCmd = @"
@echo off
taskkill /IM TienLinhAI.exe /F >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "TienLinhAI" /f >nul 2>&1
echo Da go khoi dong cung Windows. De xoa du lieu, hay xoa thu muc %LOCALAPPDATA%\TienLinhAI.
"@
    Set-Content -Path (Join-Path $OutputDir "Uninstall-Cleanup.cmd") -Value $uninstallCmd -Encoding ASCII

    $exePath = Join-Path $OutputDir "TienLinhAI.exe"
    $hash = (Get-FileHash $exePath -Algorithm SHA256).Hash
    Set-Content -Path (Join-Path $OutputDir "SHA256.txt") -Value "$hash  TienLinhAI.exe" -Encoding ASCII
    Write-Host "Package ready at $OutputDir (SHA256: $hash)"
}
finally {
    Pop-Location
}
