# Create an original multi-size PNG-compressed Windows icon in memory.
Add-Type -AssemblyName System.Drawing
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
$sizes=@(16,24,32,48,64,128,256)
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
    $hi=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,128,62))
    $outline=[Drawing.Drawing2D.GraphicsPath]::new()
    $outline.AddArc(1,1,24,24,180,90)
    $outline.AddArc(39,1,24,24,270,90)
    $outline.AddArc(39,39,24,24,0,90)
    $outline.AddArc(1,39,24,24,90,90)
    $outline.CloseFigure()
    $g.FillPath($base,$outline)
    $pts=[Drawing.Point[]]@([Drawing.Point]::new(5,15),[Drawing.Point]::new(59,15),[Drawing.Point]::new(53,24),[Drawing.Point]::new(38,24),[Drawing.Point]::new(36,45),[Drawing.Point]::new(32,52),[Drawing.Point]::new(28,45),[Drawing.Point]::new(26,24),[Drawing.Point]::new(11,24))
    $g.FillPolygon($hi,$pts)
    $g.FillPolygon($hi,[Drawing.Point[]]@([Drawing.Point]::new(13,28),[Drawing.Point]::new(22,28),[Drawing.Point]::new(23,34),[Drawing.Point]::new(17,34)))
    $g.FillPolygon($hi,[Drawing.Point[]]@([Drawing.Point]::new(42,28),[Drawing.Point]::new(51,28),[Drawing.Point]::new(47,34),[Drawing.Point]::new(41,34)))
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
