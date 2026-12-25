param(
    [string]$PackageDir = "dist/InstallerStage",
    [string]$OutputDir = "dist/Installer"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if (Test-Path $PackageDir) {
        Remove-Item $PackageDir -Recurse -Force
    }
    Write-Host "Publishing fresh package to $PackageDir..."
    & (Join-Path $PSScriptRoot "package-immortal-world.ps1") -OutputDir $PackageDir

    $payloadZip = Join-Path $root "src\Installer\payload.zip"
    if (Test-Path $payloadZip) {
        Remove-Item $payloadZip -Force
    }

    Write-Host "Compressing $PackageDir into $payloadZip..."
    Compress-Archive -Path (Join-Path $PackageDir "*") -DestinationPath $payloadZip -CompressionLevel Optimal

    Write-Host "Building self-contained TienLinhAI-Setup.exe..."
    dotnet publish src/Installer/Installer.csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -o $OutputDir

    $setupExe = Join-Path $OutputDir "TienLinhAI-Setup.exe"
    $hash = (Get-FileHash $setupExe -Algorithm SHA256).Hash
    Set-Content -Path (Join-Path $OutputDir "SHA256.txt") -Value "$hash  TienLinhAI-Setup.exe" -Encoding ASCII
    $sizeMb = [math]::Round((Get-Item $setupExe).Length / 1MB, 2)
    Write-Host "Installer ready: $setupExe ($sizeMb MB, SHA256: $hash)"
}
finally {
    if (Test-Path (Join-Path $root "src\Installer\payload.zip")) {
        Remove-Item (Join-Path $root "src\Installer\payload.zip") -Force
    }
    Pop-Location
}
