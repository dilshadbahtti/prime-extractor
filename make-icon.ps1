# Draws the app's own icon: an open book with a ribbon, in several sizes.
Add-Type -AssemblyName System.Drawing
function P($x,$y) { New-Object System.Drawing.PointF $x,$y }
function Color($hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
function Draw($size) {
  $b = New-Object System.Drawing.Bitmap $size,$size
  $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.ScaleTransform($size/256, $size/256)
  function Fill($hex, $path) { $br = New-Object System.Drawing.SolidBrush (Color $hex); $g.FillPath($br, $path); $br.Dispose() }
  # cover
  $c = New-Object System.Drawing.Drawing2D.GraphicsPath
  $c.AddBezier((P 6 62),(P 50 34),(P 100 42),(P 128 66)); $c.AddBezier((P 128 66),(P 156 42),(P 206 34),(P 250 62))
  $c.AddLine((P 250 62),(P 250 212)); $c.AddBezier((P 250 212),(P 206 190),(P 156 200),(P 128 226)); $c.AddBezier((P 128 226),(P 100 200),(P 50 190),(P 6 212)); $c.CloseFigure()
  Fill '#1F4E9A' $c
  # pages
  $l = New-Object System.Drawing.Drawing2D.GraphicsPath
  $l.AddBezier((P 20 54),(P 58 30),(P 104 38),(P 126 62)); $l.AddLine((P 126 62),(P 126 204)); $l.AddBezier((P 126 204),(P 100 182),(P 58 176),(P 20 192)); $l.CloseFigure()
  Fill '#FFF7E3' $l
  $r = New-Object System.Drawing.Drawing2D.GraphicsPath
  $r.AddBezier((P 236 54),(P 198 30),(P 152 38),(P 130 62)); $r.AddLine((P 130 62),(P 130 204)); $r.AddBezier((P 130 204),(P 156 182),(P 198 176),(P 236 192)); $r.CloseFigure()
  Fill '#FFFDF5' $r
  $pen = New-Object System.Drawing.Pen (Color '#8FA3C4'), 7; $pen.StartCap='Round'; $pen.EndCap='Round'
  foreach ($y in 86,114,142) { $g.DrawBezier($pen,(P 38 $y),(P 60 ($y-12)),(P 88 ($y-9)),(P 108 ($y+4))); $g.DrawBezier($pen,(P 218 $y),(P 196 ($y-12)),(P 168 ($y-9)),(P 148 ($y+4))) }
  # ribbon
  $ribbon = New-Object System.Drawing.Drawing2D.GraphicsPath
  $ribbon.AddPolygon([System.Drawing.PointF[]]@((P 160 44),(P 190 40),(P 190 238),(P 175 218),(P 160 238)))
  Fill '#F2A51A' $ribbon
  $g.Dispose()
  $ms = New-Object IO.MemoryStream; $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
  return ,$ms.ToArray()
}
$sizes = 16,24,32,48,64,256
$images = foreach ($s in $sizes) { ,(Draw $s) }
$out = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i=0; $i -lt $sizes.Count; $i++) {
  $d = [byte]($sizes[$i] % 256); $w.Write($d); $w.Write($d); $w.Write([byte]0); $w.Write([byte]0); $w.Write([uint16]1); $w.Write([uint16]32)
  $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset); $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write($img) }
[IO.File]::WriteAllBytes("$PSScriptRoot\src\app.ico", $out.ToArray())
[IO.File]::WriteAllBytes("$PSScriptRoot\icon-preview.png", $images[-1])
