[CmdletBinding()]
param([string]$OutputPath = (Join-Path $PSScriptRoot '../docs/brand/birdblob-card.png'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function Color([string]$hex) { [Drawing.ColorTranslator]::FromHtml($hex) }

function RoundedRect([int]$x, [int]$y, [int]$w, [int]$h, [int]$radius) {
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    $d = 2 * $radius
    $shape.AddArc($x, $y, $d, $d, 180, 90)
    $shape.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $shape.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $shape.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $shape.CloseFigure()
    $shape
}

function Fill([Drawing.Drawing2D.GraphicsPath]$shape, [string]$hex) {
    $brush = [Drawing.SolidBrush]::new((Color $hex))
    try { $graphics.FillPath($brush, $shape) } finally { $brush.Dispose() }
}

function Box([int]$x, [int]$y, [int]$w, [int]$h, [string]$hex) {
    $brush = [Drawing.SolidBrush]::new((Color $hex))
    try { $graphics.FillRectangle($brush, $x, $y, $w, $h) } finally { $brush.Dispose() }
}

function Stroke([Drawing.Drawing2D.GraphicsPath]$shape, [string]$hex) {
    $pen = [Drawing.Pen]::new((Color $hex), 2)
    try { $graphics.DrawPath($pen, $shape) } finally { $pen.Dispose() }
}

function Caption([string]$text, [string]$family, [int]$size, [Drawing.FontStyle]$style, [int]$y, [int]$height, [string]$hex) {
    $font = [Drawing.Font]::new($family, $size, $style, [Drawing.GraphicsUnit]::Pixel)
    $brush = [Drawing.SolidBrush]::new((Color $hex))
    $format = [Drawing.StringFormat]::new()
    try {
        $format.Alignment = $format.LineAlignment = [Drawing.StringAlignment]::Center
        $format.FormatFlags = [Drawing.StringFormatFlags]::NoWrap
        $graphics.DrawString($text, $font, $brush, [Drawing.RectangleF]::new(44, $y, 1112, $height), $format)
    } finally {
        $format.Dispose()
        $brush.Dispose()
        $font.Dispose()
    }
}

$card = [Drawing.Bitmap]::new(1200, 692)
$graphics = [Drawing.Graphics]::FromImage($card)
$shadow = RoundedRect 16 18 1172 664 28
$paper = RoundedRect 12 10 1172 664 28
$stage = RoundedRect 42 40 1112 314 18
$appIcon = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot '../assets/icons/icon.png'))
try {
    $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.TextRenderingHint = [Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    Fill $shadow '#c7c2ac'
    Fill $paper '#f7f1e2'
    Stroke $paper '#c6bea6'

    Fill $stage '#edf0e5'
    $graphics.SetClip($stage)
    Box 441 40 316 314 '#d7e3cd'
    Box 441 40 2 314 '#cad7bd'
    Box 755 40 2 314 '#cad7bd'
    # Two small marks frame the Windows icon without touching its pixels.
    Box 705 104 4 20 '#889c76'
    Box 697 112 20 4 '#889c76'
    Box 487 273 5 5 '#a7b799'
    $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
    $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
    $bounds = [Drawing.Rectangle]::new(471, 68, $appIcon.Width, $appIcon.Height)
    $graphics.DrawImage($appIcon, $bounds, 0, 0, $appIcon.Width, $appIcon.Height, [Drawing.GraphicsUnit]::Pixel)
    $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Default
    $graphics.ResetClip()
    Stroke $stage '#ced4c3'

    Caption 'birdblob.' 'Segoe UI' 94 Bold 365 111 '#233c2f'
    Caption '小小鸟团子，陪在你身边。' 'Microsoft YaHei UI' 34 Regular 486 52 '#344c3a'
    Caption 'Little blobs by your side.' 'Georgia' 29 Italic 543 43 '#526651'
    Box 42 618 1112 1 '#d2c9b4'
    Caption 'A cozy desktop bird companion.' 'Segoe UI' 23 Regular 628 32 '#526651'

    $fullPath = [IO.Path]::GetFullPath($OutputPath)
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($fullPath)) | Out-Null
    $card.Save($fullPath, [Drawing.Imaging.ImageFormat]::Png)
    Get-Item -LiteralPath $fullPath
} finally {
    $appIcon.Dispose()
    $stage.Dispose()
    $paper.Dispose()
    $shadow.Dispose()
    $graphics.Dispose()
    $card.Dispose()
}
