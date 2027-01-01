# snipping-buddy

Kleines Windows-Werkzeug, um **vor** der Aufnahme auf den Bildschirm zu schreiben und zu zeichnen. Beim Start friert das Bild ein, du beschriftest es und nimmst dann wie gewohnt mit dem Snipping Tool auf. Mit dem Knopf **Aufnehmen** startet snipping-buddy das Snipping Tool von Windows.

- Text mit sechs Schriftarten, fett, kursiv, sieben Farben, Schatten an/aus; eigene Buchstabendicke über − / + neben „Strich“
- Rechteck, Rechteck mit runden Ecken, Kreis/Ellipse, Wolke, Sprechblase (mit eigenem, mitwachsendem Text)
- Strich, Pfeil mit einer oder zwei Spitzen, Freihand, OK-Häkchen
- Unschärfe zum Verwischen von Bereichen (Stärke über das Mausrad). Für Passwörter und andere Geheimnisse besser ein **gefülltes Rechteck** verwenden: Verwischtes lässt sich unter Umständen erraten
- Palette, die auf dem Screenshot nicht zu sehen ist
- Gelbe Leiste am oberen Rand, solange das Werkzeug läuft: Palette wieder öffnen oder beenden (ebenfalls nicht auf dem Screenshot)
- Beendet sich selbst, sobald die Aufnahme in der Zwischenablage liegt

![Beispiel: Unschärfe, Pfeil, Text, Häkchen, Sprechblase und Rahmen auf einem Beispielfenster](bilder/beispiel.png)

<img src="bilder/palette.png" alt="Die Werkzeugpalette" width="285">

*Die Bilder zeigen die Ausgabe des Werkzeugs auf einem erfundenen Beispielfenster.*

## Herunterladen

**[snipping-buddy.exe herunterladen](https://github.com/zoppo59/snipping-buddy/releases/latest)** (unter *Assets*), doppelklicken, fertig.

Ob die Datei unverändert ist, lässt sich mit dem SHA-256-Wert prüfen; die Anleitung steht beim jeweiligen Release.

## Schön schlank

- Eine einzige kleine `.exe` aus einer Quelltextdatei, ohne Installation und ohne Zusatzpakete
- **Kein Hintergrundprozess**, kein Autostart, kein Symbol im Infobereich: Das Werkzeug läuft nur, solange du es benutzt
- Auch das Tastenkürzel braucht nichts im Hintergrund, Windows selbst startet das Programm

## Kompatibilität und Weitergabe

**Keine Installation nötig.** `snipping-buddy.exe` lässt sich einfach auf einen anderen Windows-Rechner kopieren und per Doppelklick starten. Alles Nötige bringt Windows mit.

- **Windows:** Windows 11 oder Windows 10 ab Version 2004. Bei älteren Versionen wäre vermutlich die Palette mit auf dem Screenshot (dort nicht getestet).
- **Snipping Tool:** muss für die Aufnahme vorhanden sein.
- **Warnung beim ersten Start:** Kommt die Datei aus dem Internet (Download, Mail), meldet Windows womöglich „Der Computer wurde durch Windows geschützt“. Dann **Weitere Informationen** → **Trotzdem ausführen**. Die Datei ist nicht signiert.
- **Tastenkürzel:** wird nicht mitkopiert, sondern auf jedem Rechner einmal über **Tastenkürzel …** eingestellt. Die Desktop-Verknüpfung legt das Werkzeug dabei selbst an.
- **Ablageort:** die `.exe` an ihren endgültigen Platz legen, **bevor** das Kürzel eingestellt oder sie angeheftet wird. Nach einem Verschieben zeigen Verknüpfung und Taskleiste ins Leere.

## Bauen

Kein Zusatzprogramm nötig, der C#-Compiler von Windows genügt:

```
build.cmd
```

Das ergibt `snipping-buddy.exe`. Die Datei kann an einen beliebigen Ort kopiert und von dort gestartet oder an die Taskleiste angeheftet werden.

Voraussetzung: Windows 10 (ab Version 2004) oder Windows 11.

## An die Taskleiste anheften

Zuerst eine Desktop-Verknüpfung anlegen (Rechtsklick auf `snipping-buddy.exe` → *Senden an* → *Desktop*) und sie `snipping-buddy` nennen. Dann die Verknüpfung auf die Taskleiste ziehen, oder Rechtsklick → **An Taskleiste anheften** (eventuell unter *Weitere Optionen anzeigen*).

**Die Verknüpfung trotzdem auf dem Desktop lassen.** Die Taskleiste legt sich eine eigene Kopie an, das Tastenkürzel hängt aber an der Desktop-Verknüpfung. Ohne sie funktioniert das Kürzel nicht mehr.

War schon eine ältere Version angeheftet, diese vorher lösen.

## Start per Tastenkürzel

1. snipping-buddy starten und in der Palette auf **Tastenkürzel …** klicken.
2. Die gewünschte Kombination drücken, z. B. `Strg`+`Alt`+`S`.
3. **Speichern** und das Werkzeug mit `Esc` schließen.

Möglich sind `Strg`+`Alt`, `Strg`+`Umschalt` oder `F1`–`F12`. Kombinationen wie `Strg`+`Alt`+`Q` oder `E` werden abgelehnt, weil sie auf deutschen Tastaturen Zeichen wie `@` und `€` erzeugen. Mit **Kein Kürzel** wird es wieder entfernt.

- Das Kürzel wird in der Desktop-Verknüpfung `snipping-buddy` gespeichert.
- Windows braucht bei solchen Kürzeln manchmal ein bis zwei Sekunden.
- Reagiert es nicht, einmal ab- und wieder anmelden. Bleibt es dabei, belegt vermutlich ein anderes Programm dieselbe Kombination.

## Symbol

Ein gestrichelter Auswahlrahmen mit einem orangefarbenen T und einem Pfeil nach rechts. `icon-zeichnen.ps1` erzeugt daraus die Datei `icon.ico`. Zeigt Windows nach einem Update noch das alte Bild, liegt das am Symbol-Zwischenspeicher: ab- und wieder anmelden, an der Taskleiste lösen und neu anheften.

## Sprechblase

Maustaste dort drücken, wo die **Spitze** hinzeigen soll, zum Platz für den Text ziehen, loslassen und gleich schreiben. Die Blase wächst mit dem Text; an den gelben Punkten lassen sich Größe und Spitze ändern.

Gefüllte Formen werden in der gewählten Farbe ausgemalt, die Deckkraft lässt sich in Prozent einstellen. Zum Verdecken von Geheimnissen 100 % verwenden.

## Bedienung

| Taste | Wirkung |
|---|---|
| `1` – `7` (beim Tippen `Strg`+`Umschalt`+Nr.) | Farbe |
| `M` / `T` | Auswählen und verschieben / Text |
| `B` oder `Alt`+`B` | Unschärfe |
| `F` oder `Alt`+`F` | Füllung für Formen an/aus |
| `Alt`+`1` … `6` | Obere Reihe: Auswählen, Text, Rechteck, rundes Rechteck, Ellipse, Wolke |
| `Strg`+`1` … `6` | Untere Reihe: Sprechblase, Strich, Pfeil, Doppelpfeil, Freihand, Häkchen |
| `Tab` / `Umschalt`+`Tab`, dann `Enter` | Durch die Palette wandern und auslösen |
| `Enter` im Text | Neue Zeile |
| Klick in den Text, Pfeiltasten, `Pos1`/`Ende` | Schreibmarke setzen; `Entf` und Rücktaste löschen einzelne Zeichen |
| `Umschalt` beim Ziehen | Quadrat/Kreis, Striche in 45°-Schritten |
| Mausrad | Textgröße bzw. Strichstärke |
| `Entf` | Markiertes löschen (beim Schreiben: Zeichen rechts) |
| `Strg`+`Z` | Zuletzt Hinzugefügtes entfernen |
| `Esc` | Text bzw. Markierung beenden, danach das Werkzeug schließen |

Die Einzeltasten (`1`–`7`, `M`, `T`) wirken, wenn gerade kein Text geschrieben wird.

An den gelben Punkten lassen sich Größe, Pfeilenden und die Zacke der Sprechblase ziehen.

## Prüflauf

`snipping-buddy.exe --test <Ordner>` spielt Mausaktionen ohne sichtbares Fenster nach und schreibt Testbilder und ein Protokoll in den Ordner.

## Lizenz

MIT, siehe [LICENSE](LICENSE).
