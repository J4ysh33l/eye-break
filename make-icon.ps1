# Draws the logo, an eye whose pupil is a clock face, into EyeBreak.ico and logo.png.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$teal = [Drawing.Color]::FromArgb(22, 72, 80)
$darkTeal = [Drawing.Color]::FromArgb(14, 42, 48)
$cream = [Drawing.Color]::FromArgb(255, 248, 235)
$amber = [Drawing.Color]::FromArgb(245, 176, 76)

function New-RoundedSquare($size, $radius) {
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $corner = 2 * $radius
    $path.AddArc(0, 0, $corner, $corner, 180, 90)
    $path.AddArc($size - $corner, 0, $corner, $corner, 270, 90)
    $path.AddArc($size - $corner, $size - $corner, $corner, $corner, 0, 90)
    $path.AddArc(0, $size - $corner, $corner, $corner, 90, 90)
    $path.CloseFigure()
    $path
}

function Add-Circle($graphics, $color, $radius) {
    $brush = New-Object Drawing.SolidBrush $color
    $graphics.FillEllipse($brush, 128 - $radius, 128 - $radius, 2 * $radius, 2 * $radius)
}

# Everything is drawn on a 256 x 256 grid and scaled to the requested size.
function New-LogoPng($size) {
    $bitmap = New-Object Drawing.Bitmap $size, $size
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.PixelOffsetMode = 'HighQuality'
    $graphics.ScaleTransform($size / 256, $size / 256)
    $graphics.FillPath((New-Object Drawing.SolidBrush $teal), (New-RoundedSquare 256 58))

    $eye = New-Object Drawing.Drawing2D.GraphicsPath
    $eye.AddBezier(20, 128, 70, 36, 186, 36, 236, 128)
    $eye.AddBezier(236, 128, 186, 220, 70, 220, 20, 128)
    $graphics.FillPath((New-Object Drawing.SolidBrush $cream), $eye)

    Add-Circle $graphics $amber 60
    Add-Circle $graphics $darkTeal 40

    # The clock hands would only be a smudge at the smallest sizes.
    if ($size -ge 48) {
        $hand = New-Object Drawing.Pen $cream, 9
        $hand.StartCap = $hand.EndCap = $hand.LineJoin = 'Round'
        $hands = [Drawing.PointF[]]@('128,102', '128,128', '146,138' | ForEach-Object {
            $x, $y = $_ -split ','
            New-Object Drawing.PointF $x, $y
        })
        $graphics.DrawLines($hand, $hands)
    }

    $stream = New-Object IO.MemoryStream
    $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
    , $stream.ToArray()
}

$sizes = 16, 20, 24, 32, 48, 64, 256
$images = @{}
foreach ($size in $sizes) { $images[$size] = New-LogoPng $size }
[IO.File]::WriteAllBytes("$PSScriptRoot\logo.png", $images[256])

# An .ico file is a small header, one 16-byte entry per image, then the images themselves.
$writer = New-Object IO.BinaryWriter ([IO.File]::Create("$PSScriptRoot\EyeBreak.ico"))
foreach ($value in 0, 1, $sizes.Count) { $writer.Write([uint16]$value) }
$offset = 6 + 16 * $sizes.Count
foreach ($size in $sizes) {
    $sizeByte = [byte]($size % 256)   # 0 means 256
    foreach ($value in $sizeByte, $sizeByte, [byte]0, [byte]0) { $writer.Write($value) }
    foreach ($value in 1, 32) { $writer.Write([uint16]$value) }
    $writer.Write([uint32]$images[$size].Length)
    $writer.Write([uint32]$offset)
    $offset += $images[$size].Length
}
foreach ($size in $sizes) { $writer.Write([byte[]]$images[$size]) }
$writer.Close()
