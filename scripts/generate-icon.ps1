$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$portraitPath = Join-Path $root "assets\characters\thanh-y\spells\poses\standing-cast.png"
$sealPath = Join-Path $root "assets\characters\thanh-y\spells\textures\sword-seal.png"
$icoOut = Join-Path $root "assets\app.ico"
$previewOut = Join-Path $root "assets\app-icon-preview.png"

$portrait = [System.Drawing.Bitmap]::FromFile($portraitPath)
$seal = [System.Drawing.Bitmap]::FromFile($sealPath)

$master = New-Object System.Drawing.Bitmap(256, 256, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($master)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

# 1. Deep purple radial background strictly inside the inner seal ring
$bgPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$bgPath.AddEllipse(46, 46, 164, 164)
$pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($bgPath)
$pgb.CenterColor = [System.Drawing.Color]::FromArgb(255, 62, 36, 114)
$pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(255, 22, 12, 46))
$g.FillPath($pgb, $bgPath)
$pgb.Dispose()
$bgPath.Dispose()

# 2. Clipped portrait of Thanh Y (face, eyes, hair crown)
$clipPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$clipPath.AddEllipse(48, 48, 160, 160)
$state = $g.Save()
$g.SetClip($clipPath)
$srcRect = New-Object System.Drawing.RectangleF(100, 14, 490, 490)
$dstRect = New-Object System.Drawing.RectangleF(46, 46, 164, 164)
$g.DrawImage($portrait, $dstRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
$g.Restore($state)
$clipPath.Dispose()

# 3. Sword-seal golden-purple halo frame on top
$g.DrawImage($seal, 0, 0, 256, 256)

$g.Dispose()
$portrait.Dispose()
$seal.Dispose()

$master.Save($previewOut, [System.Drawing.Imaging.ImageFormat]::Png)

# 4. Write multi-resolution ICO (PNG-compressed entries)
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$entries = @()
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $gs = [System.Drawing.Graphics]::FromImage($bmp)
    $gs.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $gs.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $gs.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $gs.DrawImage($master, 0, 0, $s, $s)
    $gs.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    $entries += ,@($s, $ms.ToArray())
    $ms.Dispose()
}
$master.Dispose()

$fs = [System.IO.File]::Create($icoOut)
$bw = New-Object System.IO.BinaryWriter($fs)
# ICONDIR header: reserved(2)=0, type(2)=1, count(2)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$entries.Count)

$offset = 6 + (16 * $entries.Count)
foreach ($entry in $entries) {
    $sz = [int]$entry[0]
    $bytes = [byte[]]$entry[1]
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($dim)              # width
    $bw.Write($dim)              # height
    $bw.Write([byte]0)           # color count
    $bw.Write([byte]0)           # reserved
    $bw.Write([uint16]1)         # planes
    $bw.Write([uint16]32)        # bit count
    $bw.Write([uint32]$bytes.Length)
    $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}
foreach ($entry in $entries) {
    $bw.Write([byte[]]$entry[1])
}
$bw.Dispose()
$fs.Dispose()

Write-Host "Generated $icoOut and $previewOut"
