# VKB Master. Keep the 36 x 28 drawing in sync with the WPF title bar.
Add-Type -AssemblyName System.Drawing
$mark=[Drawing.Point[]]@(
    [Drawing.Point]::new(0,0),  [Drawing.Point]::new(10,0),
    [Drawing.Point]::new(18,17),[Drawing.Point]::new(26,0),
    [Drawing.Point]::new(36,0), [Drawing.Point]::new(22,28),
    [Drawing.Point]::new(14,28)
)
$leftPedal=[Drawing.Point[]]@(
    [Drawing.Point]::new(0,12),[Drawing.Point]::new(4,12),
    [Drawing.Point]::new(9,22),[Drawing.Point]::new(5,22)
)
$rightPedal=[Drawing.Point[]]@(
    [Drawing.Point]::new(32,12),[Drawing.Point]::new(36,12),
    [Drawing.Point]::new(31,22),[Drawing.Point]::new(27,22)
)
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
$sizes=@(16,20,24,32,40,48,64,96,128,256)
$writer.Write([int16]0)
$writer.Write([int16]1)
$writer.Write([int16]$sizes.Count)
$offset=6+$sizes.Count*16
$chunks=[Collections.ArrayList]::new()
foreach($n in $sizes){
    $img=[System.Drawing.Bitmap]::new($n,$n)
    $g=[Drawing.Graphics]::FromImage($img)
    $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.ScaleTransform(($n/64),($n/64))
    $base=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(30,34,41))
    $hi=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,136,78))
    $outline=[Drawing.Drawing2D.GraphicsPath]::new()
    $outline.AddArc(1,1,24,24,180,90)
    $outline.AddArc(39,1,24,24,270,90)
    $outline.AddArc(39,39,24,24,0,90)
    $outline.AddArc(1,39,24,24,90,90)
    $outline.CloseFigure()
    $g.FillPath($base,$outline)
    # 54 x 42 on the 64-unit canvas. Lower the top-heavy V by one unit.
    $g.TranslateTransform(5,12)
    $g.ScaleTransform(1.5,1.5)
    $g.FillPolygon($hi,$mark)
    $g.FillPolygon($hi,$leftPedal)
    $g.FillPolygon($hi,$rightPedal)
    $buf=[IO.MemoryStream]::new()
    $img.Save($buf,[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose();$img.Dispose();$outline.Dispose();$base.Dispose();$hi.Dispose()
    $bytes=$buf.ToArray()
    $buf.Dispose()
    $null=$chunks.Add($bytes)
    $writer.Write([byte]($n%256));$writer.Write([byte]($n%256))
    $writer.Write([int16]0);$writer.Write([int16]1);$writer.Write([int16]32)
    $writer.Write([int]$bytes.Length);$writer.Write([int]$offset)
    $offset+=$bytes.Length
}
foreach($chunk in $chunks){$writer.Write([byte[]]$chunk)}
$writer.Flush()
$data=$stream.ToArray()
$hash=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($data)).Replace('-','').Substring(0,12)
$icon=Join-Path $PSScriptRoot ("icon-"+[guid]::NewGuid().ToString("N")+"-"+$hash+".ico")
[IO.File]::WriteAllBytes($icon,$data)
$writer.Dispose();$stream.Dispose()
$icon
