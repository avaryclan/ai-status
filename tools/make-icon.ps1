# Draws src\app.ico (Windows) and macos\AppIcon.icns: a status ring with the four-point "AI" spark inside. Run with PowerShell 7.
param([string]$Preview)
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\src\app.ico'

function New-IconBitmap([int]$n, [double]$scale = 1) {
    $b = [Drawing.Bitmap]::new($n, $n)
    $g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'

    # macOS icons keep an empty margin around the tile
    $g.TranslateTransform([float]($n * (1 - $scale) / 2), [float]($n * (1 - $scale) / 2)); $g.ScaleTransform($scale, $scale)

    # dark tile
    $tile = [Drawing.Drawing2D.GraphicsPath]::new(); $d = $n * 0.44; $e = $n - $d
    $tile.AddArc(0, 0, $d, $d, 180, 90); $tile.AddArc($e, 0, $d, $d, 270, 90)
    $tile.AddArc($e, $e, $d, $d, 0, 90); $tile.AddArc(0, $e, $d, $d, 90, 90); $tile.CloseFigure()
    $bg = [Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.PointF]::new(0, 0), [Drawing.PointF]::new($n, $n),
        [Drawing.Color]::FromArgb(0x2B, 0x30, 0x4A), [Drawing.Color]::FromArgb(0x14, 0x16, 0x22))
    $g.FillPath($bg, $tile)

    # ring, 70 % full; thicker and closer to the edge at small sizes
    $small = $n -le 24
    $w = $n * ($small ? 0.13 : 0.105); $m = $n * ($small ? 0.08 : 0.13) + $w / 2; $s = $n - 2 * $m
    $g.DrawEllipse([Drawing.Pen]::new([Drawing.Color]::FromArgb(70, 255, 255, 255), $w), [float]$m, [float]$m, [float]$s, [float]$s)
    $pen = [Drawing.Pen]::new([Drawing.Color]::FromArgb(0x38, 0xC9, 0x96), $w)
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $g.DrawArc($pen, [float]$m, [float]$m, [float]$s, [float]$s, -90, 252)

    # spark: four points joined by curves pulled towards the centre
    $c = $n / 2; $r = $n * ($small ? 0.27 : 0.235); $k = $r * 0.16
    $p = { param($x, $y) [Drawing.PointF]::new($c + $x, $c + $y) }
    $spark = [Drawing.Drawing2D.GraphicsPath]::new()
    $spark.AddBezier((& $p 0 (-$r)), (& $p $k (-$k)), (& $p $k (-$k)), (& $p $r 0))
    $spark.AddBezier((& $p $r 0), (& $p $k $k), (& $p $k $k), (& $p 0 $r))
    $spark.AddBezier((& $p 0 $r), (& $p (-$k) $k), (& $p (-$k) $k), (& $p (-$r) 0))
    $spark.AddBezier((& $p (-$r) 0), (& $p (-$k) (-$k)), (& $p (-$k) (-$k)), (& $p 0 (-$r)))
    $g.FillPath([Drawing.Brushes]::White, $spark)
    $g.Dispose()
    return $b
}

$images = foreach ($n in 16, 20, 24, 32, 48, 64, 256) {
    $ms = [IO.MemoryStream]::new()
    (New-IconBitmap $n).Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    [pscustomobject]@{ Size = $n; Png = $ms.ToArray() }
}
$bw = [IO.BinaryWriter]::new([IO.File]::Create($out))
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($i in $images) {
    $size = [byte]($i.Size % 256)   # 0 stands for 256
    $bw.Write($size); $bw.Write($size); $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$i.Png.Length); $bw.Write([uint32]$offset)
    $offset += $i.Png.Length
}
foreach ($i in $images) { $bw.Write([byte[]]$i.Png) }
$bw.Dispose()

# icns: big-endian blocks of type, length and a PNG
function Write-BigEndian($writer, [uint32]$value) { $b = [BitConverter]::GetBytes($value); [Array]::Reverse($b); $writer.Write($b) }
$blocks = foreach ($i in @(@('ic11', 32), @('ic12', 64), @('ic07', 128), @('ic13', 256), @('ic08', 256), @('ic14', 512), @('ic09', 512), @('ic10', 1024))) {
    $ms = [IO.MemoryStream]::new()
    (New-IconBitmap $i[1] 0.805).Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    [pscustomobject]@{ Type = $i[0]; Png = $ms.ToArray() }
}
$bw = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PSScriptRoot '..\macos\AppIcon.icns')))
$bw.Write([Text.Encoding]::ASCII.GetBytes('icns'))
Write-BigEndian $bw (8 + ($blocks | ForEach-Object { 8 + $_.Png.Length } | Measure-Object -Sum).Sum)
foreach ($b in $blocks) {
    $bw.Write([Text.Encoding]::ASCII.GetBytes($b.Type)); Write-BigEndian $bw (8 + $b.Png.Length); $bw.Write([byte[]]$b.Png)
}
$bw.Dispose()

if ($Preview) {
    $b = [Drawing.Bitmap]::new(720, 280); $g = [Drawing.Graphics]::FromImage($b); $g.Clear([Drawing.Color]::FromArgb(0xE8, 0xEA, 0xEE))
    $g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
    $g.DrawImage((New-IconBitmap 256), 12, 12, 256, 256); $g.DrawImage((New-IconBitmap 16), 290, 12, 128, 128)
    $g.DrawImage((New-IconBitmap 32), 430, 12, 256, 256); $g.DrawImage((New-IconBitmap 16), 290, 160, 16, 16)
    $g.DrawImage((New-IconBitmap 32), 320, 160, 32, 32); $g.DrawImage((New-IconBitmap 48), 290, 205, 48, 48)
    $b.Save($Preview)
}
