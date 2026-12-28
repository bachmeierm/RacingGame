# Architektur

**(Vorschlag)** = noch nicht entschieden.

## Entschieden
- C# / .NET 10, Vulkan über Silk.NET
- Alles entsteht in diesem Repo, zugeschnitten auf das Rennspiel. PlanetEngine ist nur Referenz (Regeln in `AGENTS.md`).
- Eigene, neu aufgebaute RHI mit Vulkan-Backend, siehe `RHI.md`
- Fester Physik-Zeitschritt, datengetriebene Inhalte
- Keine verwalteten Allokationen zur Laufzeit, durch Tests abgesichert
- Editor im Spiel mit Dear ImGui, Daten als JSON
- Grafikeinstellungen mit den Stufen Low, Medium, High und Ultra. Ziel bei 1440p auf der RTX 2070:

  | Stufe | Bildrate | Zeit pro Frame |
  |---|---|---|
  | Low, Medium | 144 FPS | 6,9 ms |
  | High, Ultra | mindestens 60 FPS | 16,7 ms |

  Die Einstellungen entstehen mit den ersten Effekten, die sich abstufen lassen, also mit der Nachtgrafik.

## Projekte (Vorschlag)
```
RacingGame              Programm: Fenster, Eingabe, Kamera, UI, Spielablauf
RacingGame.Simulation   Physik, Fahrmodell, später KI und Polizei
RacingGame.Rendering    Renderer, Shader, ImGui-Ausgabe
RacingGame.RHI          Grafik-Abstraktion
RacingGame.RHI.Vulkan   Vulkan-Backend
RacingGame.Tests        Tests
```
Abhängigkeiten:
```
RacingGame ──> Simulation
           ──> Rendering ──> RHI
           ──> RHI.Vulkan ─> RHI
```
- `Simulation` und `Rendering` kennen sich nicht. `RacingGame` überträgt den Zustand in Renderdaten.
- `Rendering` kennt nur die RHI. Das Backend wählt allein der Einstiegspunkt.

## Vorschläge mit Begründung

### Physik: BepuPhysics für Körper, eigenes Fahrmodell
Bepu ist in C# geschrieben und übernimmt starre Körper, Kollisionen und Raycasts. Federung, Reifen, Lenkhilfe,
Drift und Boost schreiben wir selbst, weil dort das Fahrgefühl entsteht.
Räder sind Raycasts, keine eigenen Körper: stabiler bei hohem Tempo und leichter abzustimmen.

### Zeitschritt: 120 Hz
Bei 250 km/h bewegt sich ein Auto pro Schritt rund 0,6 m, bei 60 Hz wären es rund 1,2 m. Das hilft Federung und
Kollisionen. Das Bild interpoliert zwischen den letzten beiden Zuständen.

### Weltkoordinaten: `float`
Bei 4 km Abstand vom Ursprung liegt die Auflösung noch unter 1 mm. Das reicht, solange die Karte in dieser
Größenordnung bleibt. Doppelte Genauigkeit wie in PlanetEngine entfällt.

### Render Graph: erst zur Nachtgrafik
Meilenstein 1 braucht nur einen Farb- und Tiefenpass. Sobald Bloom, Spiegelungen und Schatten dazukommen,
dient der Render Graph aus PlanetEngine als Vorlage.

## Ablauf eines Frames
1. Eingabe lesen und in `VehicleInput` übersetzen
2. Simulation in festen Schritten nachholen, mit Obergrenze pro Frame
3. Zustand interpolieren, Kamera berechnen, Renderdaten sammeln
4. Zeichnen: Welt, dann ImGui

## Später zu klären
| Frage | Spätestens |
|---|---|
| Dateiformat für Straßen und Karten | Meilenstein 2 |
| Woher kommen Automodelle, welches Format (glTF?) | Meilenstein 3 |
| Nachtbeleuchtung: wie viele Lichter, welches Verfahren, welche Spiegelungen | Meilenstein 3 |
| Audio: OpenAL oder FMOD (Lizenz prüfen) | Meilenstein 3 |
| Kachelgröße und Streaming | Meilenstein 4 |
