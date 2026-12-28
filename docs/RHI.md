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

### Bindless
Es gibt einen einzigen Descriptor Set mit Arrays für Texturen, Sampler und Storage Buffer und ein einziges
Pipeline-Layout. Jede Ressource bekommt beim Erstellen einen Index. Shader erhalten die Indizes über Push Constants
oder aus Buffern.

- **Vorteil:** Resource Layouts und Resource Sets entfallen in der API. Kein Binden pro Material, wenig Kosten pro
  Draw, und Indirect Draw wird später einfach.
- **Nachteil:** Ein falscher Index fällt nicht beim Kompilieren auf. Dagegen helfen typisierte Indizes in C#, eine
  gut erkennbare Fehlertextur auf Index 0 und GPU-gestützte Validierung im Debug-Build.
- Vertices lesen die Shader ebenfalls aus Storage Buffern, damit entfallen Vertex-Layouts. Index Buffer bleiben.
- Push Constants sind auf 128 Byte begrenzt, das garantiert jede Vulkan-GPU.

### Speicher
- Der Allocator holt große Blöcke je Speichertyp und unterteilt sie. Große Render Targets bekommen eigenen Speicher.
- **Frame-Allocator:** linearer Speicher pro Frame für Konstanten und dynamische Daten. Er liefert einen `Span<T>`
  und die Adresse im Buffer und wird zurückgesetzt, sobald die GPU den Frame beendet hat. Er wächst nicht zur
  Laufzeit. Läuft er voll, ist das ein Fehler mit klarer Meldung.
- **Uploads:** Staging-Ringpuffer für Meshes und Texturen. Eine eigene Transfer-Queue kommt erst mit dem Streaming.

### Lebensdauer
- Löschen macht das Handle sofort ungültig und stellt die Ressource in eine Warteschlange. Zerstört wird sie, wenn die
  GPU den letzten betroffenen Frame beendet hat. Erst dann werden Slot und Bindless-Index wieder frei.
- Beim Beenden meldet der Debug-Build nicht freigegebene Ressourcen mit Namen.

### Synchronisation
- Der Renderer gibt Zustandswechsel als Barrieren an, die RHI übersetzt sie nach Synchronization2.
- Später leitet ein Render Graph die Barrieren ab. Die RHI selbst rät keine Zustände.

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

Bewusst später, jeweils mit dem ersten echten Nutzer:
| Funktion | Voraussichtlicher Anlass |
|---|---|
| Compute | Bloom, Nachtgrafik |
| Indirect Draw | viele Objekte in der City |
| Transfer-Queue | Streaming der Kacheln |
| paralleles Aufzeichnen | gemessener CPU-Engpass |
| Raytracing, Mesh Shader | nicht geplant |

## Voraussetzungen
Vulkan 1.3 mit Timeline-Semaphoren, Descriptor Indexing, Dynamic Rendering und Synchronization2. Die RTX 2070 im
Entwicklungsrechner meldet alle vier, ebenso Indirect Draw mit GPU-seitiger Anzahl für später. Shader in HLSL,
beim Build mit DXC nach SPIR-V übersetzt.

## Abnahme
- Ein Test zeichnet viele Frames in ein verstecktes Fenster und misst **0 Byte** verwaltete Allokationen nach dem Aufwärmen.
- Handle-Pool, Speicher-Allocator, Frame-Allocator und Löschwarteschlange haben Unit-Tests ohne GPU.
- Ressourcen lassen sich während laufender Frames erstellen und löschen, ohne Meldung der Validierung.
- Größe ändern, Minimieren und Vollbild funktionieren ohne Meldung der Validierung.
- 10 000 einzelne Draws brauchen auf der CPU höchstens 2 ms im Release-Build. **(Vorschlag, wird gemessen)**
