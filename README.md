# snipping-buddy

Kleines Windows-Werkzeug, um **vor** der Aufnahme auf den Bildschirm zu schreiben und zu zeichnen. Beim Start friert das Bild ein, du beschriftest es und nimmst dann wie gewohnt mit dem Snipping Tool auf.

- Text mit sechs Schriftarten, fett, kursiv, sieben Farben
- Rechteck, Rechteck mit runden Ecken, Kreis/Ellipse, Wolke, Sprechblase (mit eigenem, mitwachsendem Text)
- Strich, Pfeil mit einer oder zwei Spitzen, Freihand
- Palette, die auf dem Screenshot nicht zu sehen ist
- Beendet sich selbst, sobald die Aufnahme in der Zwischenablage liegt

## Bauen

Kein Zusatzprogramm nötig, der C#-Compiler von Windows genügt:

```
build.cmd
```

Das ergibt `snipping-buddy.exe`. Die Datei kann an einen beliebigen Ort kopiert und von dort gestartet oder an die Taskleiste angeheftet werden.

Voraussetzung: Windows 10 (ab Version 2004) oder Windows 11.

## Start per Tastenkürzel

In der Palette auf **Tastenkürzel …** klicken und die gewünschte Kombination drücken (Strg+Alt, Strg+Umschalt oder F1–F12). Das Kürzel wird in der Desktop-Verknüpfung `snipping-buddy` gespeichert, es läuft nichts im Hintergrund. Die Verknüpfung muss deshalb auf dem Desktop bleiben.

## Bedienung

| Taste | Wirkung |
|---|---|
| `1` – `7` (beim Tippen `Strg`+Nr.) | Farbe |
| `M` | Auswählen und verschieben |
| `T` | Text |
| `Alt`+`1` … `9` | Rechteck, rundes Rechteck, Ellipse, Wolke, Sprechblase, Strich, Pfeil, Doppelpfeil, Freihand |
| `Tab` / `Umschalt`+`Tab`, dann `Enter` | Durch die Palette wandern und auslösen |
| `Enter` im Text | Neue Zeile |
| `Umschalt` beim Ziehen | Quadrat/Kreis, Striche in 45°-Schritten |
| Mausrad | Textgröße bzw. Strichstärke |
| `Entf` | Markiertes löschen |
| `Strg`+`Z` | Zuletzt Hinzugefügtes entfernen |
| `Esc` | Text bzw. Markierung beenden, danach das Werkzeug schließen |

Die Einzeltasten (`1`–`7`, `M`, `T`) wirken, wenn gerade kein Text geschrieben wird.

An den gelben Punkten lassen sich Größe, Pfeilenden und die Zacke der Sprechblase ziehen.

## Prüflauf

`snipping-buddy.exe --test <Ordner>` spielt Mausaktionen ohne sichtbares Fenster nach und schreibt Testbilder und ein Protokoll in den Ordner.

## Lizenz

MIT, siehe [LICENSE](LICENSE).
