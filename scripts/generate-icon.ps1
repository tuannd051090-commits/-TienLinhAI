$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $root "assets\app-icon-source.png"
$icoOut = Join-Path $root "assets\app.ico"
$previewOut = Join-Path $root "assets\app-icon-preview.png"

$raw = [System.Drawing.Bitmap]::FromFile($sourcePath)
$w = $raw.Width
$h = $raw.Height

# Copy into LockBits-friendly ARGB32 bitmap
$src = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gSrc = [System.Drawing.Graphics]::FromImage($src)
$gSrc.DrawImage($raw, 0, 0, $w, $h)
$gSrc.Dispose()
$raw.Dispose()

# Read all pixels into a byte[] (BGRA)
$rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
$bmpData = $src.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadWrite, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$byteCount = [Math]::Abs($bmpData.Stride) * $h
$pixels = New-Object byte[] $byteCount
[System.Runtime.InteropServices.Marshal]::Copy($bmpData.Scan0, $pixels, 0, $byteCount)
$stride = $bmpData.Stride

function Is-BgWhite([byte[]]$px, [int]$idx) {
    $b = $px[$idx]; $g = $px[$idx + 1]; $r = $px[$idx + 2]; $a = $px[$idx + 3]
    if ($a -lt 16) { return $true }
    $maxC = [Math]::Max($r, [Math]::Max($g, $b))
    $minC = [Math]::Min($r, [Math]::Min($g, $b))
    return ($minC -ge 235) -and (($maxC - $minC) -le 22)
}

# Flood-fill from all 4 borders to remove outer white background only
$visited = New-Object bool[] ($w * $h)
$bgMask = New-Object bool[] ($w * $h)
$queue = New-Object System.Collections.Generic.Queue[int]

for ($x = 0; $x -lt $w; $x++) {
    foreach ($y in @(0, ($h - 1))) {
        $p = $y * $w + $x
        if (-not $visited[$p]) {
            $visited[$p] = $true
            if (Is-BgWhite $pixels ($y * $stride + $x * 4)) {
                $bgMask[$p] = $true
                $queue.Enqueue($p)
            }
        }
    }
}
for ($y = 1; $y -lt ($h - 1); $y++) {
    foreach ($x in @(0, ($w - 1))) {
        $p = $y * $w + $x
        if (-not $visited[$p]) {
            $visited[$p] = $true
            if (Is-BgWhite $pixels ($y * $stride + $x * 4)) {
                $bgMask[$p] = $true
                $queue.Enqueue($p)
            }
        }
    }
}

$dx = @(-1, 1, 0, 0)
$dy = @(0, 0, -1, 1)
while ($queue.Count -gt 0) {
    $cur = $queue.Dequeue()
    $cx = $cur % $w
    $cy = [int][Math]::Floor($cur / $w)
    for ($d = 0; $d -lt 4; $d++) {
        $nx = $cx + $dx[$d]
        $ny = $cy + $dy[$d]
        if ($nx -ge 0 -and $nx -lt $w -and $ny -ge 0 -and $ny -lt $h) {
            $np = $ny * $w + $nx
            if (-not $visited[$np]) {
                $visited[$np] = $true
                if (Is-BgWhite $pixels ($ny * $stride + $nx * 4)) {
                    $bgMask[$np] = $true
                    $queue.Enqueue($np)
                }
            }
        }
    }
}

# Apply transparency + 1px anti-aliased fringe softening
for ($y = 0; $y -lt $h; $y++) {
    for ($x = 0; $x -lt $w; $x++) {
        $p = $y * $w + $x
        $idx = $y * $stride + $x * 4
        if ($bgMask[$p]) {
            $pixels[$idx + 3] = 0
            continue
        }

        # Check if adjacent to removed background for smooth edge feathering
        $nearBg = $false
        for ($d = 0; $d -lt 4; $d++) {
            $nx = $x + $dx[$d]; $ny = $y + $dy[$d]
            if ($nx -ge 0 -and $nx -lt $w -and $ny -ge 0 -and $ny -lt $h) {
                if ($bgMask[$ny * $w + $nx]) { $nearBg = $true; break }
            }
        }
        if ($nearBg) {
            $b = $pixels[$idx]; $g = $pixels[$idx + 1]; $r = $pixels[$idx + 2]
            $minC = [Math]::Min($r, [Math]::Min($g, $b))
            $maxC = [Math]::Max($r, [Math]::Max($g, $b))
            if ($minC -ge 205 -and ($maxC - $minC) -le 30) {
                $newA = [int][Math]::Min(255, [Math]::Max(0, (255 - $minC) * 5))
                if ($newA -lt $pixels[$idx + 3]) {
                    $pixels[$idx + 3] = [byte]$newA
                }
            }
        }
    }
}

[System.Runtime.InteropServices.Marshal]::Copy($pixels, 0, $bmpData.Scan0, $byteCount)
$src.UnlockBits($bmpData)

# Find tight bounding box of non-transparent pixels
$minX = $w; $minY = $h; $maxX = -1; $maxY = -1
for ($y = 0; $y -lt $h; $y++) {
    for ($x = 0; $x -lt $w; $x++) {
        $idx = $y * $stride + $x * 4
        if ($pixels[$idx + 3] -gt 8) {
            if ($x -lt $minX) { $minX = $x }
            if ($y -lt $minY) { $minY = $y }
            if ($x -gt $maxX) { $maxX = $x }
            if ($y -gt $maxY) { $maxY = $y }
        }
    }
}

$cropW = [Math]::Max(1, $maxX - $minX + 1)
$cropH = [Math]::Max(1, $maxY - $minY + 1)

$master = New-Object System.Drawing.Bitmap(256, 256, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($master)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

$pad = 6.0
$avail = 256.0 - 2.0 * $pad
$scale = [Math]::Min($avail / $cropW, $avail / $cropH)
$drawW = $cropW * $scale
$drawH = $cropH * $scale
$drawX = (256.0 - $drawW) / 2.0
$drawY = (256.0 - $drawH) / 2.0

$srcRect = New-Object System.Drawing.RectangleF($minX, $minY, $cropW, $cropH)
$dstRect = New-Object System.Drawing.RectangleF($drawX, $drawY, $drawW, $drawH)
$g.DrawImage($src, $dstRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)

$g.Dispose()
$src.Dispose()

$master.Save($previewOut, [System.Drawing.Imaging.ImageFormat]::Png)

# Write multi-resolution ICO (PNG-compressed entries)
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
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$entries.Count)

$offset = 6 + (16 * $entries.Count)
foreach ($entry in $entries) {
    $sz = [int]$entry[0]
    $bytes = [byte[]]$entry[1]
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($dim)
    $bw.Write($dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$bytes.Length)
    $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}
foreach ($entry in $entries) {
    $bw.Write([byte[]]$entry[1])
}
$bw.Dispose()
$fs.Dispose()

Write-Host "Generated transparent-bg $icoOut and $previewOut (crop: ${cropW}x${cropH})"
