# Meilenstein 2: Prototyp

Status: Entwurf, noch nicht freigegeben. **(Vorschlag)** = noch nicht entschieden.

## Ziel
Auf einer selbst gebauten Straße macht eine Verfolgungsjagd Spaß. Eine Straße lässt sich im Spiel in wenigen Minuten
bauen und sofort befahren.

## Umfang
- Straße als Spline mit Höhe, Breite und Querneigung
- Kollision mit Dreiecken, auch für Karosserie und Leitplanken
- Editor im Spiel: Straße bauen, ändern, speichern, sofort testen
- ein Verfolger, der wie der Spieler über `VehicleInput` fährt
- einfache Regeln: gefasst und entkommen

## Nicht enthalten
Kreuzungen, Stadt, Gelände, Verkehr, Heat-Stufen, mehrere Verfolger, Nachtgrafik, Automodelle, Sound, Menüs,
Streaming.

## Straße
- **Form:** Kontrollpunkte mit Position, Breite und Querneigung, dazwischen eine glatte Kurve. Fahrbahnnetz,
  Leitplanken und Kollision entstehen daraus.
- **Verlauf (Vorschlag):** ein geschlossener Rundkurs von 3 bis 5 km mit Geraden, schnellen Kurven, Haarnadeln, Kuppen
  und einem Sprung. So endet eine Verfolgung nie an einem Straßenende.
- **Umgebung (Vorschlag):** Die Straße liegt auf einem Damm mit Böschung über der flachen Ebene. Echtes Gelände kommt mit
  dem Süd-Canyon in Meilenstein 3.
- **Kreuzungen (Vorschlag):** erst in Meilenstein 3 mit dem City-Viertel. Das Dateiformat sieht mehrere Straßen vor.
- **Datei (Vorschlag):** JSON in `Data`, eine Datei pro Karte. Gespeichert werden nur die Kontrollpunkte, die Netze
  berechnet das Spiel beim Laden. So bleiben Änderungen im Git lesbar.

## Kollision
Das ist das größte technische Risiko des Meilensteins, deshalb kommt sie früh.

- Räder und Karosserie treffen Dreiecke. Ein Raster findet schnell die wenigen, die in der Nähe liegen.
- Eine schleifende Karosserie darf nicht an den Kanten zwischen benachbarten Dreiecken hängen bleiben.
- Am Ende des Meilensteins wird entschieden, ob die eigene Physik trägt, siehe `../ARCHITECTURE.md`.

## Editor
- Eine Taste **(Vorschlag: F3)** wechselt zwischen Fahren und Bauen. Gebaut wird mit der freien Kamera.
- Punkte setzen, verschieben, einfügen und löschen, Breite und Querneigung ändern
- Rückgängig und Wiederholen
- Speichern und Laden wie im Tuning-Fenster
- Das Auto startet auf Wunsch an der Stelle, auf die die Kamera schaut.

## Verfolger
- Er hat dasselbe Fahrmodell und eine eigene Datei mit Fahrwerten. Er schummelt nicht bei Grip oder Tempo
  **(Vorschlag)**.
- **Fahren:** folgt der Straße, bremst rechtzeitig vor Kurven und fängt sich nach einem Unfall selbst.
- **Jagen:** schließt auf, rammt von hinten und drängt von der Seite ab.
- **Gefasst (Vorschlag):** Der Spieler steht drei Sekunden fast still, und der Verfolger ist direkt daneben.
- **Entkommen (Vorschlag):** Der Abstand beträgt zehn Sekunden lang mehr als 200 m. Sichtkontakt zählt erst, wenn es
  Gebäude gibt.
- Danach beginnt die Jagd auf Knopfdruck neu. Die Anzeige bleibt vorerst im Debug-Fenster.

## Schritte
Jeder Schritt wird einzeln geprüft und committet.

1. **Dreieckskollision:** Räder und Karosserie auf Dreiecksnetzen, ohne Hängenbleiben an Kanten
2. **Straße:** Spline, Netz, Böschung und Leitplanken aus einer Datei, befahrbar
3. **Editor:** Punkte bearbeiten, rückgängig, speichern, sofort testen
4. **Rundkurs:** Teststrecke gemeinsam bauen und das Fahrgefühl darauf prüfen
5. **Fahrer-KI:** ein Auto fährt den Rundkurs selbstständig
6. **Verfolger:** aufschließen, rammen, abdrängen
7. **Jagd:** gefasst und entkommen, neu starten
8. **Abstimmung und Abnahme**, dazu die Entscheidung über die Physik

## Abnahme
Automatisch getestet:
- Eine schleifende Karosserie rutscht bei jedem Winkel und Tempo über eine glatte Fläche aus vielen Dreiecken, ohne
  ruckartig langsamer zu werden oder abzuheben.
- Kein Auto fällt durch die Straße oder die Leitplanken, auch nicht mit 300 km/h.
- Speichern und Laden einer Karte ändert nichts.
- Die KI fährt zehn Runden, ohne stecken zu bleiben.
- Simulation und Rendern allokieren im Spiel 0 Byte, solange der Editor zu ist.

Gemessen:
- höchstens 0,5 ms pro Simulationsschritt auf dem Rundkurs mit Spieler und Verfolger
- 1440p mit mindestens 144 Bildern pro Sekunde auf der RTX 2070
- keine Meldungen der Vulkan-Validierung

Vom Fahrer beurteilt:
- Eine neue Kurve ist in weniger als einer Minute gebaut und befahren.
- Der Verfolger wirkt gefährlich, aber fair.
- Man will nach dem Entkommen gleich noch einmal.
