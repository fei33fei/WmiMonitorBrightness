$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function Put-UInt16([byte[]]$buf, [int]$off, [int]$val) {
    $buf[$off]   = [byte]($val -band 0xFF)
    $buf[$off+1] = [byte](($val -shr 8) -band 0xFF)
}
function Put-UInt32([byte[]]$buf, [int]$off, [int]$val) {
    $buf[$off]   = [byte]($val -band 0xFF)
    $buf[$off+1] = [byte](($val -shr 8) -band 0xFF)
    $buf[$off+2] = [byte](($val -shr 16) -band 0xFF)
    $buf[$off+3] = [byte](($val -shr 24) -band 0xFF)
}

$parent = Split-Path -Parent $PSScriptRoot
$jpg = Get-ChildItem -Path $parent -Filter '*.jpg' | Select-Object -First 1
if (-not $jpg) { throw 'source jpg not found' }
$src = $jpg.FullName
$out = [System.IO.Path]::ChangeExtension($src, '.ico')
$sizes = @(16, 24, 32, 48, 64, 128, 256)

$orig = [System.Drawing.Image]::FromFile($src)
$entries = @()

foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($orig, (New-Object System.Drawing.Rectangle(0, 0, $s, $s)))
    $g.Dispose()

    $rect = New-Object System.Drawing.Rectangle(0, 0, $s, $s)
    $locked = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $xor = New-Object byte[] ($locked.Stride * $s)
    [System.Runtime.InteropServices.Marshal]::Copy($locked.Scan0, $xor, 0, $xor.Length)
    $bmp.UnlockBits($locked)
    $bmp.Dispose()

    $andRow = [int]([Math]::Floor(($s + 31) / 32) * 4)
    $and = New-Object byte[] ($andRow * $s)

    $bi = New-Object byte[] 40
    Put-UInt32 $bi 0 40
    Put-UInt32 $bi 4 $s
    Put-UInt32 $bi 8 ($s * 2)
    Put-UInt16 $bi 12 1
    Put-UInt16 $bi 14 32
    Put-UInt32 $bi 16 0
    Put-UInt32 $bi 20 ($xor.Length + $and.Length)

    $img = New-Object byte[] (40 + $xor.Length + $and.Length)
    [Array]::Copy($bi, 0, $img, 0, 40)
    [Array]::Copy($xor, 0, $img, 40, $xor.Length)
    [Array]::Copy($and, 0, $img, 40 + $xor.Length, $and.Length)

    $entries += , ([pscustomobject]@{ Size = $s; Data = $img })
}
$orig.Dispose()

$count = $entries.Count
$header = New-Object byte[] 6
Put-UInt16 $header 0 0
Put-UInt16 $header 2 1
Put-UInt16 $header 4 $count

$offset = 6 + 16 * $count
$dir = New-Object byte[] (16 * $count)
for ($i = 0; $i -lt $count; $i++) {
    $e = $entries[$i]
    $dim = if ($e.Size -ge 256) { 0 } else { $e.Size }
    $base = $i * 16
    $dir[$base] = [byte]$dim
    $dir[$base+1] = [byte]$dim
    Put-UInt16 $dir ($base+4) 1
    Put-UInt16 $dir ($base+6) 32
    Put-UInt32 $dir ($base+8) $e.Data.Length
    Put-UInt32 $dir ($base+12) $offset
    $offset += $e.Data.Length
}

$ms = New-Object System.IO.MemoryStream
$ms.Write($header, 0, $header.Length)
$ms.Write($dir, 0, $dir.Length)
foreach ($e in $entries) { $ms.Write($e.Data, 0, $e.Data.Length) }
[System.IO.File]::WriteAllBytes($out, $ms.ToArray())
$ms.Dispose()

$fi = Get-Item $out
"ICO written: $($fi.FullName) $($fi.Length) bytes, sizes: $($sizes -join ',')"
foreach ($s in @(16,32,48,256)) {
    $ico = New-Object System.Drawing.Icon($out, $s, $s)
    "  load " + $s + "px -> " + $ico.Width + "x" + $ico.Height
    $ico.Dispose()
}
