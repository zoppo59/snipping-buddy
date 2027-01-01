# Zeichnet das Symbol: ein T, von dem ein Pfeil auf Schere und Auswahlrahmen zeigt.
# Schreibt icon.ico neben dieses Skript; mit -Vorschau <Datei> zusaetzlich ein PNG.
param([string]$Vorschau)
Add-Type -AssemblyName System.Drawing

function Farbe($r, $g, $b) { [System.Drawing.Color]::FromArgb(255, $r, $g, $b) }
function P($x, $y) { New-Object System.Drawing.PointF $x, $y }

function Bild([int]$groesse) {
    $bmp = New-Object System.Drawing.Bitmap $groesse, $groesse
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform($groesse / 256, $groesse / 256)

    # Hintergrund mit runden Ecken
    $rahmen = New-Object System.Drawing.Drawing2D.GraphicsPath
    $rahmen.AddArc(4, 4, 88, 88, 180, 90); $rahmen.AddArc(164, 4, 88, 88, 270, 90)
    $rahmen.AddArc(164, 164, 88, 88, 0, 90); $rahmen.AddArc(4, 164, 88, 88, 90, 90); $rahmen.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush (Farbe 38 42 49)), $rahmen)

    # T oben links
    $orange = New-Object System.Drawing.SolidBrush (Farbe 255 176 0)
    $g.FillRectangle($orange, 28, 30, 112, 30)
    $g.FillRectangle($orange, 69, 30, 30, 112)

    # Pfeil vom T nach rechts unten
    $stift = New-Object System.Drawing.Pen (Farbe 255 176 0), 18
    $stift.StartCap = 'Round'
    $g.DrawLine($stift, (P 112 84), (P 140 112))
    $g.FillPolygon($orange, [System.Drawing.PointF[]]@((P 166 138), (P 118 128), (P 156 90)))

    # Auswahlrahmen mit Schere unten rechts
    $strich = New-Object System.Drawing.Pen (Farbe 70 170 255), 9
    $strich.DashPattern = [single[]]@(2.2, 1.4)
    $g.DrawRectangle($strich, 112, 146, 120, 86)
    $weiss = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 10
    $weiss.StartCap = 'Round'; $weiss.EndCap = 'Round'
    $g.DrawLine($weiss, (P 160 196), (P 214 166))
    $g.DrawLine($weiss, (P 160 182), (P 214 212))
    $g.DrawEllipse($weiss, 136, 196, 26, 26)
    $g.DrawEllipse($weiss, 136, 156, 26, 26)
    $g.Dispose()
    $bmp
}

$groessen = 256, 64, 48, 32, 16
$daten = foreach ($s in $groessen) {
    $b = Bild $s; $ms = New-Object IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    , $ms.ToArray()
}
$w = New-Object IO.BinaryWriter ([IO.File]::Create((Join-Path $PSScriptRoot 'icon.ico')))
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$groessen.Count)
$versatz = 6 + 16 * $groessen.Count
for ($i = 0; $i -lt $groessen.Count; $i++) {
    $kante = [byte]($groessen[$i] % 256)
    $w.Write($kante); $w.Write($kante); $w.Write([uint16]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$daten[$i].Length); $w.Write([uint32]$versatz)
    $versatz += $daten[$i].Length
}
foreach ($d in $daten) { $w.Write([byte[]]$d) }
$w.Close()
if ($Vorschau) { (Bild 256).Save($Vorschau, [System.Drawing.Imaging.ImageFormat]::Png) }
