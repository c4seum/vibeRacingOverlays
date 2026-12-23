# Draws the logo (assets\logo.svg, and logo-small.svg with bolder shapes for the small icon sizes).
# Usage: .\tools\make-icon.ps1   -> writes assets\logo.png and src\vibeRacingOverlays.App\app.ico (16 to 256 px)
# Only reads <path fill="#..." d="..."> on a square of 256, which is all these two files use.
Add-Type -AssemblyName PresentationCore, WindowsBase
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$out = Join-Path $root 'src\vibeRacingOverlays.App\app.ico'
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256

function Draw($svg, $dc, [int]$s) {
    $dc.PushTransform((New-Object Windows.Media.ScaleTransform ($s / 256), ($s / 256)))
    foreach ($p in $svg.svg.path) {
        $brush = New-Object Windows.Media.SolidColorBrush ([Windows.Media.ColorConverter]::ConvertFromString($p.fill))
        $dc.DrawGeometry($brush, $null, [Windows.Media.Geometry]::Parse('F1 ' + $p.d))
    }
    $dc.Pop()
}

function Get-Png([int]$w, [int]$h, [scriptblock]$paint) {
    $v = New-Object Windows.Media.DrawingVisual
    $dc = $v.RenderOpen(); & $paint $dc; $dc.Close()
    $bmp = New-Object Windows.Media.Imaging.RenderTargetBitmap $w, $h, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($v)
    $enc = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = New-Object IO.MemoryStream
    $enc.Save($ms)
    return , $ms.ToArray()
}

$logo = [xml](Get-Content -Raw (Join-Path $root 'assets\logo.svg'))
$small = [xml](Get-Content -Raw (Join-Path $root 'assets\logo-small.svg'))
function Pick([int]$s) { if ($s -le 32) { $small } else { $logo } }

[IO.File]::WriteAllBytes((Join-Path $root 'assets\logo.png'), (Get-Png 1024 1024 { param($dc) Draw $logo $dc 1024 }))
$images = foreach ($s in $sizes) { , (Get-Png $s $s { param($dc) Draw (Pick $s) $dc $s }) }

# ICO container: header + directory + PNG images
$bw = New-Object IO.BinaryWriter ([IO.File]::Create($out))
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $b = [byte]($sizes[$i] % 256)      # 256 is written as 0
    $bw.Write($b); $bw.Write($b); $bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$images[$i].Length); $bw.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $bw.Write([byte[]]$img) }
$bw.Close()
Write-Host "Wrote $out and assets\logo.png"

# preview for design checks: every size on a dark and a light background
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'app-icon-preview.png'), (Get-Png 640 330 {
    param($dc)
    foreach ($band in @(0, '#202020'), @(165, '#F3F3F3')) {
        $dc.DrawRectangle((New-Object Windows.Media.SolidColorBrush ([Windows.Media.ColorConverter]::ConvertFromString($band[1]))), $null, (New-Object Windows.Rect 0, $band[0], 640, 165))
        $x = 10
        foreach ($s in 16, 24, 32, 48, 64, 128) {
            $dc.PushTransform((New-Object Windows.Media.TranslateTransform $x, ($band[0] + [Math]::Floor((165 - $s) / 2))))
            Draw (Pick $s) $dc $s
            $dc.Pop()
            $x += $s + 16
        }
    }
}))
