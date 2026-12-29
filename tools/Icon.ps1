Add-Type -AssemblyName System.Drawing
function Add-Tile($graphics, $x, $y, $w, $h, $r, $top, $bottom) {
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    $d = 2 * $r
    $shape.AddArc($x,$y,$d,$d,180,90)
    $shape.AddArc(($x+$w-$d),$y,$d,$d,270,90)
    $shape.AddArc(($x+$w-$d),($y+$h-$d),$d,$d,0,90)
    $shape.AddArc($x,($y+$h-$d),$d,$d,90,90)
    $shape.CloseFigure()
    $fill = [Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new($x,$y,$w,$h),[Drawing.ColorTranslator]::FromHtml($top),[Drawing.ColorTranslator]::FromHtml($bottom),65.0)
    $graphics.FillPath($fill,$shape)
    $shape.Dispose()
    $fill.Dispose()
}
$out = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PSScriptRoot '../src/SideDock.ico')))
$sizes = 16,20,24,32,40,48,64,128,256
$out.Write([int16]0)
$out.Write([int16]1)
$out.Write([int16]$sizes.Count)
$offset = 6 + 16*$sizes.Count
$all = [IO.MemoryStream]::new()
foreach ($n in $sizes) {
    $bitmap = [Drawing.Bitmap]::new($n,$n)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform(($n/256.0),($n/256.0))
    Add-Tile $g 8 8 240 240 60 '#39c5fa' '#2545c2'
    Add-Tile $g 136 32 84 192 32 '#fcffff' '#d2efff'
    Add-Tile $g 156 50 44 44 13 '#ffc55a' '#fa7748'
    Add-Tile $g 156 106 44 44 13 '#40e4cd' '#04a7a9'
    Add-Tile $g 156 162 44 44 13 '#87a3ff' '#5253db'
    $pen = [Drawing.Pen]::new([Drawing.Color]::White,20)
    $pen.StartCap = $pen.EndCap = 'Round'
    $pen.LineJoin = 'Round'
    $g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(93,90),[Drawing.Point]::new(55,128),[Drawing.Point]::new(93,166)))
    $pen.Dispose()
    $g.Dispose()
    $data = [IO.MemoryStream]::new()
    $bitmap.Save($data,[Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    $out.Write([byte]($n%256))
    $out.Write([byte]($n%256))
    $out.Write([int16]0)
    $out.Write([int16]1)
    $out.Write([int16]32)
    $out.Write([int]$data.Length)
    $out.Write([int]($offset+$all.Length))
    $all.Write($data.ToArray())
    $data.Dispose()
}
$out.Write($all.ToArray())
$all.Dispose()
$out.Dispose()
