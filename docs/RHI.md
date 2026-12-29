# RHI

Status: freigegeben. **(Vorschlag)** = noch nicht entschieden.

## Zweck
Die RHI trennt den Renderer von Vulkan. Der Renderer beschreibt, was gezeichnet wird. Das Backend kümmert sich um
Speicher, Synchronisation und Lebensdauer.

Ziele, in dieser Reihenfolge:
1. **Keine Allokationen** auf dem verwalteten Heap in jedem Aufruf, der pro Frame vorkommt
2. **Wenig CPU-Kosten pro Draw**, weil eine Stadt aus vielen Objekten besteht
3. **Schwer falsch zu benutzen:** Fehler fallen im Debug-Build sofort auf
4. **Klein:** Die API enthält nur, was das Spiel gerade benutzt

Kein Ziel: ein zweites Backend oder ein Funktionsumfang wie in einer allgemeinen Engine. Vulkan-Typen tauchen
trotzdem nie in der öffentlichen API auf.

## Aufteilung
| Projekt | Inhalt |
|---|---|
| `RacingGame.RHI` | abstrakte Klassen, Handles, Konfigurationen, Enums; keine Abhängigkeiten, kein `unsafe` |
| `RacingGame.RHI.Vulkan` | Backend auf Silk.NET; einziger Ort für Vulkan-Aufrufe |

Nur der Einstiegspunkt des Programms kennt das Backend. Alles andere arbeitet gegen `RacingGame.RHI`.

## Lehren aus PlanetEngine
Übernehmen (als Idee, neu geschrieben):
- Konfigurationen als `readonly struct` und `ref struct` mit `ReadOnlySpan`
- eigene Ressourcenzustände statt Vulkan-Layouts und -Masken in der API
- Dynamic Rendering und Synchronization2
- dauerhaft gemappter Speicher für CPU-sichtbare Buffer
- ein „Render finished“-Semaphor pro Swapchain-Bild, nicht pro Frame

Anders machen:
| PlanetEngine | Problem fürs Spiel | Neu |
|---|---|---|
| ein `vkAllocateMemory` pro Buffer oder Textur | teuer, viele GPUs erlauben nur rund 4 000 Allokationen | große Blöcke, darin unterteilen |
| Resource Sets pro Pass, Pool mit höchstens 100 Sets | zu starr für viele Materialien | Bindless |
| Aufrufer muss vor dem Löschen auf die GPU warten | Ruckler beim Streamen | verzögertes Löschen |
| kein Hilfsmittel für Daten pro Frame in der RHI | jedes Feature löst es selbst | Frame-Allocator |
| kein Indirect Draw | begrenzt spätere GPU-Culling-Ansätze | nachrüsten, sobald nötig |

## Entwurf

### Frames
- Zwei Frames sind gleichzeitig unterwegs. Drei würden Lastspitzen besser ausgleichen, erhöhen aber die
  Eingabeverzögerung.
- Ein Timeline-Semaphor zählt die fertigen Frames. Darauf bauen Warten, Frame-Allocator und Löschen auf.
- `BeginFrame` wartet nur, wenn die GPU mehr als zwei Frames zurückliegt. `vkDeviceWaitIdle` gibt es nur beim
  Beenden und beim Neuerstellen der Swapchain.
- `TryBeginFrame` wartet, holt das Swapchain-Bild und startet die Command List. `EndFrame` schickt den Frame ab und
  zeigt ihn an. Der Aufrufer sieht weder Semaphore noch Bildindizes.
- Die Anzeige ist an den Monitor gekoppelt (FIFO), das kann jede GPU. Andere Modi kommen mit den Grafikeinstellungen.
- Command Pools werden pro Frame als Ganzes zurückgesetzt, Command Buffer wiederverwendet.

### Handles
Buffer, Texturen, Sampler, Shader und Pipelines sind keine Objekte, sondern typisierte Handles:
```csharp
public readonly record struct BufferHandle(uint Index, uint Generation);
```
`GraphicsDevice` erstellt und löscht sie. Die Vulkan-Objekte liegen im Backend in Pools fester Größe.
`GraphicsDevice`, `CommandList` und `Swapchain` bleiben Klassen: Es gibt nur wenige, und sie leben lange.

- **Warum:** Beim Streamen entstehen Ressourcen während der Fahrt, mit Klassen würde jede davon allokieren. Außerdem
  bleiben Renderdaten reine Wertdaten ohne Referenzen, die der GC verfolgen müsste.
- **Sicherheit:** Beim Löschen steigt die Generation des Slots. Ein veraltetes Handle fällt dadurch auf. Der
  Standardwert `default` ist immer ungültig.
- **Nachteil:** Handles haben kein `Dispose`. Wer eine Ressource erstellt, besitzt sie und löscht sie über das Device.

Der Index eines Handles ist zugleich der Index im Shader.

### Bindless
Es gibt einen einzigen Descriptor Set mit Arrays für Texturen, Sampler, Storage Buffer und beschreibbare 3D-Texturen und ein einziges
Pipeline-Layout. Jede Ressource bekommt beim Erstellen einen Index. Shader erhalten die Indizes über Push Constants
oder aus Buffern. Structs haben in HLSL und C# dasselbe Speicherlayout (skalares Layout), Padding ist nicht nötig.
Tupel sind verboten, weil .NET ihre Felder umsortieren darf. Der Debug-Build prüft das.

- **Vorteil:** Resource Layouts und Resource Sets entfallen in der API. Kein Binden pro Material, wenig Kosten pro
  Draw, und Indirect Draw wird später einfach.
- **Nachteil:** Ein falscher Index fällt nicht beim Kompilieren auf. Unbenutzte Textur-Plätze zeigen deshalb eine
  Fehlertextur in Magenta, sie liegt auf Index 0. Leere Plätze meldet die GPU-gestützte Validierung. Sie läuft in
  den Tests immer und im Spiel nur mit `--validate-shaders`, weil sie die GPU-Zeit vervielfacht.
- **Grenze der Validierung:** Einen falschen Bildzustand oder eine fehlende Barriere vor dem Lesen einer
  Bindless-Textur meldet sie nicht, das haben Versuche gezeigt. Deshalb bereitet nur eine Stelle Texturen zum Lesen
  vor, der `Uploader`. Für Render Targets leitet der Render Graph die Barrieren ab.
  Auch zwei Durchgänge nacheinander auf dasselbe Render Target prüft sie nicht.
- Vertices lesen die Shader ebenfalls aus Storage Buffern, damit entfallen Vertex-Layouts. Index Buffer bleiben.
- Push Constants sind auf 128 Byte begrenzt, das garantiert jede Vulkan-GPU.

### Speicher
- Der Allocator holt große Blöcke je Speichertyp und unterteilt sie. Große Render Targets bekommen eigenen Speicher.
- **Frame-Allocator:** 16 MB linearer Speicher pro Frame für Konstanten und dynamische Daten. Er liefert einen
  `Span<T>`, den Buffer und den Index des ersten Elements und wird zurückgesetzt, sobald die GPU den Frame beendet hat. Er wächst nicht zur
  Laufzeit. Läuft er voll, ist das ein Fehler mit klarer Meldung.
- **Uploads:** 64 MB Staging-Speicher pro Frame für Meshes und Texturen, größer darf eine einzelne Ressource nicht
  sein. Die Kopien laufen vor dem nächsten Frame. Ist der Speicher voll, wartet die RHI auf die GPU. Das ist beim Laden
  in Ordnung, beim Streamen muss die Menge pro Frame begrenzt werden. Eine eigene Transfer-Queue kommt erst mit dem Streaming.

### Lebensdauer
- Löschen macht das Handle sofort ungültig und stellt die Ressource in eine Warteschlange. Zerstört wird sie, wenn die
  GPU den letzten betroffenen Frame beendet hat. Erst dann werden Slot und Bindless-Index wieder frei.
- Beim Beenden meldet der Debug-Build nicht freigegebene Ressourcen mit Namen.

### Koordinaten
- Im Clip Space zeigt Y nach oben wie in der Welt. Dreiecke gegen den Uhrzeigersinn zeigen zum Betrachter, die anderen
  werden normalerweise verworfen.
- Die Tiefe ist umgekehrt: 1 an der nahen Ebene, 0 in unendlicher Ferne. Mit `float` bleibt sie so auch über
  Kilometer genau, eine ferne Ebene gibt es nicht.

### Synchronisation
- Der Render Graph gibt Zustandswechsel als Barrieren an, die RHI übersetzt sie nach Synchronization2. Sie selbst rät
  keine Zustände.

### Fehler
- **Falsche Benutzung:** Ungültige Handles und falsche Reihenfolge lösen immer eine Ausnahme aus, die Prüfung kostet
  fast nichts. Den Rest meldet im Debug-Build die Vulkan-Validierung, einschließlich Synchronisation.
- **Vulkan-Fehler:** Ausnahme mit Aufruf und Ergebniscode
- **Swapchain veraltet:** kein Fehler, sondern ein normaler Rückgabewert
- Jede Ressource trägt einen Debug-Namen, der auch in RenderDoc und in Validierungsmeldungen erscheint.

### Threads
Zunächst zeichnet ein Thread auf. Die API verhindert paralleles Aufzeichnen nicht, weil jede Command List ihren
eigenen Zustand hat. Eingebaut wird es erst, wenn eine Messung den Bedarf zeigt.

## Umfang in Meilenstein 1
`GraphicsDevice`, `Swapchain`, `CommandList`, Handles für Buffer, Texturen, Sampler, Shader und Grafik-Pipelines,
Frame-Allocator, Upload, Barrieren, Zeitmessung pro GPU-Pass.

Die Zeitmessung schreibt pro Pass zwei Zeitstempel. Gelesen werden sie erst, wenn der Frame ohnehin fertig ist, das
Ergebnis ist deshalb einige Frames alt und kostet keine Wartezeit. Die Auflösung liegt bei etwa 1 µs.

Dazugekommen in Meilenstein 2: Render Targets mit mehreren Samples, reine Tiefendurchgänge und Tiefenvergleich für
Schatten, Compute-Pipelines und beschreibbare 3D-Texturen für den Nebel.

Dazugekommen in Meilenstein 4: Pipelines, die neben einem Farbziel nur die Tiefe schreiben. Den Tiefentest besteht
seitdem auch dieselbe Tiefe noch einmal.

Bewusst später, jeweils mit dem ersten echten Nutzer:
| Funktion | Voraussichtlicher Anlass |
|---|---|
| Indirect Draw | viele Objekte in der City |
| Transfer-Queue | Streaming der Kacheln |
| paralleles Aufzeichnen | gemessener CPU-Engpass |
| Raytracing, Mesh Shader | nicht geplant |

## Voraussetzungen
Vulkan 1.3 mit den Funktionen aus `RequiredFeatures`, darunter Timeline-Semaphore, Descriptor Indexing und skalares
Layout. Die RTX 2070 im Entwicklungsrechner meldet alle, ebenso Indirect Draw mit GPU-seitiger Anzahl für später. Shader in HLSL,
beim Build mit DXC nach SPIR-V übersetzt.

## Abnahme
- Ein Test zeichnet viele Frames in ein verstecktes Fenster und misst **0 Byte** verwaltete Allokationen nach dem Aufwärmen.
- Handle-Pool, Speicher-Allocator, Frame-Allocator und Löschwarteschlange haben Unit-Tests ohne GPU.
- Ressourcen lassen sich während laufender Frames erstellen und löschen, ohne Meldung der Validierung.
- Größe ändern, Minimieren und Vollbild funktionieren ohne Meldung der Validierung.
- 10 000 einzelne Draws mit eigenen Konstanten und einem Pipeline-Wechsel je 100 Draws brauchen auf der CPU höchstens
  2 ms im Release-Build. Gemessen: 0,73 ms auf dem Entwicklungsrechner. Wird die Pipeline für jeden Draw neu gebunden,
  sind es 2 bis 3 ms, der Renderer sortiert deshalb nach Pipeline.
