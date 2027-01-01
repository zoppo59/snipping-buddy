# Zeichnet das Symbol: Auswahlrahmen mit T und Pfeil nach rechts.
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

    $g.Clear((Farbe 38 42 49))
    $orange = New-Object System.Drawing.SolidBrush (Farbe 255 176 0)

    # gestrichelter Auswahlrahmen
    $strich = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 14
    $strich.DashStyle = 'Dash'
    $g.DrawRectangle($strich, 34, 34, 150, 130)

    # T im Rahmen
    $g.FillRectangle($orange, 70, 64, 78, 22)
    $g.FillRectangle($orange, 98, 64, 22, 72)

    # Pfeil nach rechts
    $g.FillPolygon($orange, [System.Drawing.PointF[]]@((P 100 190), (P 170 190), (P 170 160), (P 236 208), (P 170 248), (P 170 224), (P 100 224)))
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
