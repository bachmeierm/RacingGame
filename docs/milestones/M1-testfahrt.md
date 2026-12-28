# Meilenstein 1: Testfahrt

Status: abgeschlossen am 28.12.2026.

## Ziel
Ein Kasten auf vier Rädern fährt sich auf leerer Fläche so gut, dass man zehn Minuten lang freiwillig weiterfährt.

## Umfang
- Fenster, flacher Boden mit Raster, Auto aus einfachen Formen
- Ein paar Rampen, Pylonen und Wände als Testobjekte
- Fahrmodell mit Federung, Grip, Drift und Boost
- Controller, Tastatur als Ersatz
- Verfolgerkamera
- Tuning-Fenster (ImGui), Fahrwerte als JSON

## Nicht enthalten
Straßen, Editor, Gegner, Polizei, Sound, Automodelle, Nachtgrafik, Schaden, Menüs.

## Fahrgefühl
Vorbild laut Design: Forza Horizon, griffig und verzeihend.

- **Lenkung:** direkt bei niedrigem Tempo, ruhiger bei hohem. Der Lenkeinschlag nimmt mit dem Tempo ab.
- **Grip:** Das Auto rutscht mit Ansage und fängt sich wieder, sobald man vom Gas geht oder gegenlenkt.
- **Drift:** wird mit der Handbremse eingeleitet und mit Gas und Einlenken gehalten. Je stärker die Lenkung,
  desto größer der Winkel. Mit Gas allein läuft der Drift aus, Gegenlenken oder Gas wegnehmen beendet ihn schneller. Eine Hilfe mit einstellbarer Stärke verhindert ungewollte Dreher.
- **Boost:** spürbarer Schub, begrenzter Vorrat. Er füllt sich durch riskantes Fahren, siehe `GAME_DESIGN.md`. In
  diesem Meilenstein zählen Drift und hohes Tempo, die übrigen Quellen brauchen Verkehr.
- **Luft:** Das Auto bleibt in Sprüngen stabil und richtet sich ohne Eingabe zur Landung aus. Gas hebt die Nase, Bremse
  senkt sie, beides nur bis zu einem festen Winkel, weil man beim Springen meist Vollgas gibt. Die Lenkung dreht das
  Auto. Die Flugbahn ändert sich nicht. Auf dem Dach liegend hilft nur der Reset.
- **Reset:** Ein Knopf stellt das Auto wieder auf die Räder.

## Startwerte
Ausgangspunkt zum Abstimmen, keine Vorgaben. Die aktuellen Werte stehen in `Data/test-car.json`.

| Wert | Start |
|---|---|
| Masse | 1300 kg |
| Antrieb | Kraftverteilung vorne/hinten einstellbar, Start: nur hinten |
| 0–100 km/h | 4 s |
| Höchsttempo | 250 km/h, mit Boost 300 km/h |
| Bremsweg aus 100 km/h | 35 m |
| Federhärte je Rad | 51 000 N/m (etwa 2 Hz) |
| Dämpfung je Rad | 4 900 Ns/m (etwa 60 % der kritischen) |
| Einfederung im Stand | etwa 6 cm |

## Steuerung
| Aktion | Controller | Tastatur |
|---|---|---|
| Gas / Bremse, rückwärts | RT / LT | W / S |
| Lenken | linker Stick | A / D |
| Handbremse | A | Leertaste |
| Boost | B | Shift links |
| Kamera | rechter Stick | – |
| Reset | Y | R |
| Vollbild ein und aus | – | F11 |
| Debug- und Tuning-Fenster | – | F1 |
| Freie Kamera ein und aus | – | F2 |

Die Schaltung ist automatisch.

Die freie Kamera zum Entwickeln fliegt mit W, A, S, D, Q und E, schneller mit Shift links. Die rechte Maustaste dreht
den Blick. Solange sie an ist, fährt das Auto nur mit dem Controller.

## Kamera
- folgt der Fahrtrichtung, nicht starr der Karosserie, damit Drifts sichtbar sind
- Abstand und Sichtfeld wachsen mit dem Tempo, beim Boost stärker
- leichtes Nachziehen, kein Zittern
- bleibt beim Rückwärtsfahren und im Stand hinter dem Heck
- der rechte Stick dreht den Blick um das Auto, losgelassen kehrt er zurück
- weicht Wänden noch nicht aus, das wird mit der Stadt nötig

## Schritte
Jeder Schritt wird einzeln geprüft und committet. ✔ = fertig.

1. ✔ **Grundgerüst:** Solution, Projekte, Build-Regeln, Fenster
2. ✔ **RHI-Kern:** Device, Swapchain, Frames, Command List, leeres Bild ohne Meldung der Validierung
3. ✔ **RHI-Ressourcen:** Speicher, Buffer, Texturen, Bindless, Frame-Allocator, Pipelines, erstes Dreieck
4. ✔ **Szene:** Bodenraster, Kästen, freie Kamera, ImGui
5. ✔ **Physik:** starrer Körper, Kontakte, fester Zeitschritt, Interpolation, Kasten fällt auf den Boden
6. ✔ **Federung:** vier Raycast-Räder, Auto steht ruhig und federt über Unebenheiten
7. ✔ **Antrieb und Reifen:** Eingabe, Gas, Bremse, Lenkung, Grip
8. ✔ **Verfolgerkamera**
9. ✔ **Tuning-Fenster:** Werte live ändern, als JSON speichern und laden
10. ✔ **Drift und Boost**
11. ✔ **Abstimmung:** Fahrgefühl gemeinsam verfeinern

## Abnahme
Die RHI hat eigene Kriterien, siehe `../RHI.md`.

Automatisch getestet:
- Der Simulationsschritt allokiert nach dem Aufwärmen 0 Byte auf dem verwalteten Heap.
- Das Auto kommt aus 1 m Fallhöhe zur Ruhe und federt im Stand wie berechnet ein.
- Gleiche Eingaben ergeben auf demselben Rechner den gleichen Verlauf.
- Beschleunigung, Höchsttempo und Bremsweg liegen höchstens 10 % neben den eingestellten Zielwerten.
- Bei extremen Eingaben entstehen keine ungültigen Zahlen (NaN).

Gemessen:
- 1440p mit mindestens 144 Bildern pro Sekunde auf der RTX 2070. ✔ Gemessen im Release-Build, 21 s Fahrt mit Drifts:
  144 FPS mit VSync, kein Bild über 10 ms. Die Szene braucht auf der GPU 0,11 ms, Simulation und Aufbereitung auf der
  CPU 0,07 ms (Median, höchstens 2,4 ms).
- keine Meldungen der Vulkan-Validierung
- 0 Byte verwaltete Allokationen pro Frame im laufenden Spiel, solange das Tuning-Fenster zu ist

Vom Fahrer beurteilt und abgenommen:
- Ein Drift lässt sich gezielt einleiten, halten und beenden.
- Das Auto wirkt bei 200 km/h schnell, aber beherrschbar.
- Zehn Minuten Fahren machen Spaß.
