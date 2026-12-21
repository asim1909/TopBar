# Regenerate the multi-resolution application and notification area icon.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$stream = [IO.MemoryStream]::new()
$writer = [IO.BinaryWriter]::new($stream)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)
$images = [IO.MemoryStream]::new()
foreach ($size in $sizes) {
    $bitmap = [Drawing.Bitmap]::new($size, $size)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($size/64, $size/64)
    $mint = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#97EFCC'))
    $ink = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#111614'))
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    $shape.AddArc(1, 1, 30, 30, 180, 90)
    $shape.AddArc(33, 1, 30, 30, 270, 90)
    $shape.AddArc(33, 33, 30, 30, 0, 90)
    $shape.AddArc(1, 33, 30, 30, 90, 90)
    $shape.CloseFigure()
    $g.FillPath($mint, $shape)
    $pen = [Drawing.Pen]::new($ink, 10)
    $pen.StartCap = $pen.EndCap = 'Round'
    $g.DrawLine($pen, 15, 19, 49, 19)
    $g.DrawLine($pen, 32, 34, 32, 48)
    $png = [IO.MemoryStream]::new()
    $bitmap.Save($png, [Drawing.Imaging.ImageFormat]::Png)
    $writer.Write([byte]($size % 256))
    $writer.Write([byte]($size % 256))
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$png.Length)
    $writer.Write([uint32](6 + 16*$sizes.Count + $images.Length))
    $png.WriteTo($images)
    foreach ($item in $png, $pen, $shape, $mint, $ink, $g, $bitmap) { $item.Dispose() }
}
$images.WriteTo($stream)
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'TopBar.ico'), $stream.ToArray())
$images.Dispose()
$writer.Dispose()
$stream.Dispose()
