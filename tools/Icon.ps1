param([string]$Destination)
Add-Type -AssemblyName System.Drawing
$bmp=[Drawing.Bitmap]::new(128,128)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#11262D'))
$g.FillEllipse($brush,1,1,126,126)
$brush.Color=[Drawing.ColorTranslator]::FromHtml('#81F2D2')
$g.FillPolygon($brush,[Drawing.Point[]]@('17,95','51,32','110,32','99,52','63,52','40,95'))
$g.FillPolygon($brush,[Drawing.Point[]]@('54,95','71,63','97,63','86,83','78,83','72,95'))
$icon=[Drawing.Icon]::FromHandle($bmp.GetHicon())
$file=[IO.File]::Create($Destination)
try {$icon.Save($file)} finally {$file.Dispose();$icon.Dispose();$g.Dispose();$bmp.Dispose();$brush.Dispose()}
