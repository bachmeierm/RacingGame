# Architektur

**(Vorschlag)** = noch nicht entschieden.

## Entschieden
- C# / .NET 10, Vulkan über Silk.NET
- Alles entsteht in diesem Repo, zugeschnitten auf das Rennspiel. PlanetEngine ist nur Referenz (Regeln in `AGENTS.md`).
- Eigene, neu aufgebaute RHI mit Vulkan-Backend, siehe `RHI.md`
- Fester Physik-Zeitschritt, datengetriebene Inhalte
- Keine verwalteten Allokationen zur Laufzeit, durch Tests abgesichert
- Editor im Spiel mit Dear ImGui, Daten als JSON
- Audio mit OpenAL Soft über Silk.NET, alle Geräusche berechnet das Spiel, siehe `milestones/M3-vertical-slice.md`
- Automodelle berechnet der Code, ein Format für fremde Modelle ist nicht nötig
- Grafikeinstellungen mit den Stufen Low, Medium, High und Ultra. Ziel bei 1440p auf der RTX 2070:

  | Stufe | Bildrate | Zeit pro Frame |
  |---|---|---|
  | Low, Medium | 144 FPS | 6,9 ms |
  | High, Ultra | mindestens 60 FPS | 16,7 ms |

  Was die Stufen ändern, steht unter „Grafikstufen und Kantenglättung“.

## Projekte
```
RacingGame              Programm: Fenster, Eingabe, Kamera, UI, Spielablauf
RacingGame.Simulation   Physik, Fahrmodell, KI-Fahrer, Duell, später Polizei
RacingGame.Rendering    Renderer, Shader, ImGui-Ausgabe
RacingGame.Audio        Tonausgabe, berechnete Klänge
RacingGame.RHI          Grafik-Abstraktion
RacingGame.RHI.Vulkan   Vulkan-Backend
RacingGame.Tests        Tests
```
Abhängigkeiten:
```
RacingGame ──> Simulation
           ──> Rendering ──> RHI
           ──> RHI.Vulkan ─> RHI
           ──> Audio
```
- `Simulation` und `Rendering` kennen sich nicht. `RacingGame` überträgt den Zustand in Renderdaten.
- `Rendering` kennt nur die RHI. Das Backend wählt allein der Einstiegspunkt.
- `Audio` kennt keines der anderen Projekte. `RacingGame` gibt Drehzahl, Last und Orte weiter.
- `ProjectDependencyTests` prüft diese Regeln für `Simulation`, `Rendering`, `Audio` und `RHI`.

## Abhängigkeiten von außen
| Paket | Zweck | Lizenz |
|---|---|---|
| Silk.NET.Windowing, Silk.NET.Input | Fenster und Eingabe über GLFW, direkte GLFW-Aufrufe für die Anzeigeskalierung | MIT |
| Silk.NET.Vulkan mit den Erweiterungen KHR und EXT | Vulkan-Aufrufe, Swapchain, Debug-Meldungen | MIT |
| ImGui.NET | Dear ImGui für Debug-Fenster, Editor und alle Anzeigen | MIT |
| Silk.NET.OpenAL | Aufrufe von OpenAL | MIT |
| Silk.NET.OpenAL.Soft.Native | OpenAL Soft als eigene DLL `soft_oal.dll` | LGPL-2.0-or-later |
| NUnit, NUnit3TestAdapter, Microsoft.NET.Test.Sdk | nur Tests | MIT |

Wer das Spiel weitergibt, muss den Lizenztext von OpenAL Soft beilegen und die DLL austauschbar lassen.

Fremde Assets:

| Datei | Zweck | Quelle | Lizenz |
|---|---|---|---|
| `Data/fonts/ChakraPetch-BoldItalic.ttf` | Schrift aller Anzeigen | Google Fonts, `ofl/chakrapetch` | SIL OFL 1.1 |

## Entscheidungen mit Begründung

### Zeitschritt: 240 Hz
- Bei 300 km/h bewegt sich ein Auto pro Schritt 0,35 m, bei 120 Hz wären es 0,69 m. Harte Federn und Kollisionen
  werden stabiler.
- Die Interpolation verzögert das Bild um bis zu einen Schritt: 4,2 ms statt 8,3 ms bei 120 Hz.
- **Preis:** doppelt so viele Schritte. Bei 60 FPS sind es vier pro Frame, daher galt bis Meilenstein 2 ein Budget
  von 0,5 ms pro Schritt. Mit Verkehr und Polizei ist es 1 ms. Reicht das nicht, werden zuerst weit entfernte Autos
  vereinfacht.

- **Frame-Uhr:** Der Monitor zeigt die Frames gleichmäßig, aber der Treiber gibt den Loop ungleichmäßig frei, zum
  Beispiel abwechselnd nach 4 und 10 ms. Wer damit rechnet, ruckelt, obwohl kein Bild fehlt. `FrameClock` glättet die
  gemessene Zeit und folgt auf Dauer genau der echten. Gemessen bei 144 Hz: statt 4 bis 18 ms rechnet das Spiel mit 6,4
  bis 7,7 ms (1. bis 99. Perzentil, High). Preis: Ein echter Einbruch der Bildrate kommt erst nach rund 20 Frames an.
- **Zeitlupe** ändert nicht den Schritt, sondern lässt ihn seltener laufen. Die Ergebnisse der Simulation bleiben damit
  gleich, und die Interpolation hält das Bild flüssig.

### Weltkoordinaten: Positionen als `double`, alles andere als `float`
- Bei 240 Hz und 1 m/s bewegt sich ein Körper nur 4 mm pro Schritt. `float` löst 4 km vom Ursprung rund 0,5 mm auf, bei
  16 km rund 2 mm. Langsame Bewegungen würden also sichtbar ungenau.
- Mit `double` hängt die Technik nicht mehr von der Kartengröße ab, die noch offen ist.
- `double` sind nur Weltpositionen. Geschwindigkeiten, Kräfte und Kontakte rechnen in `float` relativ zum Körper.
- Die GPU bekommt nur `float` relativ zur Kamera. Statische Geometrie liegt relativ zum Ursprung ihrer Kachel.

### Physik: eigene, auf Autos zugeschnittene Lösung
Wenig Abhängigkeiten sind ausdrücklich gewünscht. Eine allgemeine Physik-Engine ist nicht nötig, der Umfang bleibt
bewusst eng:

| Enthalten | Nicht enthalten |
|---|---|
| starre Körper aus Quadern und konvexen Hüllen | Gelenke, Ragdolls, Stoffe |
| statische Welt: Quader und Dreiecksnetze | verformbare Körper |
| Raycasts für Räder und Kamera | hohe, stabile Stapel |
| Kontakte mit Reibung und Impulsen | |
| Schutz vor Durchtunneln bei hohem Tempo | |

- **Vorteil:** volle Kontrolle über das Fahrgefühl, `double`-Positionen und Allokationen.
- **Risiko:** Kollisionen von Autos untereinander und mit Dreiecksnetzen haben viele Sonderfälle. Das kostet Zeit und
  Tests.
- **Entschieden am Ende von Meilenstein 2:** Es bleibt bei der eigenen Physik. Im echten Canyon ging bei 960 Crashs mit
  300 km/h kein Auto durch Straße, Fels oder Planke, und ein Schritt braucht im Schnitt höchstens 0,08 von 0,5 ms. Ein
  Wechsel zu BepuPhysics 2 hieße, Positionen in `float` zu rechnen und das Fahrgefühl neu abzustimmen.
- **Viele Autos gleichzeitig** sind mit dem Verkehr gemessen, siehe dort.
- Räder sind Raycasts, keine eigenen Körper: stabiler bei hohem Tempo und leichter abzustimmen.
- **Durchtunneln:** Kontakte entstehen schon, bevor sich Körper berühren, und begrenzen die Annäherung pro Schritt.
- **Ohne Kreiselmoment:** Es ist explizit gerechnet instabil, und ohne bleiben Autos im Sprung ruhiger. Dafür ist die
  Drehenergie länglicher Körper in der Luft nicht exakt konstant.
- **Federung:** Ein Strahl je Rad findet den Boden, das Rad hat keine Masse. Einen Anschlag gibt es nicht, bei starker
  Einfederung setzt die Karosserie auf.
- **Bordsteine:** Der Strahl sieht eine Kante als steile Wand, und der Dämpfer warf das Auto daran um. Ein Reifen ist aber
  breiter als eine Kante: Knickt der Boden um mehr als 37°, zählt die neue Neigung deshalb erst, wenn das Rad 20 cm quer
  über sie gerollt ist. Bis dahin federt es nur in der Höhe ein. Die Kollisionsform endet 7 cm über der sichtbaren
  Unterkante (`collisionHeightShare`), sonst schlägt ein geneigtes Auto gegen den Stein. In 96 Fahrten
  mit 50 bis 140 km/h sank die größte Neigung von 151° auf 8°.
- **Dreiecksnetze:** Einseitige Flächen, von hinten wirken sie nicht. Ein Raster aus 4-m-Zellen findet die wenigen
  Dreiecke in der Nähe. Bei zu vielen Kontakten bleiben die tiefsten.
- **Verdeckte Kanten im Netz:** Jede Dreieckskante kennt ihren Nachbarn. Wo die Fläche eben weiterläuft oder nach innen
  knickt, drückt sie nur entlang ihrer Normalen. An Außenkanten darf die Richtung bis zur Normalen des Nachbarn kippen.
  So bleibt eine schleifende Karosserie nicht hängen. Voraussetzung: Nachbarn teilen exakt dieselben Eckpunkte.
- **Verdeckte Kanten zwischen Körpern:** Der Schutz wirkt nur innerhalb eines Netzes. An bündigen Stößen zwischen
  Quadern, Netzen und Boden kann die Karosserie weiter hängen bleiben. Solche Ränder liegen deshalb im Boden, und eine
  Fläche, über die Autos schleifen, muss ein zusammenhängendes Netz sein.
- **Brechende Stücke:** Dreiecke eines Netzes können zu nummerierten Stücken gehören. Bricht eines, fehlen seine
  Dreiecke bei jeder Abfrage, und die Kanten der Nachbarn gelten als offen. So bleibt eine heile Planke eine glatte
  Fläche. Eigene Körper pro Stück hätten bündige Stöße, an denen Autos hängen bleiben.
- **Bruch vor dem Lösen der Kontakte:** Entscheidend ist das Tempo des Schwerpunkts quer zur Fläche. Nach dem Lösen
  hätte die Planke das Auto schon gestoppt. Nur Autos können etwas brechen, Trümmer und Pylonen prallen ab.
- **Trümmer:** höchstens 64 Körper mit festem Speicher. Sie berühren alles außer einander, das hält viele davon billig.
  Ihre Streuung hängt nur vom Bauteil ab, damit gleiche Eingaben das gleiche Ergebnis liefern. Gemessen im Canyon
  (Release): im Schnitt 34 µs pro Schritt, 99,9 % unter 0,18 ms, auch beim Durchbruch mit 200 km/h.
- **Stand:** Quader gegen Boden, statische Quader, Dreiecksnetze, Gelände und andere bewegliche Quader. Räder
  treffen nur die statische Welt, über liegende Pylonen fährt das Auto also ohne Stoß im Fahrwerk.

### Straße: Spline mit Querschnitten
- **Kurve:** zentripetaler Catmull-Rom-Spline. Er geht durch jeden Kontrollpunkt, bildet keine Schleifen, und ein
  verschobener Punkt ändert nur die Umgebung. Preis: Die Krümmung springt an den Punkten leicht. Eine runde Haarnadel
  braucht etwa fünf Punkte.
- **Querschnitte:** höchstens 1 m Abstand und immer einer an jedem Kontrollpunkt. Breite und Querneigung gehen weich
  ineinander über.
- **Körper:** Fahrbahn, Leitplanken und Felswände sind geschlossene Körper in einem gemeinsamen Netz. Die Fahrbahn
  reicht unter dem Rand hindurch, damit keine bündigen Kanten entstehen. Kollision und Bild nutzen dieselben
  Querschnitte, außer bei Leitplanken.
- **Leitplanken:** Für die Kollision sind sie eine glatte, geschlossene Wand, zu sehen sind gewellte Bleche und Pfosten.
  Beides ist gleich hoch und gleich dick, deshalb berühren Autos genau das, was man sieht. Nur der Spalt unter dem Blech
  ist dicht. Echte Pfosten würden schrammende Autos hängen lassen.
- **Randstreifen:** gehören zur Fahrbahn und liegen ohne Stufe neben ihr. Ihre Breite geht zwischen den Kontrollpunkten
  weich über, die Planke folgt.
- **Loser Untergrund:** Kies, Dreck und Gelände bieten weniger Haftung und bremsen, die Sperrfläche fährt sich wie
  Asphalt. Jedes Dreieck weiß nur, ob es lose ist. Kies und Dreck unterscheiden sich bisher allein im Aussehen, weil
  getrennte Werte beim Fahren kaum auffallen würden. Die Werte gehören zum Auto und stehen im Tuning-Fenster.
- **Felswand:** ein eigener Körper am Straßenrand, weil das 2-m-Raster des Geländes dort Zacken in die Fahrbahn
  schieben würde. Sie ist etwa 3 bis 6 m hoch, dahinter übernimmt das Gelände. Unten ist sie fast glatt, damit Autos
  daran entlangschrammen können. Die Unregelmäßigkeiten hängen nur vom Ort auf der Strecke ab.
- **Übergang zwischen Fels und Planke:** Die Planke biegt nach außen und endet tief im Fels, der Fels endet in der
  Planke. Läge ein Ende dicht unter der Oberfläche, blieben schrammende Autos daran hängen.
- **Brechende Leitplanken:** Form und Kollision sind die der festen Planken, beide gehen nahtlos ineinander über.
  Gezeichnet werden sie als einzelne Instanzen statt im Netz, denn eine heile Planke besteht aus genau den Blechen und
  Pfosten, in die sie zerbricht.
- **Zurücksetzen:** Jedes Auto merkt sich, wo es zuletzt mit allen Rädern auf festem Untergrund stand. Erst beim
  Zurücksetzen wird dazu die nächste Stelle der Straße gesucht, der Schritt bleibt billig. Wer auf einem tieferen
  Straßenstück landet und weiterfährt, kommt deshalb dorthin zurück.
- **Prüfung beim Laden:** Zu enge Kurven, zu steile Stücke und ungültige Werte sind Fehler mit Datei und Punkt.
- **Fahrbahn:** `CountryLaneMeshes` liefert nur die Fläche. Markierungen, Schraffur, Flicken und Risse zeichnet derselbe
  Shader wie in der Stadt, nur ohne Nässe. So flimmern die Linien auch auf Low nicht. Der Asphalt wechselt alle 420 m.
  In Kurven ist die Mittellinie durchgezogen. Das Szenenbild im Canyon kostet damit 0,1 ms mehr (2560 × 1440, Low und
  High, Release, RTX 2070).

### Straßennetz: Kreuzungen und Linien dazwischen
- **Plan und Netz:** Die Datei enthält nur Kreuzungen und Straßen mit Breite und Zwischenpunkten (`StreetPlan`). Alles
  andere berechnet `StreetNetwork` beim Laden: wie weit eine Kreuzung in ihre Straßen reicht, die runden Ecken und die
  Bordsteine. Straßen nutzen dieselbe Kurve wie die Canyon-Straße.
- **Kreuzungen sind waagerecht.** So passen beliebig viele Straßen mit beliebigen Winkeln lückenlos aneinander. Preis:
  An steilen Straßen entsteht vor jeder Kreuzung ein Absatz.
- **Gemeinsame Ecken:** Straßen, Kreuzungen und Gehwege teilen sich die Punkte, an denen sie sich berühren, und liegen
  in einem Kollisionsnetz. Bild und Kollision haben dieselbe Form. Der Bordstein ist schräg, damit kein Auto hängen
  bleibt.
- **Querschnitte nach Bedarf:** in Kurven dicht, auf Geraden alle 12 m. Das spart gegenüber 1 m rund 90 % der Dreiecke.
- **Markierungen** entstehen im Shader aus dem Ort auf der Straße, statt als eigene Flächen im Netz. Sobald eine Linie
  schmaler als ein Pixel wird, blendet sie aus, statt zu flimmern. Straßen unter 9 m Breite haben keine.
- **Belag:** `StreetLooks` leitet ihn aus dem Straßennamen ab, im Hafen liegen Betonplatten. So bleibt eine Straße über
  Kreuzungen hinweg gleich, und die Datei braucht keine neue Angabe. Preis: Er lässt sich nicht einzeln wählen.
  Es gibt frischen, normalen und alten Asphalt sowie Beton. Alle fahren sich gleich.
- **Flicken, Risse, Schachtdeckel und Pfeile** entstehen wie die Markierungen im Shader (`Asphalt.hlsli`). Die Pfeile
  zeigen dorthin, wo die Kreuzung wirklich Straßen hat. Der Verkehr wählt seine Spur unabhängig davon.
  Alles zusammen kostet in der Stadt 0,2 ms pro Bild (2560 × 1440, Low und High, Release, RTX 2070).
- **Ampeln** blinken gelb, wie nachts üblich. Das passt zur Regel des Verkehrs, einzeln über die Kreuzung zu fahren,
  und niemand fährt sichtbar bei Rot. `TrafficLightPlanner` stellt sie an Kreuzungen, an denen sich mindestens zwei
  Straßen ab 14 m Breite treffen. Sie werfen kein Licht und brechen beim Anfahren wie Laternen.
- **Blöcke** sind die Flächen zwischen den Straßen und werden aus dem Netz gesucht. Ihr Stil hängt in der Datei an
  einem Punkt im Block. So behält ein Block seinen Stil, wenn sich die Straßen um ihn ändern, und beim Teilen behält
  ihn die Seite mit dem Punkt.
- **Namen** stehen an jeder Straße. Straßen, die einander geradeaus fortsetzen, teilen sich einen. Der Editor benennt
  sie gemeinsam um, neue Straßen übernehmen den Namen ihrer Nachbarin.
- **Prüfung beim Laden:** Zu spitze Winkel und zu kurze Straßen sind Fehler mit der Nummer der Kreuzung oder Straße.
- **Landstraßen** haben statt Gehwegen und Laternen dasselbe Profil wie die Canyon-Straße: Kiesstreifen, Leitplanken
  oder Fels, dazu Querneigung. Die Angaben stehen an ihren Zwischenpunkten (`CountryProfile`). Ihre Leitplanken können
  noch nicht durchbrechen, der Plan wird dann abgelehnt.
  An den Enden einer Straße weichen Leitplanken und Fels zurück, sonst bleibt ein schrammendes Auto dort hängen.
- **Anschluss an den Canyon:** Die erste Kreuzung liegt am Ende der Canyon-Straße, der Editor hält beide zusammen. Eine
  Landstraße setzt sie von dort fort, mit gleicher Breite und gleichen Seiten, deshalb ist kein Übergang zu sehen.
  Duell und Gegner kennen nur die Canyon-Straße, deshalb bleiben beide in getrennten Dateien.
- **Anschluss am Gipfel:** Liegt eine Kreuzung am Anfang der Canyon-Straße, verbindet das Wegenetz beide. Der Editor
  hält sie dort nicht zusammen: Wer den Anfang verschiebt, muss die Kreuzung mitnehmen, sonst scheitert ein Test.
- **Abkürzungen** sind Straßen mit `isShortcut`. Polizei und Gegner dürfen sie nehmen, der Verkehr nicht. Die Karten
  zeichnen sie gestrichelt. `ShortcutGatePlanner` verschließt beide Enden mit Holztoren aus einzelnen Planken.
- **Prototyp-Karte:** `--prototype` lädt ein Netz nur aus Landstraßen, mit grauen Quadern statt Gebäuden. Es gibt dort
  Verkehr und Polizei, aber keine Garage und damit keinen Spielstand. Quader, Verstecke und Pursuit Breaker stehen in
  `prototype-places.json`.
- **Kosten:** 147 Straßen mit 25 km brauchen beim Laden etwa 25 ms (Ryzen 7 3700X). Ein Simulationsschritt mit einem
  Auto dauert im Mittel 0,06 ms (beides Release).

### Gebäude: Regeln statt Entwurf
- **Bebauung:** `BuildingPlanner` füllt jeden Block nach den Regeln seines Stils, von der Straße aus nach innen. Breite,
  Tiefe, Höhe, Abstände und Durchfahrten stehen in `Data/buildings.json`. Der Zufall hängt nur am Punkt des Blocks.
  Ein Block bekommt also immer dieselben Häuser, und eine Änderung an einem Block lässt alle anderen in Ruhe.
- **Geschlossene Fronten:** `RowPlanner` teilt die Fluchtlinie eines Blocks ohne Rest in Häuser auf. An Ecken und in
  Kurven verjüngen sie sich nach hinten, deshalb berühren sich die Fronten überall. Wo kein Haus passt, steht eine Mauer
  oder im Hafen ein Blechzaun, das sind etwa 2 % der Länge. Nur die Villen stehen frei hinter Gartenmauern.
- **Nachbarn sehen verschieden aus:** Farbe, Dach und Vorbauten folgen aus einer Zahl, die sich beim nächsten Haus der
  Reihe in jeder Auswahl unterscheidet.
- **Form:** Jedes Gebäude ist ein Quader, dessen Rückseite kürzer sein darf. Dächer, Balkone und Aufbauten
  sind nur sichtbar und liegen über den Autos.
- **Häuserreihen sind ein Körper.** Einzelne Quader würden schrammende Autos an jeder Fuge aufhalten. In einer Reihe
  reicht die Kollision überall bis zum höchsten Dach, was nur die Kamera merken kann.
- **Fassaden** rechnet der Shader aus dem Ort auf der Wand: Fenster, Läden, Türen und Tore. Texturen gibt es keine. In
  der Ferne ersetzt der Mittelwert die einzelnen Fenster, damit nichts flimmert. Preis: Nische und Fenstertiefe fehlen.
- **Höfe und Durchgänge:** Überall außer bei den Villen führt spätestens nach einer festen Länge Fassade ein Durchgang
  in den Hof. Er ist überbaut, beleuchtet und in der Neon-Allee beschildert, im Hafen ist es ein Tor. Im Hof lassen
  weitere Häuser Gassen frei. So hat jeder Block Abkürzungen und Verstecke. Ein Test flutet jeden Block von der Straße
  aus und findet Höfe ohne Zugang.
- **Über der Straße:** `StreetSpanPlanner` setzt Tore an die Grenzen von Chinatown und spannt Laternen von Haus zu Haus.
  Auch das sind Gebäude, die erst in einer bestimmten Höhe beginnen. Die Laternen sind nur sichtbar.
- **Schilder** zeigen in Chinatown Ornamente oder erfundene Buchstaben, keine Schriftzeichen. So steht dort nichts
  Unsinniges.
- **Wahrzeichen** stehen mit Ort und Richtung im Straßenplan und kommen vor allen anderen Häusern in ihren Block.
  `LandmarkLots` beschreibt, was Autos aufhält, `TowerShapes` und `LandmarkShapes` das Aussehen. Der Editor zeigt sie,
  verschieben lassen sie sich nur in der Datei. Passt eines nicht mehr in seinen Block, fehlt es.
- **Parks:** Ein Block der Universität kann offen sein. Dann stehen einzelne Gebäude zwischen alten Bäumen.
- **Pflanzen und Lampen** folgen ebenfalls aus dem Stil: Palmen an der Promenade, Gärten bei den Villen, Eichen an der
  Universität, kaltes Licht im Hafen. Sie stehen nicht in den Daten und lassen sich im Editor nur über Stil und Straßen
  ändern.
- **Boden:** Das Gelände kennt je Zelle eine Art: wild, Rasen oder befestigt. Befestigter Boden fährt sich wie Asphalt.
- **Zeichnen:** ein Netz je Block. Mit allen Gebäuden braucht die GPU in der Stadt bei 2560 × 1440 im Mittel 2,7 ms auf
  Low und 6,1 ms auf Ultra, höchstens 3,8 und 7,9 ms (Release, RTX 2070, 60 Stellen, ohne Straßenlampen und Spiegelung).

### Brücken und Tunnel: Merkmal eines Straßenpunkts
- **Daten:** Jeder Punkt einer Landstraße sagt, was die Straße bis zum nächsten Punkt trägt: Boden, Brücke oder Tunnel
  (`RoadStructure`). Alles andere folgt daraus. Im Editor wählt man es für den gewählten Punkt aus. Ein neuer Punkt
  übernimmt es von seinem Vorgänger. Ob der Hügel über einem Tunnel hoch genug ist, prüft der Editor nicht.
- **Auswählen:** Die Maus trifft im Editor die erste Fläche, Gelände oder Straße. Deshalb lässt sich auch eine Brücke
  anklicken, und neue Punkte liegen auf ihr statt auf dem Boden darunter.
- **Brücke:** Das Gelände darunter bleibt, wie es ist. `BridgePillars` stellt Pfeiler auf, aber nie auf eine andere
  Straße.
- **Tunnel:** Die Straße schneidet einen Graben mit steilen Wänden in das Gelände. Wände und Decke sind Teile der
  Straße wie Leitplanken. Darüber schließt `TunnelCover` den Hügel mit der Form des Geländes ohne Straßen.
- **Portal:** Die ersten 4 m sind breiter und 11 m hoch und verdecken den Rand der Böschung. Der Hügel muss dort 7 bis
  10 m über der Straße liegen, sonst ragt die Decke heraus oder über dem Portal bleibt ein Loch.
- **Grenze:** Über einem Tunnel darf keine andere Straße in den Boden schneiden. Eine Brücke darüber geht.
- **Ebenen:** Zwei Autos oder Orte mit weniger als 4 m Höhenunterschied sind auf derselben Straße, sonst auf einer
  anderen (`RoadLevel`). Das gilt überall gleich: beim Ausweichen und Rangieren, für Polizei und Tore der Rennen. Von
  Fahrbahn zu Fahrbahn braucht eine Brücke deshalb mindestens 5,5 m. Weniger wäre auch für Lastwagen zu eng.

### Gelände: Höhenraster
- **Kollision:** Die Dreiecke entstehen bei jeder Abfrage direkt aus den Höhen, samt Kanteninformation wie bei den
  Netzen. Als fertiges Netz bräuchten 2 × 2 km über 100 MB, das Raster braucht 4 MB.
- **Anpassung an die Straße:** Unter der Straße und knapp daneben liegt das Gelände 12 cm unter der Fahrbahn, danach
  geht es über die Böschungsbreite in die ursprüngliche Form über. Zwischen zwei Kehren zählen beide Straßenstücke
  nach Abstand, damit keine Stufe entsteht.
- **Straßenrand:** Die Seiten der Fahrbahn sind abgeschrägt. So kommt ein Auto vom Gelände wieder hinauf, statt an
  einer Stufe hängen zu bleiben.
- **Nur eine Höhe je Stelle:** Das Raster ist immer die unterste Ebene. Was darüber liegt, ist ein eigenes Netz, siehe
  Brücken und Tunnel. Löcher im Raster bräuchten dagegen Sonderfälle in jeder Abfrage.
- **Datei:** binär mit Version im Kopf, siehe `TerrainFile`. Zerstörte Dateien werden beim Laden abgelehnt.
- **Zeichnen:** Kacheln aus 128 × 128 Zellen, ohne Aussortieren unsichtbarer Kacheln und ohne Detailstufen. Mit dem
  Canyon allein (834 × 1279 Punkte) brauchte die GPU bei 1440p nur etwa 0,6 ms für die ganze Szene (RTX 2070). Mit dem Viertel sind es
  1241 × 2332 Punkte.
- **Höhe 0:** im Canyon das Meer, auf der Probestrecke ein endloser Boden mit Raster. Das Meer wird nur gezeichnet,
  die Kollision ist an beiden Orten dieselbe Ebene.

### Partikel: auf der CPU
- **Nur fürs Auge:** Partikel gehören nicht zur Simulation und berühren nichts. Ihr Zufall kann das Rennen deshalb nicht
  verändern. Neue entstehen nach jedem Simulationsschritt aus den Kontakten von Karosserie und Reifen und an den
  Fackeln.
- **Feste Menge:** 8192 in einem Ring, die ältesten werden ersetzt. Bewegen und Aufbereiten kostet am Ziel 0,09 ms
  CPU-Zeit pro Frame (Release), dafür lohnt sich keine Berechnung auf der GPU.
- **Zeichnen:** ein instanzierter Aufruf mit Flächen zur Kamera, nach allem anderen. Durchsichtige Flächen prüfen die
  Tiefe, schreiben sie aber nicht. Sortiert wird nur nach Rauch, Staub und Funken.
- **Kante am Boden:** Wolken von Reifen kennen die Ebene des Bodens unter sich und lösen sich dort weich auf, ohne die
  Tiefe zu lesen. Wo Wolken Felsen oder Planken schneiden, bleibt eine Kante.
- **Sicht geht vor:** Wie viel Licht von Lampen eine Wolke zurückwirft, ist begrenzt, und direkt vor der Kamera sind
  Wolken unsichtbar. Sonst blendet der Qualm des Gegners im eigenen Scheinwerferlicht, und der eigene füllt das Bild.
- **Kosten:** Nebel und Licht werden pro Ecke statt pro Pixel berechnet, weil sich Wolken vielfach überdecken. Gemessen
  mit zwei Autos im Drift (Release, RTX 2070, 2548 × 1414): das ganze Bild braucht dann höchstens 4,6 ms GPU-Zeit auf
  Low, 6,0 auf High und 11,5 auf Ultra.
- **Funken** kühlen von Weißgelb nach Rot ab und verlieren dabei Helligkeit. Ihre Farbe entsteht erst dadurch, denn
  das Tonemapping macht alles sehr Helle weiß. Sind sie dünner als ein Pixel, werden sie breiter und durchsichtiger
  statt zu flimmern.

### Reifen: Rutschen wird geschätzt
- Die Räder drehen und blockieren im Fahrmodell nicht. Wie schnell der Gummi rutscht, folgt deshalb aus dem seitlichen
  Tempo jenseits des Schräglaufs mit dem meisten Grip und daraus, wie nah die Bremskraft am Grip liegt. Der Wert ist nur
  für das Auge und ändert keine Kraft.
- **Bremsspuren** sind Flächen von 1 m Länge, 2 cm über der Straße, 8192 in einem Ring. Sie hängen an der Welt statt an
  einer Textur der Straße, die bei 4,6 km viel zu groß wäre. Auf losem Untergrund gibt es keine, dort staubt es.
- Menge und Haltbarkeit stehen in `Data/tires.json` und im Tuning-Fenster unter „Tires“.

### Automodelle: berechnet aus Linien
- Ein `CarDesign` beschreibt ein Auto durch wenige Kurven: Haube, Seite und Dach entlang der Länge. `CarBodyShape`
  spannt daraus eine glatte Haut, `CarCabinShape`, `CarFrontShape` und `CarRearShape` ergänzen Kabine, Front und Heck.
  Eine neue Form ist ein neuer Datensatz statt einer Modelldatei.
- **Fugen** von Türen und Hauben sind schmale dunkle Streifen in der Haut, keine echten Spalten. `CarEnd` beschreibt
  die gewölbte Fläche an Front und Heck, damit Lampen und Gitter ihr folgen.
- **Scheiben** sind durchsichtig und liegen am Ende der Indizes jeder Form. Sie werden nach der ganzen Szene gezeichnet
  und nicht nach Entfernung sortiert. Zwei Scheiben hintereinander mischen sich deshalb manchmal in falscher
  Reihenfolge, was bei dunklem Glas nicht auffällt. Der Innenraum zeigt nur, was über der Fensterlinie liegt.
- **Lack und Scheiben** spiegeln Himmel, Mond und alle Lampen. Nachts sind Kanten nur an solchen Reflexen zu erkennen,
  deshalb sind sie heller als in Wirklichkeit.
- **Die Straße im Lack ist erfunden:** `Car.hlsli` berechnet Fenster und Neonschilder, die fest in der Welt stehen und
  beim Fahren über den Lack gleiten. Eine echte Spiegelung müsste die Stadt für jedes Auto noch einmal zeichnen.
  `StreetSurroundings` blendet sie außerhalb der Stadt aus.
- **Nur Optik:** Kollisionskasten und Räder kommen weiter aus den Fahrwerten. Weicht die Größe ab, wird die Form
  gestreckt.
- Die Teile werden nach Form sortiert, sichtbare Nachbarn mit gleicher Form zeichnet ein Aufruf.

### Ton: berechnet auf eigenem Thread
- **Kein Klang kommt aus Dateien.** Ein `ISynthesizer` berechnet fortlaufend Samples, OpenAL Soft mischt, legt sie in
  den Raum und verschiebt die Tonhöhe bei Bewegung.
- **Eigener Thread:** Er füllt die Puffer nach, sonst risse der Ton bei jedem langen Frame ab. Vier Puffer sind 43 ms,
  das ist die Verzögerung zwischen Pedal und Ohr. Spiel und Thread tauschen nur einzelne Werte aus, ohne Sperren.
- **Motor:** ein V8 aus seinen einzelnen Zündungen. Jede schickt einen Druckstoß in das Rohr ihrer Zylinderreihe, das
  offene Ende wirft ihn zurück. Der Klang entsteht so aus Drehzahl und Last statt aus überblendeten Aufnahmen.
- **Übrige Klänge:** Reifen, Karosserie und Auspuff entstehen aus gefiltertem Rauschen und schwingenden Resonatoren,
  je Auto eine eigene Quelle an seinem Ort. Der Fahrtwind gehört zur Kamera. Auslöser sind dieselben Zustände wie
  bei Funken, Rauch und Flammen, damit Bild und Ton nicht auseinanderlaufen.
- **Schleifen** ist Metall, das viele Male pro Sekunde haftet und rutscht, dazu heller Abrieb und Dröhnen. Es läuft
  gleichmäßig durch: Pausen klingen nach Knistern, ein fester Ton oder langes Nachschwingen nach Glocke.
- **Boost** ist ein Gasbrenner: Er zündet mit einem dumpfen Schlag, dann faucht die Flamme über einem leisen Pfeifen, das
  mit dem Druck ansteigt. Am Ende entweicht der restliche Druck mit einem Zischen, nach kurzem Antippen entsprechend
  leiser.
- **Turbo:** Er pfeift, sobald ein Auto `HighSpeedThrust` hat, und bläst ab, wenn das Gas schließt, also auch bei jedem
  Gangwechsel. Er läuft träge der Drehzahl nach, das wirkt nur auf den Klang.
- **Maras Auftritt:** `EntranceSynthesizer` ist ein dunkler Ton, der bis zu ihrem Stopp anschwillt, dann ein Schlag und
  ein Herzklopfen.
- **Werkstatt:** `WorkshopSynthesizer` begleitet jede Kamerafahrt mit einem Luftzug und rastet am Ziel ein, mit Metall,
  Druckluft oder Zischen je nach Bauteil. Eine neue Auswahl ersetzt die alte sofort. `GateSynthesizer` ist das Rolltor.
- **Ereignisse** wie Aufprall und Fehlzündung gehen nach jedem Simulationsschritt an den Thread. Mehrere innerhalb
  eines Puffers zählen als das stärkste.
- **Kamera als Ursprung:** Alle Orte sind relativ zur Kamera, wie beim Rendern. Zeitlupe macht alle Klänge tiefer.
- **Ohne Tonausgabe** läuft das Spiel stumm weiter und meldet das in der Konsole. Die Werte stehen in
  `Data/sound.json`.

### Gänge und Tacho: nur Anzeige
- `Gearbox` leitet Gang und Drehzahl in jedem Schritt aus Tempo und Pedalen ab und wirkt auf nichts zurück. Er liegt
  trotzdem in der Simulation, weil Tacho, Auspuff und später der Sound für jedes Auto denselben Zustand brauchen.
- Hochgeschaltet wird immer am roten Bereich, zurück je nach Gas. Beide Grenzen liegen so weit auseinander, dass
  Antippen des Gases bei gleichem Tempo nicht ständig schaltet. Leerlauf, roter Bereich, Länge des ersten Gangs und
  Schaltzeit stehen in `Data/test-car.json`, der sechste Gang endet beim Höchsttempo mit Boost.
- Der Tacho zeigt das Tempo der ganzen Bewegung. Das Tempo in Fahrtrichtung sinkt im Drift, obwohl das Auto gleich
  schnell ist.

### Auspuff: Flammen am Auto
- **Flammen** entstehen in jedem Bild neu aus der interpolierten Lage des Autos. Als normale Partikel lägen sie bei
  hohem Tempo bis zu 30 cm neben den Rohren, weil Partikel nicht zwischen zwei Schritten interpoliert werden. Funken
  fliegen frei und sind deshalb normale Partikel.
- **Fehlzündungen** folgen aus dem Zustand von `Gearbox` und dem Gas: beim Hochschalten unter Gas und beim Loslassen bei
  hoher Drehzahl, mit einer Pause dazwischen. Die KI regelt das Gas ständig nach und würde sonst dauernd knallen.
- **Licht:** eine Lampe pro Auto in alle Richtungen und nur, solange etwas brennt. Jede Lampe kostet in jedem Pixel und
  im Nebel Zeit.
- Größe, Helligkeit und Häufigkeit stehen in `Data/exhaust.json` und im Tuning-Fenster unter „Exhaust“.

### Straßenrand: Physik erst beim Aufprall
- **Stehende Objekte** sind nicht Teil der Physik. Pro Schritt wird nur geprüft, ob ein Auto sie berührt. Erst dann
  entsteht ein loser Körper. So bleiben tausende Dinge nahezu kostenlos und können nicht von selbst umfallen. Ein Raster
  mit Zellen von 16 m findet die Objekte neben einem Auto.
- **In der Stadt** stellt `StreetPropPlanner` rund 6600 Dinge auf die Gehwege, passend zum Stil des Blocks. Sie folgen
  wie die Lampen aus dem Straßenplan und stehen in keiner Datei. Haltestellen und Marktstände bestehen aus mehreren
  Objekten, die einzeln wegfliegen.
- **Lampen** lassen sich alle umfahren und gehen dabei aus. Ein fester Mast beendet jede Fahrt auf der Stelle, und das
  oft wegen weniger Zentimeter. Sie wiegen nur 40 bis 50 kg, damit das Auto höchstens 7 % seines Tempos verliert.
- **Wieder aufstellen:** Was mehr als 400 m vom Spieler entfernt ist, steht wieder. Pro Schritt wird ein Objekt geprüft,
  jedes kommt also etwa alle 30 s an die Reihe.
- **Boost:** Jedes umgefahrene Ding füllt den Boost um `boostFromKnockOver` in `Data/test-car.json`.
- **Umfahren:** Das Objekt fliegt etwas schneller weg, als das Auto folgt, sonst geriete es unter die Räder. Das Auto
  gibt dafür Schwung ab, aber keine Drehung. Ein Schild kostet etwa 1 % des Tempos, eine Laterne oder ein kleiner
  Baum bis zu 7 %. Haltestellen und Stände fliegen höher, damit sie die Sicht freigeben.
- **Zerbrechen:** Dinge aus Glas, Laternen und kleine Bäume fliegen nicht mehr im Ganzen weg. `BrokenBoxes` zeichnet sie
  zerstört, in der Simulation bleibt es bei einfachen Quadern.
  - **Haltestelle:** Die Scheibe zerspringt in Splitter, übrig bleibt der Rahmen mit Resten in den Ecken.
  - **Laterne:** Der Mast knickt, und der Kopf bricht als eigener Körper ab (`LampHead`). Er fällt fast senkrecht, denn
    das Auto trifft weit unten.
  - **Kleiner Baum:** Er bricht 40 cm über dem Boden ab.
  - **Stümpfe** von Laternen und Bäumen bleiben stehen, bis das Objekt weit weg vom Spieler wieder aufgestellt wird. Sie
    sind nur sichtbar. Als Hindernis würden sie jedes Auto aufhalten, das dahinter fährt.
  - **Klang:** `DebrisSynthesizer` berechnet Glas und Holz. Eine einzige Quelle folgt dem letzten Bruch.
- **Bruchstücke** von Planken und umgefahrene Objekte teilen sich einen Vorrat von 64 Körpern.
- **Höhe:** Gespeichert sind nur Art, Ort und Richtung. Die Höhe folgt beim Laden aus Straße und Gelände, damit nichts
  schwebt, wenn sich darunter etwas ändert.
- **Schilder** werfen das Licht einer Lampe zu ihr zurück wie echte Folie. Der Anteil ist begrenzt, sonst überstrahlt
  das Weiß den Pfeil.
- **Das Licht der Laternen** wirft keine Schatten. Weiter als 350 m entfernt wird nur ihr Licht gezeichnet, nicht der
  Mast. Niedrige Dinge verschwinden schon nach 180 m.
- **Kosten** im Canyon mit 100 Objekten: im Mittel 0,1 bis 0,3 ms GPU-Zeit, höchstens 8,9 ms für das ganze Bild auf
  Ultra (Release, RTX 2070, 2548 × 1414, 60 Stellen). In der Stadt ist zwischen einem Bild mit und ohne die 6600 Dinge
  kein Unterschied messbar: 9,5 ms auf High und 7,0 ms auf Low (3840 × 2160, Median aus drei Läufen).

### Natur: wenige Formen, tausendfach gezeichnet
- **Formen:** Bäume, Büsche, Hecken, Efeu und Felsen, je drei Varianten, beim Laden berechnet. Drehung, Größe und
  Helligkeit unterscheiden gleiche Formen.
- **Zeichnen:** Alle Instanzen liegen fest auf der GPU. Gleiche Formen in einer Kachel von 96 m sind ein
  Zeichenaufruf, pro Frame wählt die CPU nur sichtbare Kacheln aus. Büsche enden nach 220 m, Felsen nach 450 m,
  Bäume nach 1300 m.
- **Kleine Bäume** lassen sich umfahren: alle Straßenbäume und im Canyon alles unter 80 % der normalen Größe. Ihre
  Stämme sind Objekte am Straßenrand (`RoadsideKind.SmallTree`), die beim Laden aus den Pflanzen folgen. Ein gefällter
  Baum teilt den Zeichenaufruf seiner Kachel in zwei und wird mit eigener Drehung einzeln gezeichnet.
- **Kollision:** Dicke Stämme sind Säulen, Felsen ab 0,6 m Radius haben genau ihre sichtbare Form. Beide sind normale
  Dreiecksnetze, das Suchraster der Physik macht ihre Zahl fast kostenlos. Kleinere Felsen sind nur sichtbar, sonst
  wären sie Schanzen.
- **Kamera:** Strahlen gehen durch Stämme hindurch. Sonst spränge die Kamera bei jedem Baum, der zwischen ihr und dem
  Auto vorbeizieht.
- **Büsche** kennt die Physik nicht. Blätter sind ein reiner Effekt und entstehen, wo ein Auto einen Busch berührt.
- **Stadt:** `PlantingPlanner` pflanzt nach dem Straßenplan: Bäume neben den Bordstein, Hecken hinter Gartenmauern, Efeu
  an Mauern und Fassaden. Lampen haben Vorrang vor Bäumen, Bäume vor den Dingen auf dem Gehweg.
- **Kosten** im Canyon mit 10.344 Objekten: im Mittel 0,2 bis 0,7 ms GPU-Zeit je nach Stufe (Release,
  RTX 2070, 2548 × 1414, 60 Stellen). Die Zeit pro Simulationsschritt ändert sich nicht messbar.
- **Höhe und Abstand:** Gespeichert sind Art, Ort, Drehung und Größe, binär wie das Gelände. Die Höhe folgt dem Boden.
  Was zu nah an der Straße läge, fehlt nur im Bild und kommt wieder, wenn die Straße wegrückt.

### Editor: unveränderliche Zustände
- Ein Zustand besteht aus Kontrollpunkten, unberührtem Gelände, den Objekten am Straßenrand, der Natur und dem Plan der
  Straßen und ändert sich nie.
  Rückgängig heißt deshalb nur, den vorherigen Zustand wieder anzuzeigen, Bearbeitungen brauchen keine Umkehrung.
  Preis: Jeder Schritt am Gelände behält ein ganzes Raster, mit dem Viertel 12 MB. Der Verlauf ist auf 100 Schritte
  begrenzt.
- Jede Änderung an Straße, Straßennetz oder Gelände baut alles davon komplett neu, Objekte am Straßenrand nicht.
  Hochgeladen werden nur geänderte Kacheln und das Straßennetz. Mit dem Viertel dauert das je Änderung etwa 80 ms für
  das Gelände, 75 ms, um Straßen von Natur freizuhalten, und 40 ms für das Netz (Release, 16 Threads). Beim Ziehen
  ruckelt es also sichtbar, der Stil eines Blocks ändert sich sofort.
- Die Simulation steht, solange der Editor offen ist. Eine Testfahrt erzeugt die Szene neu, weil Kollisionsnetze
  unveränderlich sind.

### Fahrmodell: Zielwerte statt Motordaten
- Eingestellt werden Zeit auf 100 km/h, Höchsttempo und Bremsweg. Daraus folgen eine konstante Antriebskraft, der
  Luftwiderstand und die Bremskraft. So lässt sich das Auto direkt nach Gefühl abstimmen, ohne Drehmomentkurve.
- **Getriebe und Turbo** ergänzen die konstante Kraft: `LowSpeedThrust` wirkt im Stand und nimmt mit dem Tempo ab,
  `HighSpeedThrust` wirkt bei zwei Dritteln des Höchsttempos am stärksten. Beide sind bei Höchsttempo 0, damit es
  dort bleibt, wo es eingestellt ist. Beim Serienauto sind beide Werte 0, es fährt also exakt wie vor dem Tuning.
- **Reifen:** Die Seitenkraft steigt mit dem Schräglaufwinkel bis zu einem Höchstwert und fällt danach langsam ab.
  Längs- und Seitenkraft teilen sich denselben Grip.
- **Räder drehen nicht durch und blockieren nicht.** Ihre Drehung ist nur sichtbar. Das spart eine steife, schwer
  abzustimmende Rechnung. Handbremse und Drift müssen den Grip deshalb direkt verändern.
- **Lenkung:** Der größte Einschlag folgt aus Tempo und Grip. Gegenlenken im Rutschen darf weiter einschlagen.
- Seitenkräfte greifen über dem Boden an (einstellbar), sonst würde ein Auto mit so viel Grip umkippen.

### Render Graph: klein und fest
- Jeder Durchgang meldet beim Aufbau an, welche Texturen er liest und wohin er zeichnet. Daraus leitet der Graph einmal
  alle Barrieren ab. Pro Frame spielt er sie nur noch ab, ohne Allokationen.
- **Grund:** Eine fehlende Barriere vor einer Bindless-Textur meldet die Vulkan-Validierung nicht. Der Graph lehnt
  deshalb Durchgänge ab, die Inhalte lesen, die es noch nicht oder nicht mehr gibt.
- **Bewusst weggelassen:** Er sortiert keine Durchgänge, lässt keine weg und teilt keinen Speicher zwischen Texturen,
  wie es PlanetEngine kann. Die Reihenfolge im Code ist die Reihenfolge auf der GPU.
- Die Texturen gehören dem Graph und folgen der Fenstergröße, nur Schattenkarten und Nebelraster haben eine
  feste. Ihr Inhalt gilt nur für einen Frame.

### HDR, Bloom und Tonemapping
- **Szene:** gezeichnet mit 16 Bit Gleitkomma pro Kanal. Lichter sind darin heller als Weiß, nur deshalb können sie
  glühen, ohne dass helle Flächen mitleuchten.
- **Bloom:** Der helle Anteil wird in sechs Stufen halbiert und auf dem Rückweg stufenweise gemischt. Das ergibt einen
  weiten, weichen Schein für wenig GPU-Zeit. Es läuft als normale Zeichendurchgänge, Compute war nicht nötig.
- **Tonemapping:** die filmische ACES-Kurve. Sie gibt tiefe Schatten und viel Kontrast, sehr helle Farben laufen ins
  Weiße. Preis: Farben weichen sichtbar von ihren Ausgangswerten ab, Flächen müssen im Spiel beurteilt werden.
- **Belichtung** ist fest eingestellt statt automatisch. Nachts würde eine Automatik dunkle Stellen aufhellen und die
  Stimmung zerstören.
- **Rauschen** von einer Farbstufe verdeckt die Streifen, die dunkle Verläufe mit 8 Bit sonst zeigen.
- Die Bedienoberfläche kommt danach, sie behält ihre Farben. Die Werte stehen in `Data/graphics.json`.

### Licht: eine kurze Liste und ein Raster
- **Bewegliche Lampen** stehen in einer kurzen Liste, mit der jeder Pixel rechnet: Autos, Fackeln, Flammen.
- **Feste Lampen** liegen in einem flachen Raster mit Zellen von 8 m: Laternen, Läden, Schilder. Jede Zelle kennt die
  Lampen, die sie erreichen, und ein Pixel rechnet nur mit denen seiner Zelle. Das Raster entsteht beim Laden und
  bleibt auf der GPU. Fläche, Nebel und Rauch schlagen darin mit ihrem Ort nach, egal von wo man schaut.
- **Warum keine Kacheln im Bild:** Die müsste die GPU in jedem Bild neu füllen, obwohl fast alle Lampen stillstehen.
  Der Preis ist, dass viele *bewegliche* Lampen teuer bleiben.
- **Umgefahrene Laternen** gehen über ein Bit je Lampe aus, das Raster bleibt unverändert.
- **Straßenlaternen** folgen aus den Straßen und stehen nicht in den Daten. Leuchtreklame folgt aus den Gebäuden. Ihre
  Zeichen sind zufällige Buchstaben, damit keine echten Namen entstehen.
- **Kosten** in der Stadt bei 2560 × 1440: im Mittel 3,7 ms auf Low, 4,1 auf Medium, 4,9 auf High und 7,4 auf Ultra,
  höchstens 5,6, 6,1, 6,8 und 10,7 ms (Release, RTX 2070, 60 Stellen, ohne Spiegelung).
- **Ein Lampenpaar ist ein Licht** in der Mitte. Bei 1,2 m Abstand sieht man keinen Unterschied, es spart die Hälfte.
- **Bewusst unrealistisch:** Lampen verlieren mit der Entfernung viel weniger Helligkeit als echte, und flach
  getroffener Asphalt wirft einen Teil des Lichts zurück. Physikalisch richtig wäre alles direkt vor dem Auto weiß und
  die Straße in 50 m schwarz.
- Mond, Himmel, Autolichter, Laternen und Nebel stehen in `Data/atmosphere.json`.
- **Fackeln** sind Lampen ohne Kegel und ohne Schatten, je Tor vier. Weiter als 450 m entfernt sind sie aus, deshalb
  zahlt der Rest der Strecke nichts dafür. Direkt am Ziel braucht die GPU für die Szene 1,7 bis 2,5 ms und für den
  Nebel 0,1 bis 2,5 ms, alle Stufen laufen mit 144 FPS (Release, RTX 2070, 2548 × 1414).

### Schatten: vier Karten für den Mond, eine für die Scheinwerfer
- **Mond:** Vier Karten decken die Sicht bis 18, 70, 300 und 1400 m ab. Nahe Schatten sind so scharf, und trotzdem
  verdunkelt ein Berghang das Tal. Jede Karte bewegt sich nur in ganzen Texeln durch die Welt, sonst würden alle
  Schattenkanten beim Fahren kriechen.
- **Scheinwerfer:** Nur die erste Lampe der Szene hat eine Karte, das sind die Scheinwerfer des Spielers. Die des
  Gegners leuchten durch Planken hindurch, das fällt kaum auf und spart einen Durchgang.
- Alle Karten entstehen in jedem Frame neu. Netze außerhalb der Karte überspringt der Renderer, bei den Scheinwerfern
  auch alles jenseits ihrer Reichweite.
- **Weiteste Mondkarte:** Sie enthält fast das ganze Gelände, deshalb zeichnet sie nur jeden zweiten Punkt und keine
  Autos. Im Bild ändert das nichts Sichtbares, verglichen an acht Stellen auf Low.
- **Gemessen** in einer Verfolgung im Viertel (Release, RTX 2070, 2560 × 1440): Die Einsparungen senken die GPU-Zeit
  für alle fünf Karten auf Low von 3,4 auf 1,3 ms und auf Ultra von 5,1 auf 3,4 ms. Die meiste Zeit kostet weiterhin
  die Geometrie, nicht die Auflösung.

### Nasse Straßen: die Szene ein zweites Mal
- **Verfahren:** Die Stadt wird an der Straße gespiegelt in ein kleineres Bild gezeichnet, das der Asphalt nachschlägt.
  Pfützen zeigen es scharf. Dazwischen liegt eine senkrecht verwischte Fassung, wie rauer Asphalt sie erzeugt.
- **Verglichen und gemessen** auf Low: nur die Lampen als berechnete Glanzlichter kosten im Mittel 4,2 ms je Bild, das
  gespiegelte Bild 4,1 ms. Es zeigt zusätzlich Schilder, Fenster und Autos, deshalb nutzen es alle Stufen.
- **Nicht gebaut** sind Spiegelungen aus dem fertigen Bild. Ihnen fehlt alles oberhalb des Bildrands, und gerade dort
  hängen die Schilder. Raytracing scheidet aus, weil Low und Medium damit nicht auf 144 FPS kommen.
- **Eine Ebene:** Sie folgt der Straße unter der Kamera samt Neigung. Weiter entfernte Straßen mit anderer Neigung
  spiegeln leicht verschoben. Was unter der Ebene liegt, schneidet die Projektion ab.
- **Im Spiegel fehlen** Gelände, Pflanzen, Rauch und Funken. Mehr als 250 m neben den Straßen entfällt er ganz, der
  Canyon bleibt trocken. Auf die Haftung hat Nässe keinen Einfluss.
- **Schärfe:** ein Viertel der Fenstergröße auf Low und Medium, die Hälfte auf High, die volle auf Ultra.
- **Kosten** in der Stadt bei 2560 × 1440: im Mittel 4,1 ms auf Low, 4,5 auf Medium, 5,5 auf High und 9,1 auf Ultra,
  höchstens 6,1, 6,5, 7,5 und 12,9 ms (Release, RTX 2070, 60 Stellen).

### Häuser: erst die Tiefe, dann die Farbe
- **Verfahren:** Ein erster Durchlauf zeichnet nur die Tiefe aller Häuser. Der zweite berechnet dann nur noch die
  Wände, die wirklich zu sehen sind. Beide brauchen exakt dieselbe Tiefe, dafür ist die Position im Shader als
  unveränderlich markiert.
- **Grund:** In 4K kostet die Szene fast nur Pixel. Bei 960 × 540 bleiben von 5,6 ms noch 0,8. Verdeckte oder ferne
  Blöcke wegzulassen spart nur Geometrie und lohnt sich deshalb nicht. Für Straßen und Gelände brachte der Durchlauf
  keinen weiteren Gewinn.
- **Gemessen** in 4K an 30 Stellen der Stadt, zusammen mit den kleineren Zellen der Lampen (Release, RTX 2070): Das
  ganze Bild braucht im Mittel 6,1 statt 7,2 ms auf Low und 8,4 statt 9,4 ms auf High, an der teuersten Stelle etwa
  8,0 statt 11,5 und 11,4 statt 14,9 ms.
- **In einer Fahrt** in 4K auf High mit Heat 4 waren es im Mittel 123 FPS. 99 % der Bilder brauchten höchstens 12,1 ms,
  vorher 14,2. Verfolgt wurde das Auto dabei in 28 % der Zeit.
- **Mit geschlossenen Fronten** braucht dieselbe Messung im Mittel 6,4 ms auf Low und 8,7 ms auf High, an der teuersten
  Stelle etwa 9,8 und 13,2 ms.
- **Mit Chinatown und Universität** sind es im Mittel 6,8 und 9,1 ms, an der teuersten Stelle 10,7 und 13,5 ms. Der
  Zuwachs steckt vor allem in den Schatten der Bäume.

### Nebel: ein Raster vor der Kamera
- **Verfahren:** Compute-Shader füllen ein 3D-Raster bis 250 m vor der Kamera, erst mit Dichte und ankommendem Licht,
  dann von vorn nach hinten aufsummiert. Jede Fläche liest daraus einen Wert. So entstehen Lichtkegel, Schatten im
  Nebel und Schwaden, und neue Lampen wie die Fackeln leuchten von selbst mit.
- **Dahinter** rechnet eine Formel ohne Schwaden, Lampen und Schatten weiter. Nach 1500 m endet der Nebel: Er liegt im
  Canyon, nicht über dem Meer. Sonst wären Stadt und Mond vom Tal aus nie zu sehen.
- **Zwei getrennte Helligkeiten** für Mond und Lampen sind unrealistisch, aber nötig. Echter Nebel würde die Nacht
  so stark aufhellen, dass sie wie ein trüber Tag wirkt.
- **Bewusst weggelassen:** Eine Glättung über mehrere Frames. Sie erlaubt gröbere Raster, zieht aber bei hohem Tempo
  Schlieren.
- **Gemessen** im Canyon (Release, RTX 2070, 2548 × 1414): 0,1 bis 0,6 ms GPU-Zeit auf Low bis High, 2,6 ms auf Ultra.
  Low bis High laufen mit 144 FPS, Ultra an den teuersten Stellen mit etwa 120.

### Ferne: berechnet statt gemalt
- **Stadt:** einige tausend Lichter als Flächen zur Kamera, in einem instanzierten Aufruf. Sie stehen fest in der Welt,
  die Parallaxe stimmt deshalb von selbst. Ein fester Startwert erzeugt immer dieselbe Stadt, sie braucht keine Datei.
  Ist ein Licht kleiner als ein Pixel, wird es größer und durchsichtiger statt zu flimmern.
- **Meer:** eine Ebene. Wellen, die kleiner als ein Pixel sind, machen das Wasser rauer statt zu flimmern. Daraus
  entsteht die breite Spiegelung des Mondes. Die Wellen bewegen sich nur mit dem Wind des Nebels.
- **Himmel:** Mond, Sterne und das Leuchten über der Stadt entstehen im Shader. Der Mond ist doppelt so groß wie in
  Wirklichkeit und steht tief, damit er beim Fahren im Bild ist.
- **Grenze:** Es sind nur Lichter, keine Gebäude. Aus der Nähe trägt das nicht. Die befahrbare Stadt ersetzt sie.

### Grafikstufen und Kantenglättung
| Stufe | Kantenglättung | Bloom ab | Schattenkarten | Nebelraster |
|---|---|---|---|---|
| Low | keine | viertel Auflösung | 1024² | 96 × 56 × 48 |
| Medium | MSAA 2x | halber Auflösung | 1024² | 128 × 72 × 64 |
| High (Standard) | MSAA 4x | halber Auflösung | 2048² | 160 × 88 × 96 |
| Ultra | MSAA 8x | halber Auflösung | 4096² | 240 × 136 × 128 |

- **MSAA statt TAA oder FXAA:** Es glättet Geometriekanten ohne Schlieren bei hohem Tempo und ohne Unschärfe. Preis:
  Es kostet Grafikspeicher, und Flimmern innerhalb einer Fläche muss der Shader selbst vermeiden.
- Kann die GPU weniger Samples, nimmt das Spiel so viele wie möglich.
- Umschalten geht im laufenden Spiel im Tuning-Fenster unter „Graphics“. Dabei entstehen Pipelines und Texturen neu,
  das ist die eine Ausnahme von der Regel, sie nur beim Laden zu erstellen.
- **Gemessen** im Canyon (Release, RTX 2070, 2548 × 1414): 0 Byte pro Frame. Alle Durchgänge zusammen brauchen im
  Schnitt 2,8 ms GPU-Zeit auf Low, 3,1 auf Medium, 3,5 auf High und 6,3 auf Ultra, siehe Abnahme von Meilenstein 2.

### Drift: Zielwinkel statt reiner Reifenphysik
- Im Drift bestimmen Gas und Lenkung einen Zielwinkel zwischen Fahrtrichtung und Karosserie. Die Hilfe dreht das Auto
  dorthin und stellt die Vorderräder in Fahrtrichtung. Die Bahn folgt weiterhin aus den Reifenkräften.
- Grund: Ein Drift nur aus Reifenkräften ist instabil und verlangt ständiges, feines Gegenlenken. Mit Tastatur ist das
  nicht zu halten.
- Preis: Die Drehung im Drift ist nicht physikalisch. Mit `driftAssist` 0 bleibt die reine Reifenphysik übrig.
- Quer oder rückwärts rutschend greift die Hilfe nicht ein.

### Fahrer-KI: Ideallinie vorab, Lenken über die Seitenkraft
- **Linie:** Beim Laden entsteht der Weg mit der geringsten Krümmung zwischen den Fahrbahnrändern, dazu rückwärts vom
  Ziel aus das Tempo, das Grip, Bremsen, Gefälle, Querneigung und Kuppen zulassen. Das kostet einmal rund 0,1 s.
  Während der Fahrt braucht der Fahrer dadurch nur 0,2 µs pro Schritt.
- **Gleiche Regeln:** Er steuert nur über `VehicleInput` und liest dieselben Fahrwerte, die auch das Auto benutzt.
  Ändert sich das Auto, muss die Linie neu berechnet werden.
- **Lenken:** Er zielt auf einen Punkt der Linie voraus, bestimmt die nötige Seitenkraft und stellt die Vorderräder
  passend zur Bewegung statt zur Karosserie. So hält er auch ein rutschendes Auto auf Kurs.
- **Drift:** Enge Kurven ab einem einstellbaren Winkel markiert die Linie. Dort leitet er mit der Handbremse ein, hält
  das Tempo mit dem Gas und die Linie mit der Lenkung. Wie viel Gas er gibt, folgt aus Grip und Schub des Autos, sonst
  schiebt ein getunter Motor es aus den Haarnadeln.
- **Taktik getrennt vom Fahren:** `Opponent` entscheidet, `Driver` fährt. Dazwischen steht nur ein Auftrag aus
  seitlichem Versatz, Höchsttempo und einem Faktor für das geplante Tempo. Blocken, Drängen, Überholen und Fehler sind
  so dieselbe Fahrweise mit anderen Zahlen. Vor engen Kurven geht der Versatz auf null zurück, weil die Linie dort
  knapp ist.
- **Fehler** entstehen aus einer festen Zufallsfolge, damit gleiche Eingaben das gleiche Ergebnis liefern.
- **Grenze:** Der Gegner im Duell kennt genau einen Rivalen. In der Stadt fährt deshalb ein `RouteDriver`, siehe unten.
- **Gemessen** im Canyon mit zwei Autos samt Taktik (Release): im Schnitt 30 µs pro Schritt, höchstens 0,25 ms. Nur in
  der ersten Fahrt nach dem Start übersetzt .NET noch Code: Einzelne Schritte dauern dann einmalig bis zu 5 ms, der
  allererste bis zu 14 ms.

### Wege durch die Stadt: Tabelle und rollende Linie
- **Wegenetz:** Jede Straße hat zwei Wege, einen je Richtung. Die Straße durch den Canyon gehört dazu und
  ist an beiden Enden angeschlossen. Der Verkehr meidet sie, die Rückstraße nicht. Beim Laden entsteht für jedes
  Paar von Wegen der kürzeste Weg. Danach ist „wohin an der nächsten Kreuzung?“ ein Zugriff auf eine Tabelle von
  rund 400 kB. Eine Suche während der Fahrt entfällt, und jeder Verfolger kann sein Ziel ständig wechseln.
- **Welche Straße?** Höhe zählt bei der Suche dreifach. Sonst wäre ein Auto am Rand einer breiten Brücke näher an der
  Straße darunter als an der Mitte der eigenen. Orte ohne Höhe, also Klicks auf die Karte und Tore aus der Datei,
  suchen dagegen nur von oben.
- **Rollende Linie:** `RouteLine` hängt vorne Punkte an und verwirft sie hinten. Wohin es weitergeht, entscheidet ein
  `IWayChooser`: für den Verkehr der Zufall, für die Polizei ihr Ziel. Die Linie reicht immer weiter als der Bremsweg.
- **Gleicher Fahrer:** `RouteDriver` benutzt denselben `Driver` und dieselbe Tempoplanung wie das Duell. Spur,
  Kurvenschneiden und genutzter Grip stehen in einem `RouteStyle`.
- **Ausweichen:** Jedes Auto im Weg sperrt einen Streifen quer zur Linie. Der Fahrer nimmt den nächsten freien Versatz
  innerhalb der Fahrbahn. Reichen Platz oder Zeit nicht, bremst er so, dass er dahinter zum Stehen kommt. Autos, denen
  der Stil nur folgen soll, bestimmen allein das Tempo.
- **Kurvenschneiden:** Wie weit die Linie eine Ecke schneiden darf, folgt aus Straßenbreite und Winkel. Mit einem
  festen Wert fuhr das innere Rad an engen Ecken über den Bordstein, und das Auto sprang aus der Kurve (14 von 160
  Testfahrten, jetzt 0).
- **Zurücksetzen:** Wer feststeckt, wartet mit dem Rangieren, bis hinter und vor ihm frei ist. Von hinten kommende
  Autos zählen 1,5 s vorher. Nach 8 s rangiert er trotzdem, sonst wartet ein Stau ewig auf sich selbst. In 16 Läufen
  zu je 5 Minuten prallten so 2 statt 4 Mal Autos aufeinander.
- **Grenzen:** Fahrer kennen nur andere Autos, keine losen Teile. Gewendet wird nur am Ende einer Straße oder für ein
  Ziel, das in der anderen Richtung viel näher ist. Höfe und Durchgänge gehören nicht zum Netz.

### Verkehr: wenige Autos, immer in der Nähe
- **Wiederverwendet:** Die 14 Autos entstehen beim Laden. Wer weit weg ist oder feststeckt, verschwindet und taucht in
  einer anderen Straße wieder auf. Inaktive Autos kosten weder Physik noch Zeichnen.
- **Nie im Blick:** Ein Strahl vom Spieler zum Auto entscheidet, ob es verdeckt ist. Die Blickrichtung zählt nicht, weil
  man sich jederzeit umsehen kann. Lange Strahlen suchen in Stücken von 16 m, sonst kostete einer über 4 ms.
- **Kreuzungen:** Immer nur ein Zivilist überquert eine Kreuzung, Vorfahrt entfällt. Ohne diese Regel gab es
  in 8 Läufen zu je 5 Minuten 10 statt 5 Rempler. Preis: Der Verkehr ist im Schnitt 3 bis 4 km/h langsamer.
- **Aufprall:** Wer hart getroffen wird, bremst, steht einige Sekunden und fährt dann weiter.
- **Risiko:** `RiskyDriving` lädt den Boost im Gegenverkehr und beim knappen Vorbeifahren. Eine Berührung zählt nicht.
- **Grenzen:** Die Lampen des Verkehrs leuchten nur selbst und werfen kein Licht, weil jede bewegte Lampe in jedem
  Pixel Zeit kostet. Zu hören ist nur der Motor. In den 6 m engen Gassen kommen leichte Rempler vor.
- **Gemessen** in der Stadt mit 14 Autos und schnell fahrendem Spieler (Release, Ryzen 7 3700X): im Schnitt 0,48 ms pro
  Schritt, 99,9 % unter 0,74 ms, höchstens 1,0 ms. Jedes Auto kostet etwa 0,03 ms.

### Polizei: Regeln getrennt vom Fahren
- **Regeln:** `Pursuit` entscheidet allein aus Sichtkontakt, Abstand und Tempo über Beginn, Suche, gefasst und
  entkommen. So lassen sich die Regeln ohne Welt testen.
- **Rammen** heißt, dass der Spieler sich vor dem Stoß auf das andere Auto zubewegt hat. Wer steht und angefahren
  wird, bekommt keine Verfolgung.
- **Streife:** fährt wie ein Zivilist und beachtet die Kreuzungen. Erst eine Verfolgung wechselt den Fahrer.
- **Sicht:** nach vorne bis 150 m, wenn nichts dazwischen steht, ganz nah auch nach hinten. Geprüft wird alle 0,1 s.
  Hören und festnehmen kann die Polizei nur auf derselben Ebene: Unter einer Brücke ist man vor dem Wagen darauf sicher,
  bis er außen herum gefahren ist.
- **Jagd:** über das Straßennetz zum zuletzt bekannten Ort, ab 35 m mit Sichtkontakt direkt auf den Spieler zu. Ist der
  Ort erreicht und leer, sucht der Wagen in zufälligen Straßen weiter.
- **Heat:** `Heat` steigt alle 40 s um eine Stufe, aber nur, solange die Polizei weiß, wo der Spieler ist. Verstecken
  zählt nicht. Die Stufen 1 bis 4 bringen 1, 3, 4 und 5 Wagen. Ab Stufe 2 rammen sie.
- **Mehrere Wagen:** `PoliceForce` hält alle Wagen von Anfang an bereit. Verstärkung erscheint außer Sicht und nur bei
  Sichtkontakt, damit bei der Suche niemand zufällig neben dem Spieler auftaucht. Der nächste Wagen fährt hinter dem
  Spieler, zwei neben ihm, der Rest wartet dahinter. Gefasst und entkommen gelten für den nächsten Wagen.
- **Folgen:** Ein Wrack erhöht den Heat um eine halbe Stufe, rollt aus und bleibt als Hindernis liegen, bis es außer
  Sicht und 120 m entfernt ist. Erst dann wird sein Platz für neue Wagen frei. Abgefallene Teile nutzen denselben
  begrenzten Vorrat wie die Trümmer der Leitplanken.
- **Straßensperren:** ab Heat 3, höchstens eine zugleich, nur auf Straßen des Viertels. `RoadBlock` fährt in Gedanken
  einen zufälligen Weg vor dem Spieler ab und sperrt dort außer Sicht. Bis 10,5 m Breite steht ein Wagen quer, darüber
  zwei. Es bleiben immer mindestens 2,7 m frei, die nur leichte Absperrungen füllen. Eine kostet kaum Tempo.
- **Absperrungen** sind Straßenobjekte wie Schilder und Lampen, die von Anfang an existieren, aber erst an einer Sperre
  stehen. Umfallen, Funken und Klang kommen deshalb ohne eigenen Code. Der Verkehr sieht sie nicht und fährt hindurch.
- **Sperrwagen** sind keine Verfolger: Sie zählen nicht für gefasst und entkommen, lassen sich aber zerstören. Eine
  Sperre verschwindet nach 30 s oder mit dem Ende der Verfolgung, aber nur außer Sicht.
- **Nagelbänder:** ab Heat 4 an Sperren, wo neben einer nagelfreien Spur von 2,75 m noch mindestens 0,8 m bleiben, also
  auf Straßen ab etwa 6,9 m. Das Band liegt im scheinbar offenen Teil, die Absperrungen stehen auf der sicheren Spur.
- **Platte Reifen** haben weniger Haftung und mehr Rollwiderstand (`Vehicle.TireGrip`, `TireResistance`), bis die
  Verfolgung endet. Nur der Spieler fährt sich Reifen platt. Ohne Schaden rechnet das Fahrmodell unverändert.
- **SUVs:** ab Heat 4 kommen neue Wagen zuerst als einer von zwei SUVs. Sie haben 1,7-fache Masse und passend härtere
  Federn, sonst dieselben Fahrwerte und dieselbe Größe im Physikmodell.
- **Einkesseln:** ab Heat 4 überholt ein Wagen den Spieler auf der Seite mit mehr Straße und bremst ihn von vorne aus.
  Er behält den Auftrag, solange er den Spieler sieht. In Testfahrten fuhr in 26 % der Zeit ein Wagen vor dem Spieler,
  ohne den Auftrag in 0 %. Steht der Spieler, fährt auch dieser Wagen auf ihn zu, statt den anderen im Weg zu sein.
- **Verstecke:** `HidingPlace` ist ein Schuppen mit offener Front. Wer darin steht und nicht mehr gesehen wird,
  entkommt, egal wie nah die Polizei ist. Näher als 20 m hört sie ihn trotzdem.
- **Entkommen** dauert ohne Versteck 20, 35, 50 oder 65 s bei Heat 1 bis 4, im Versteck ein Viertel davon
  (`escapeTime`, `escapeTimePerHeatLevel`, `hidingFactor`). Wer gesehen wird, beginnt von vorn. Wer einem Wagen nur
  ungesehen zu nahe kommt, hält den Fortschritt an. Sonst ginge eine lange Suche kaum je zu Ende.
- **Pursuit Breaker:** Ein Gestell mit Rohren neben der Straße, zusammengesetzt aus Straßenobjekten. Rammt ein Auto eine
  Stütze, lässt `PursuitBreakers` alle Teile fallen. 4 s lang ist jeder Streifenwagen im Umkreis von 13 m ein Wrack.
  Das legt die Regel fest, nicht der Aufprall der Rohre: So ist das Ergebnis verlässlich. Den Spieler treffen die Rohre
  nur als lose Teile. Ein Gestell steht wieder, sobald der Spieler weit genug weg ist.
- **Orte** beider stehen in `prototype-places.json` und auf der Karte als „V“ und „!“. Ein zerstörtes Gestell ist grau.
- **Funk:** `RadioSynthesizer` kündigt jede Sperre mit zwei Pieptönen und unverständlicher Stimme an, dazu ein Text.
- **Lichter:** Nur die zwei nächsten Wagen mit Blaulicht haben echte Lichter, auf Low und Medium nur der nächste, denn
  jedes kostet in jedem Pixel Zeit. Die anderen leuchten nur selbst.
- **Duelle:** Während eines Duells ist die Polizei außer Dienst, während einer Verfolgung beginnt kein Duell.
- **Blaulicht:** zwei eigene Formen, die wie Scheinwerfer glühen, dazu ein echtes Licht. Der Shader bleibt gleich.
- **Vorläufig:** alle Werte in `Data/police.json`, Klang der Sirene, Form und Farbe des Streifenwagens. Eine Streife
  bemerkt einen Raser in 12 Testfahrten nach 10 bis 270 s.
- **Grenze:** Ein Verfolger, der auf einer Gehwegkante aufsitzt, fällt für diese Verfolgung aus. Danach verschwindet er,
  sobald ihn niemand sieht.
- **Gemessen** in der Stadt mit 14 Autos und Verfolgung bis Heat 3 (Release, Ryzen 7 3700X, 1 Fahrt): im Schnitt
  0,53 ms pro Schritt, 99,9 % unter 0,93 ms, einzelne Schritte bis 2,1 ms. Im Spiel bei Heat 4 mit
  Sperren, SUV und Einkesseln im Schnitt 0,74 ms, 99,9 % unter 1,3 ms, einzelne Schritte bis 1,9 ms (4800 Schritte).
- **Debug-Build:** Unoptimiert brauchte die Simulation bei Heat 4 etwa 4,7 ms pro Schritt, zu viel für Echtzeit: Das
  Spiel lief in Zeitlupe mit unter 10 FPS. `RacingGame.Simulation` ist deshalb auch im Debug-Build optimiert und
  braucht dort 0,8 ms. **Preis:** Der Debugger zeigt in diesem Projekt nicht alle lokalen Variablen und springt beim
  Durchgehen. Wer das braucht, schaltet `Optimize` im Projekt vorübergehend ab.

### Crash und Schaden
- **Auslöser:** `PlayerCrash` addiert, wie stark Berührungen das Tempo in etwa 0,08 s ändern. Ab `crashKmh` ist es ein
  Crash. Senkrechte Stöße zählen halb, denn dafür gibt es die Federung. Streifen an einer Wand reicht nie. Wer 2 s auf
  dem Dach liegt, hat ebenfalls einen Crash.
- **Wer rammt, hält mehr aus:** Trifft die eigene Front Seite oder Heck eines anderen Autos, gilt das Doppelte
  (`attackerStrength`). Sonst wäre jeder Stoß gegen ein Zivilauto ein eigener Crash.
- **Ablauf:** Der Spieler verliert die Kontrolle, das Auto hebt leicht ab und überschlägt sich nach den Regeln der
  Physik. Zeitlupe und `ActionCamera` sind reine Darstellung. Nach 1,9 s Spielzeit fährt das Auto mit 45 km/h auf dem
  nächsten freien Platz seiner Spur weiter. Wer die Taste zum Zurücksetzen drückt, kürzt das ab, der Schaden bleibt.
- **Schaden** ändert das Fahrverhalten nicht. Er steigt je Crash um einen festen und einen vom Aufprall abhängigen Teil.
  Etwa fünf harte Crashs ergeben einen Totalschaden. Er wird nicht gespeichert, denn das Spiel beginnt in der Werkstatt.
- **Totalschaden:** Rennen, Duell und Beute der Nacht sind verloren, die Verfolgung endet, und das Auto steht repariert
  in der Werkstatt. Ohne Werkstatt, also auf dem Prototyp, beginnt es am Startplatz.
- **Takedowns:** `RivalDamage` zählt bei Streifenwagen und Gegnern im Straßenrennen jede Änderung des Tempos ab 10 km/h
  zusammen, bei 100 km/h ist das Auto ein Wrack. Ein einzelner Treffer mit 45 km/h reicht ebenfalls, ebenso eine Landung
  auf dem Dach oder 1,6 s Schieben an einer Wand. Alle Werte stehen in `Data/rivals.json`.
- **Schuld:** Es zählt nur, was bis 3 s nach einer Berührung mit dem Spieler geschieht, auch über ein Zivilauto, das er
  angeschoben hat. Sonst zerlegen sich die anderen ohne sein Zutun. Wer 2 s auf dem Dach liegt, ist immer ein Wrack.
- **Art:** Die Richtung der Berührung entscheidet zwischen T-Bone, Heck und Vertical, eine Wand macht daraus Grinding.
  Besondere Arten bringen mehr Respekt. Jeder Takedown füllt den Boost.
- **Im Rennen** steht der Gegner 4 s und fährt dann an einem freien Platz weiter. Mara im Canyon ist ausgenommen.
- **Kamera:** `TakedownShot` fliegt aus der Sicht des Spielers zum Opfer, sieht ihm beim Überschlagen zu und fliegt
  zurück, höchstens einmal alle 5 s. Der Flug zeigt, wessen Crash das ist. Steht ein Haus dazwischen, springt sie. Der
  eigene Crash behält eine eigene Kamera, die sofort umschneidet, und rote statt gelber Schrift.
- **Autopilot:** Solange die Kamera weg ist, 2,4 s oder etwa 1 s Spielzeit, fährt `Autopilot` das Auto mit dem Tempo des
  Aufpralls weiter: im Rennen auf der Strecke, sonst geradeaus. Er weicht anderen aus und verhindert jeden Crash. Wer
  zu schnell für eine Kurve ankommt, rutscht auch mit ihm auf den Gehweg.
- **Kein eigener Crash beim Angriff:** Wer mit der Front Seite oder Heck eines Streifenwagens oder Gegners trifft,
  crasht nicht. Dafür schleudert der Takedown das Opfer sichtbar hoch und zur Seite. Das ist ein gesetzter Stoß, keine
  Physik des Aufpralls.
- **Front auf Front** ab 10 km/h Stoß ist kein Takedown: Beide Autos nehmen Schaden, aber es gibt weder Boost noch
  Belohnung, auch nicht für Folgetreffer in den nächsten 3 s. Der Spieler crasht dabei schon ab `crashKmh`.
- **Beulen:** `BodyDamage` merkt sich je Auto bis zu vier Einschläge mit Ort, Richtung und Tiefe. Der Vertex-Shader
  drückt das Blech dort ein und faltet es, `CarGlass.hlsl` lässt nahe Scheiben reißen und Scherben herausfallen. Das
  gilt für alle Autos, auch für den Zivilverkehr, und braucht keine zusätzlichen Modelle. Kosten in der Stadt: unter
  0,05 ms (Release, RTX 2070). Die Simulation weiß davon nichts, ihre Quader bleiben gleich. Nur der Spieler behält
  Beulen beim Zurücksetzen, bis die Werkstatt repariert.
- **Räder:** Neben einer Beule steht das Rad schief und eiert (`BentWheels`). Ein Wrack verliert das Rad, das dem
  Aufprall am nächsten ist, als losen Körper. Beides ist nur Bild, die Federung rechnet weiter mit vier geraden Rädern.
- **Neu gesetzt statt gefahren** erkennt `PlayerCrash` selbst am Sprung der Position. So kann keine Stelle vergessen, ihn
  zu benachrichtigen.

### Geld, Zonen und Spielstand
- **Regeln:** `Career` ist der Fortschritt: Respekt, Geld, gewonnene Rennen und die Zonen, die daraus folgen. `Loot` ist
  ein Betrag, den man nachts sammelt, verliert oder sichert. `Night` übersetzt, was im Viertel passiert, in diese
  Regeln. `Hideout` ist die Werkstatt, in der alles gesichert wird.
- **Respekt:** Flucht 100 je Heat-Stufe, zerstörter Streifenwagen 50, knapp vorbei 5, gewonnenes Rennen 300.
  Gegenverkehr bringt nur Boost, sonst wäre stures Fahren auf der falschen Seite der einfachste Weg.
- **Geld:** 2 $ je Punkt Respekt, dazu das Preisgeld der Rennen von 500 bis 2200 $. Wer ein Rennen erneut gewinnt,
  bekommt die Hälfte. Gesicherter Respekt erhöht Preisgelder, bei 10000 auf das Doppelte. Dafür braucht man ihn, seit
  er Mara nicht mehr freischaltet.
- **Zonen:** Eine Zone gehört dem, der alle ihre Rennen gewonnen hat. Ein Sieg ist sofort gespeichert und geht nie
  verloren, das Preisgeld dagegen gehört bis zum Unterschlupf zur Beute der Nacht. Wer Mara besiegt hat, besitzt alles.
- **Alle Beträge sind vorläufig** und stehen in `Data/progress.json`, die Preisgelder bei den Rennen.
- **Start:** Das Spiel beginnt in der Werkstatt, `--canyon` startet oben im Canyon.
- **Spielstand:** `%LOCALAPPDATA%\Nightshift\save.json`, außerhalb des Repositorys. Er enthält gesicherten Respekt
  und gesichertes Geld, gewonnene Rennen, alle Teile, das Aussehen und den Sieg gegen Mara. Ältere Dateien laden weiter.
  Wer das Spiel beendet, verliert die Beute der Nacht. Geschrieben wird beim Sichern, nach jedem Kauf und nach einem Sieg.
  Das sind neben dem Laden und dem Start eines Rennens die einzigen Stellen im Spiel, die Speicher anfordern dürfen.
- **Beschädigte Datei:** Das Spiel startet nicht und nennt die Datei, statt sie stillschweigend zu überschreiben.

### Werkstatt
- **Gebäude:** ein Wahrzeichen am Hafen gegenüber der Neon-Allee, das in der Straßenfront steht. `Workshop` kennt die
  Maße. Wände, Dach und Boden sind einzelne feste Teile, deshalb kann man wirklich hineinfahren. Der Platz ist eben,
  sonst gäbe es am Tor eine Stufe. Boden und Einfahrt liegen auf Höhe des Gehwegs, sonst schlägt die Front beim
  Herausfahren an dessen Kante an.
- **Einfahrt:** Lampen, Pflanzen und Gegenstände vor dem Tor lässt der `TrackEditor` weg.
- **Tor:** `Hideout` öffnet es für jeden, der näher als 42 m kommt. Bei Verfolgung und im Rennen bleibt es zu. Wer mit
  Verfolgern drinnen steht, kann es nicht schließen, sonst wäre die Werkstatt ein sicheres Versteck. Das Tor ist ein
  eigenes Netz in der Physik, das als Ganzes verschwindet.
- **Betreten:** Sobald das Auto ganz drin ist, wird gesichert, und es steht mit der Front zum Tor in der Mitte. Eine
  kurze Blende verdeckt das. So muss man nicht rangieren, und jede Kamerafahrt beginnt gleich.
- **Die Simulation läuft weiter**, das Auto ist nur festgehalten. Dadurch gibt es keinen Ladebildschirm und keinen
  zweiten Zustand der Welt.
- **Kamera:** `WorkshopCamera` hängt an einer leicht schwingenden Feder und nimmt jederzeit ein neues Ziel an. Jedes
  Bauteil hat eine Einstellung. Auf dem Weg weicht sie dem Auto aus, statt hindurchzufliegen. Beim Verlassen schwenkt
  sie hinter das Auto.

### Leistungstuning
- **Bauteile:** Motor, Turbo, Getriebe, Reifen, Bremsen, Fahrwerk und Boost mit je drei Stufen. `Data/tuning.json`
  legt Preise und Wirkung fest, meist als Faktor zum Serienauto. `TuningCatalog.Apply` macht daraus neue
  `VehicleSettings`. Der Rest des Spiels kennt kein Tuning, auch die KI könnte mit solchen Autos fahren.
- **Freischalten:** Jedes Rennen hält eine Stufe seines Bauteils zurück, bis es gewonnen ist. Verfügbar ist also immer
  „drei minus offene Rennen“. Dadurch ist die Reihenfolge der Siege egal, und kein Teil kann sich selbst sperren. Von
  den 21 Stufen sind sechs von Anfang an zu kaufen, 15 gehören zu den 15 Rennen.
- **Kosten:** alles zusammen 32.200 $, die ersten Siege bringen 17.200 $ ohne den Zuschlag für Respekt. Der Rest kommt
  aus Fluchten und Wiederholungen. Vorläufig, bis Schritt 24 die Balance prüft.
- **Anzeige:** `CarPerformance` rechnet die Zeiten mit derselben Kraftkurve aus, mit der das Auto fährt. Ein Test fährt
  jede Stufe und vergleicht. Die Vorschau aller Teile entsteht beim Kauf, damit das Menü keinen Speicher anfordert.
- **Wirkung laut Test:**

  | Alle Teile auf Stufe | 0–100 km/h | 100–200 km/h | Höchsttempo | Bremsweg |
  |---|---|---|---|---|
  | Serie | 4,0 s | 6,4 s | 250 km/h | 33 m |
  | 1 | 3,3 s | 4,5 s | 258 km/h | 31 m |
  | 2 | 2,9 s | 3,4 s | 267 km/h | 29 m |
  | 3 | 2,4 s | 2,6 s | 278 km/h | 27 m |

- **Menü:** Der Anfang führt zu Leistung, Lack und Optik.
  `WorkshopVisit` verbindet Menü, Kamera, Klang und Kauf. Eine Auswahl genügt für alles: Kamera, Vorschau und
  Preis folgen ihr. Nach dem Kauf probiert der Fahrer das Teil im Stand aus, neue Reifen qualmen. Beim Einfahren zählt
  eine Taste erst, wenn einmal alle losgelassen waren, sonst würde die Handbremse etwas kaufen.
- **Nur der Spieler** fährt ein getuntes Auto. Gegner, Verkehr und Polizei bleiben beim Serienauto.

### Optik
- **Regeln:** `CarStyling` trennt, was zu sehen ist, von dem, was bezahlt ist. Alles steht sofort am Auto, wer die Seite
  ohne Kauf verlässt, bekommt den alten Stand zurück. Gekaufte Teile bleiben im Besitz und lassen sich kostenlos
  tauschen. Preise stehen in `Data/styles.json`, alle Teile zusammen kosten 13.200 $, ein neuer Lack 300 $. Vorläufig.
- **Lack:** Farbton, Sättigung und Helligkeit sind frei. Matter Lack ist derselbe Lack fast ohne Klarlack, dafür hat
  `CarInstance` einen Wert für den Glanz.
- **Teile:** Felgen, Spoiler und Hauben sind eigene Formen, die beim Laden entstehen und mit Lage und Farbe der
  Karosserie gezeichnet werden. So kostet ein Wechsel nichts, und nicht jede Kombination braucht eine eigene Form.
- **Haube:** Sie besteht aus genau den Flächen, die der Karosserie des Spielers fehlen. Ein Test vergleicht beide
  zusammen mit dem ganzen Auto. Bei Motor und Turbo klappt sie auf. Der Motor darunter zeigt, ob er getunt ist, und
  wird nur bei offener Haube gezeichnet. Alle anderen Autos haben weiter eine Form aus einem Stück.
- **Neon:** zwei leuchtende Leisten und ein Scheinwerfer nach unten. Er zählt zu den Lichtern der Szene und kostet
  nur Zeit, wenn er eingebaut ist.

### Rennen in der Stadt
- **Daten:** `Data/street-race-events.json` enthält alle Rennen mit Typ, Zone, Toren, Runden, Gegnern und Zeit.
  `Data/street-races.json` legt fest, was für alle gilt. Ein neues Rennen braucht keinen Code.
- **Strecke:** Jedes Tor liegt auf der nächsten Straße, dazwischen ist der Weg frei. Abkürzungen sind also erlaubt. Ein
  Rundkurs wiederholt seine Tore für jede Runde, deshalb kennt der Rest des Spiels keinen Unterschied zum Sprint.
- **Auswahl:** 15 Strecken, gesucht mit einem Programm, das im Straßennetz viele Wege vergleicht: viel Kurve, wenig
  scharfe Ecken, breite Straßen, möglichst in der eigenen Zone.
- **Regeln:** `StreetRace` kennt nur Tore, Reihenfolge, Zeit und Punkte. `StreetRaces` bietet die Rennen an und stellt
  die Autos auf, `StreetRacer` fährt einen Gegner.
- **Start:** Vor dem Countdown fährt die Kamera 1,3 s je Auto dicht an allen vorbei und endet genau dort, wo die normale
  Kamera steht. Ein Knopf überspringt das, eine Wiederholung beginnt mit dem Countdown. In ihm lässt der Spieler die
  Reifen selbst durchdrehen.
- **Burnout** ist eine eigene Eingabe des Autos, wie eine Linienbremse: Es steht fest, das Gas dreht nur die
  Hinterräder. Qualm, Spuren, Klang und Fehlzündungen folgen daraus von selbst. Das Fahren ändert sich nicht, ein Test
  vergleicht den Start mit und ohne. Stehende Reifen erzeugen nur gut ein Viertel der Wolken,
  weil jede im Bild Zeit kostet.
- **Gegner** haben drei eigene Autos und denselben `RouteDriver` wie Verkehr und Polizei. Ihre Stufe von 1 bis 3 steht
  am Start und ändert sich nie. Wer vorne liegt, nimmt bis zu 35 % Tempo heraus. Nach dem Rennen verschwinden sie außer
  Sicht.
- **Umwege und Staus:** Verfehlt ein Gegner ein Tor, wendet er. Steckt er 10 s fest und der Spieler sieht ihn nicht,
  geht es hinter dem Stau weiter.
- **Drift:** Punkte für Winkel mal Tempo. Kurz aufeinander folgende Drifts sind eine Serie, je länger, desto höher ihr
  Faktor bis 5. Sie zählt erst, wenn sie zu Ende ist. Eine Berührung kostet die Punkte der Serie. Ein Zeitlimit
  verhindert, dass man auf der Stelle Punkte sammelt.
- **Polizei** bleibt im Dienst, anders als im Duell. Wer gefasst wird, verliert das Rennen. Während einer Verfolgung
  beginnt keines.
- **Passt eine Strecke nicht mehr** zu den bearbeiteten Straßen, fehlt nur dieses Rennen, und das Spiel meldet den
  Grund. Sonst ließe sich der Fehler im Editor nicht mehr beheben.
- **Licht:** Nur die zwei nächsten Gegner werfen Licht auf die Straße, mit niedriger Qualität einer.
- **Vorläufig:** Zeiten, Zielpunkte, Tempo der Gegner und Preisgelder. Ein Test lässt einen simulierten Fahrer mit Stufe
  2 jedes Rennen außer den Drifts gewinnen, das findet grobe Fehler. Den Zeitlimits von „Neonfieber“ und
  „Nachtkurier“ fehlten so einige Sekunden.

### Mara
- **Zwei Teile:** zuerst ein Rennen durch mehrere Zonen, danach das Duell im Canyon. Der erste Sieg bleibt gespeichert,
  eine Niederlage im Canyon kostet ihn nicht. Wer sie schon besiegt hat, trifft sie gleich am Canyon.
- **Ablauf:** `Boss` legt fest, wo Mara wartet, wann sie annimmt und verliert. Strecke und Regeln des Duells kommen
  unverändert von `Race` und `Duel`. Es beginnt nach einer kurzen Blende oben.
- **Ihr Rennen** ist ein Eintrag ohne `zone` und `unlocks` in `Data/street-race-events.json`, sonst ein Rennen wie alle
  anderen. Es gibt Mara nur einmal: `StreetRaces` leiht sich ihr Auto als einzigen Gegner. Danach fährt sie außer Sicht
  und wartet am Fuß des Canyons. Vorher steht sie neben dem Start des Rennens auf dem Gehweg.
- **Auftritt:** `BossEntrance` führt ihr Auto nach einem festen Plan: anfahren, querstellen, Burnout mit Fehlzündungen.
  Ort und Drehung werden vorgegeben, nur die Federung bleibt frei. Aus dem Fahrmodell käme sie jedes Mal woanders zum
  Stehen, und die Kamera (`BossEntranceCamera`) träfe sie nicht. Qualm, Spuren und Knallen folgen von selbst. Der
  Auftritt kommt einmal pro Spielstart und lässt sich überspringen.
- **Freischalten (vorläufig):** fünf der sieben Zonen, `maraUnlockZones` in `Data/progress.json`.
- **Fahrwerte:** eine bessere Fahrerin (`Data/mara.json`) in einem fest getunten Auto, Stufe 2 bei allen Teilen
  (`Data/mara-car.json`). In simulierten Duellen ohne Boost hängt sie das Serienauto nach 100 s ab. Mit Stufe 1 verliert
  der Spieler die erste Runde nach Punkten, mit gleichen Teilen entscheidet das Können.
- **Keine Zufallsfehler:** Simulierte Duelle zeigten, dass fast jeder Fahrfehler unter Druck im Abgrund endet und den
  Sieg verschenkt. Mit 95 % genutztem Grip schlägt sie bei gleichen Teilen einen simulierten Fahrer mit 94 % und
  verliert gegen einen mit 98 %.
- **Sieg:** steht im Spielstand und macht das Viertel zu dem des Spielers. Bisher zeigt das nur die Anzeige. Eine
  Revanche ist jederzeit möglich.
- **`--canyon`** bleibt die freie Übungsfahrt aus Meilenstein 2, mit dem bisherigen Gegner und ohne Mara.

### Duell: Regeln getrennt vom Ablauf
- `Duel` kennt nur die Regeln. Es bekommt pro Schritt Abstand, Ziel und Abstürze und braucht weder Autos noch Straße,
  deshalb lässt sich jede Regel einzeln testen. `Race` stellt die Autos auf, misst die Lage und sperrt die Eingabe.
- **Abstand** ist der Weg entlang der Strecke ohne die Autolängen, nicht die Luftlinie. In Serpentinen läge der Gegner
  sonst scheinbar nah, obwohl er eine Kehre voraus ist.

### Anzeigen: eine Zeichenfläche für alle
- **`HudCanvas`** kennt Schrift, Farben und Formen, jede Anzeige zeichnet nur darüber. Der Stil lässt sich so an einer
  Stelle ändern. Gezeichnet wird mit Dear ImGui direkt ins Bild, das Paket ist ohnehin dabei.
- **Einheiten:** Das Bild ist immer 1080 Einheiten hoch. Alles bedeckt in jedem Fenster denselben Teil des Bilds.
- **Schrift:** in vier Größen für die Höhe des Bildschirms gerastert, andere Größen werden daraus verkleinert. So bleibt
  sie in 4K scharf, ohne dass eine Änderung der Fenstergröße die Schrift neu erzeugt.
- **Stil:** dunkles Glas mit schräger Leuchtkante, Kursive, Chrom und Neon. `HudMessage` lässt Meldungen einrasten und
  ausblenden, jede Anzeige sagt nur, was gerade gilt.
- **Karten:** `MapImage` vereinfacht die Straßen beim Laden zu Linien, `MapPainter` zeichnet sie samt Route und Orten.
  Die Linien werden am runden Rand abgeschnitten, denn Dear ImGui kann nur Rechtecke abschneiden.
- **Ebenen auf der Karte:** Tunnel liegen blass unter allen anderen Straßen, Brücken mit breiter dunkler Kante darüber.
  So sieht eine Brücke nicht wie eine Kreuzung aus. Die Route liegt immer obenauf, damit man sie nie verliert.
- **Route:** `MapRoute` folgt denselben kürzesten Wegen, die auch Gegner und Polizei nutzen. `RouteGuide` sucht sie im
  Rennen mehrmals pro Sekunde neu, sie beginnt also immer beim Spieler.
- **Große Karte:** Sie hält die Simulation an und ersetzt die übrigen Anzeigen. Straßennamen stehen entlang ihrer
  Straße. Überdeckt einer einen anderen oder steht er schon in der Nähe, entfällt er.
- **Menüs:** `MenuList` zeichnet und bedient die Zeilen jedes Menüs, `MenuControls` liest dafür Controller, Tastatur
  und Maus. `PauseScreens` entscheidet, was offen ist. Solange steht die Simulation, und alle Geräusche schweigen.
- **Einstellungen des Spielers** liegen neben dem Spielstand in `options.json`, nicht im Ordner `Data`: Dort stehen die
  Werte des Spiels, hier die Wahl des Spielers.
- **Kein eigener Renderer für Text:** Schärfere Kanten bei jeder Größe gäbe es mit Distanzfeldern. Das lohnt sich erst,
  wenn Text in der Spielwelt dazukommt.

### Einstellungen: JSON im Ordner `Data`
- Jeder Wert trägt an seiner Definition den gültigen Bereich und die Einheit. Daraus entstehen der Schieberegler im
  Tuning-Fenster und die Prüfung beim Laden. Alle erlaubten Kombinationen müssen stabil fahren, das prüft ein Test mit
  zufälligen Werten.
- Fehlende, unbekannte und ungültige Werte sind Fehler mit Dateinamen, statt still zu Standardwerten zu werden.
- Beim Entwickeln liest und schreibt das Spiel den Ordner im Repo, damit gute Werte committet werden können. Ein
  installiertes Spiel nutzt die Kopie neben dem Programm.
- Die Tests verwenden dieselben Dateien. Macht eine Abstimmung das Auto unfahrbar, schlagen sie an.

## Ablauf eines Frames
1. Eingabe lesen und in `VehicleInput` übersetzen
2. Simulation in festen Schritten nachholen, mit Obergrenze pro Frame
3. Zustand interpolieren, Kamera berechnen, Renderdaten sammeln
4. Zeichnen: Welt, dann ImGui

## Später zu klären
| Frage | Spätestens |
|---|---|
| Kachelgröße und Streaming | Meilenstein 5 |
| Verfolger bremsen für einen stehenden Spieler erst ab 35 m und rammen ihn auf schnellen Straßen ungebremst | offen |
