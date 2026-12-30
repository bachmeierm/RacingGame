# Meilenstein 3: Vertical Slice

Status: abgeschlossen. Der Fahrer hat den Meilenstein in `main` übernommen. Seine Kritik an Straßennetz, Bebauung und
HUD ist die Grundlage von Meilenstein 4. Auf Medium fehlt Bildrate, siehe Abnahme.

## Ziel
Der Core Loop im Kleinen: Du fährst nachts durch ein Viertel, sammelst Respekt, hängst die Polizei ab und forderst am
Ende Mara im Süd-Canyon heraus. Zugleich ist der Meilenstein ein Testfeld für den Look der Stadt.

## Umfang
- Sound für alles, was es schon gibt, später auch für Verkehr und Polizei
- Automodelle statt Kästen
- das Süd-Viertel, etwa 2 × 2 km, aus mehreren Minivierteln mit unterschiedlichem Stil
- nasser, spiegelnder Asphalt und viele Lichter
- dünner Zivilverkehr im Viertel
- Polizei wie in Carbon und Most Wanted: Heat-Stufen 1 bis 4, Straßensperren, Nagelbänder und Streifenwagen, die man
  zerstören kann
- Respekt, ein Sprint-Rennen und das Boss-Duell gegen Mara

## Nicht enthalten
Weitere Viertel und Canyons, Helikopter, Tuning, Geld, Garage, Schaden, Story, Streaming, Fußgänger, Musik.

## Sound
- **OpenAL Soft über Silk.NET:** passt zu den vorhandenen Paketen. FMOD hätte einen eigenen Editor, ist aber
  geschlossen und nur unter bestimmten Umsatz- und Budgetgrenzen kostenlos. OpenAL Soft steht unter der LGPL und bleibt
  deshalb eine eigene DLL. Die genauen Lizenztexte werden beim Einbau geprüft und festgehalten.
- **Alle Geräusche berechnet das Spiel selbst,** fremde Aufnahmen kommen nicht dazu. Motor aus Drehzahl und Last,
  dazu Reifen, Wind, Boost, Fehlzündung, Aufprall und Sirene.
- **Preis:** Motor und Crash klingen künstlicher als Aufnahmen. Der erste Schritt ist deshalb eine Hörprobe. Überzeugt
  sie den Fahrer nicht, wird diese Entscheidung neu getroffen, bevor der Rest darauf aufbaut.
- Der Ton des Gegners kommt aus seiner Richtung und verändert sich beim Vorbeifahren.

## Automodelle
- **Im Code berechnet** wie Bäume und Leitplanken: einheitlicher Look, lizenzsauber, kein Lader für fremde Formate.
  Preis: weniger Details als bei modellierten Autos.
- **Fünf Formen (Vorschlag):** Spieler, Mara, Streifenwagen, SUV der Polizei, Verkehr. Die Farbe wechselt pro Auto.
- Das Fahrgefühl ändert sich nicht, Kollisionskasten und Räder bleiben, wie sie sind.

## Das Süd-Viertel
- **Lage:** Es schließt im Norden an das Ende der Canyon-Straße an, die dort auf 25 m Höhe ausläuft. Im Westen liegt
  das Meer, im Norden bleibt die ferne Stadt als Kulisse. Zwischen Viertel und Canyon gibt es keinen Ladebildschirm.
- **Entstehung:** wie beim Canyon. Das Straßennetz kommt als berechneter Entwurf, Gebäude füllen die Blöcke nach
  Regeln. Im Editor ändert der Fahrer Straßen, Kreuzungen und einzelne Blöcke.
- **Regeln zum Einstellen:** Größen und Abstände der Gebäude stehen je Stil in `Data/buildings.json`.
- **Straßen:** eine schnelle Allee, normale Straßen und enge Gassen. Jedes Miniviertel hat Abkürzungen und Stellen, an
  denen man vor der Polizei abtauchen kann.
- **Start:** Das Spiel beginnt am Unterschlupf im Viertel, `--canyon` startet oben im Canyon.

### Miniviertel
Wie die Viertel aussehen sollen, ist noch offen. Deshalb entstehen verschiedene Stile nebeneinander, die sich beim
Fahren direkt vergleichen lassen. Vorschlag:

| Miniviertel | Look | Fahrgefühl |
|---|---|---|
| Neon-Allee | hohe Fassaden, Leuchtreklame, viel Farbe | breit, schnell |
| Altstadt | helle Mittelmeerhäuser, warme Laternen | eng, verwinkelt |
| Promenade | Palmen, Hotels, Blick aufs Meer | lange, sanfte Bögen |
| Hafen | Container, Kräne, kaltes Licht | offene Flächen, viele Wege |
| Villenhang | Mauern, Gärten, wenig Licht | bergauf, Kurven, Übergang zum Canyon |

- **Stilprobe auf der ganzen Fläche:** Geplant waren zuerst wenige Blöcke je Stil. Weil Regeln die Blöcke füllen, steht
  schon das ganze Viertel mit allen fünf Stilen. Der Fahrer hat entschieden, dass alle bleiben. Ein Block wechselt
  seinen Stil im Editor mit einem Klick, verworfene Arbeit entsteht dadurch nicht.

## Licht und nasse Straßen
- **Viele Lichter:** Laternen, Läden und Schilder sind echte Lampen. Jeder Pixel rechnet nur mit denen in seiner Nähe.
- **Nasser Asphalt** spiegelt Lichter, Fassaden und Autos. Dafür wird die Stadt gespiegelt ein zweites Mal gezeichnet,
  je nach Grafikstufe verschieden scharf. Die Messung steht in `ARCHITECTURE.md`.
- **Nur im Viertel (Vorschlag):** Der Canyon bleibt trocken, Look und Fahrgefühl dort sind abgenommen. Die Haftung
  ändert sich auf nasser Straße nicht.

## Verkehr
- Wenige Autos auf festen Spuren, nur im Viertel. Sie halten Abstand, biegen ab und werden bei einem Aufprall zu
  normalen Körpern der Physik.
- Gegenverkehr und Beinahe-Unfälle laden damit erstmals den Boost.
- Neue Autos erscheinen nie im Sichtfeld. Ampeln blinken nur gelb **(Vorschlag)**.

## Polizei
Vorbilder sind NFS Carbon und Most Wanted: Die Verfolgung schaukelt sich hoch, und du kannst dich wehren.

- **Auslöser:** Eine Streife fährt durchs Viertel. Sie verfolgt, wenn sie Raserei oder Rammen sieht.
- **Heat-Stufen:** Je länger die Verfolgung dauert und je mehr Streifenwagen du zerstörst, desto höher steigt die
  Stufe. Die Anzeige zeigt sie immer. Meilenstein 3 enthält die Stufen 1 bis 4 aus dem Game Design:

  | Heat | Verhalten |
  |---|---|
  | 1 | ein Verfolger |
  | 2 | mehrere Wagen, rammen |
  | 3 | Straßensperren |
  | 4 | Nagelbänder, SUVs, Einkesseln |

  Stufe 5 mit Helikopter folgt später **(Vorschlag)**.
- **Straßensperren:** quer stehende Streifenwagen und Barrieren auf einer Straße vor dir. Sie sind per Funk angekündigt
  und lassen immer eine Lücke oder eine schwache Stelle zum Durchbrechen.
- **Nagelbänder:** liegen an Sperren. Wer darüberfährt, hat platte Reifen, also weniger Haftung und Tempo. Das Auto
  bleibt fahrbar, die Flucht wird aber schwer. Erst nach der Verfolgung sind die Reifen wieder heil.
- **Streifenwagen zerstören:** Harte Treffer, Rammen in Wände und Abdrängen setzen ihnen zu, bis sie qualmend liegen
  bleiben. Das bringt Respekt und erhöht die Heat-Stufe. Verformung gibt es noch nicht, nur Funken, Qualm, Trümmer und
  dunkle Lichter.
- **Suche:** Reißt der Sichtkontakt ab, suchen die Wagen zuletzt gesehene Orte ab.
- **Gefasst und entkommen:** Startwerte siehe `../../GAME_DESIGN.md`. Sie gelten für den nächsten von allen
  Verfolgern.
- **Gefasst heißt:** Der Respekt dieser Nacht ist weg, das Auto steht wieder am Rand des Viertels.
- **Fair:** Nichts erscheint im Sichtfeld, und die Zahl der Verfolger ist begrenzt.
- **Auch im Canyon:** Eine laufende Verfolgung geht bergauf weiter, Streifenwagen können dabei durch die Leitplanken
  stürzen. Sperren gibt es dort nicht, und Duelle bleiben ungestört.

## Respekt und Mara
- **Respekt** gibt es für gelungene Fluchten, zerstörte Streifenwagen und das Sprint-Rennen, kleinere Mengen für
  riskantes Fahren **(Vorschlag)**.
- **Sichern:** Am Unterschlupf im Viertel wird der Respekt der Nacht dauerhaft, aber nur ohne Verfolger. Wer
  weiterfährt, bekommt mehr, riskiert aber alles. So entsteht der Core Loop aus dem Game Design.
- **Sprint-Rennen:** eine Strecke durch mehrere Miniviertel gegen einen Gegner.
- **Mara:** Genug gesicherter Respekt schaltet ihr Duell im Süd-Canyon frei. Es nutzt Strecke und Regeln aus
  Meilenstein 2, sie fährt aber besser als der bisherige Gegner. Ein Sieg macht das Viertel zu deinem.
- **Start des Duells:** Mara wartet am Fuß des Canyons. Wer sie herausfordert, steht nach einer kurzen Blende oben am
  Start. So hat kein neuer Versuch eine lange Anfahrt.
- **Speichern:** Gesicherter Respekt und der Sieg bleiben nach dem Beenden erhalten.

## Schritte
Jeder Schritt wird einzeln freigegeben, geprüft und committet. Nach jedem Block entscheidet der Fahrer, ob die Richtung
stimmt.

**Block A: Das Duell klingt und sieht nach Autos aus**
1. **Hörprobe:** Audio-Anbindung und der Motor des Spielers
2. **Geräusche:** Reifen, Wind, Boost, Auspuff, Aufprall und der Gegner im Raum
3. **Automodelle** für Spieler und Gegner

**Block B: eine Stadt, durch die man rasen will**

4. **Straßennetz:** Kreuzungen, Kollision und Anschluss an den Canyon
5. **Editor:** Straßennetz und Blöcke bearbeiten
6. **Gebäude und Gehwege** nach Regeln, mit Kollision
7. **Viele Lichter** für Laternen, Fenster und Leuchtreklame
8. **Nasser Asphalt:** Verfahren vergleichen, messen, abstufen
9. **Stilprobe:** wenige Blöcke von jedem Miniviertel, danach Entscheidung über den Look
10. **Das ganze Viertel** mit den gewählten Stilen

**Block C: eine Stadt, die lebt**

11. **Wege durch das Netz** für alle Fahrer der KI, mit Ausweichen
12. **Verkehr,** dazu Gegenverkehr und Beinahe-Unfälle für den Boost

**Block D: eine Polizei, die Druck macht**

13. **Erster Verfolger:** Streife, Verfolgung, Suche, gefasst und entkommen
14. **Heat-Stufen:** mehrere Wagen, die gemeinsam jagen und rammen, dazu die Anzeige
15. **Streifenwagen zerstören**
16. **Straßensperren und Nagelbänder,** SUVs und Einkesseln

**Block E: ein Boss und ein Grund zu fahren**

17. **Respekt,** Unterschlupf, Speichern und Anzeige
18. **Sprint-Rennen**
19. **Mara:** Freischalten, Duell und Übernahme des Viertels
20. **Messungen und Abnahme**

## Risiken
- **Umfang:** Eine Stadt dieser Größe ist mehr Arbeit als der ganze Canyon. Die Stilprobe und das Ende jedes Blocks
  sind Punkte, an denen das Viertel kleiner bleiben kann.
- **Polizei:** Mehrere Wagen, die gemeinsam jagen, ohne sich zu blockieren oder unfair zu wirken, sind schwerer als
  der Gegner im Duell. Deshalb kommt erst ein einzelner Verfolger, dann jede Stufe für sich.
- **Leistung:** Lichter, Spiegelungen und Gebäude kommen zugleich. Ultra braucht im Canyon schon bis zu 11 ms von
  16,7 ms. Deshalb wird in den Schritten 6 bis 8 jedes Mal gemessen.
- **Berechneter Look und Klang:** Autos, Häuser und Geräusche ohne fremde Assets können einfach wirken. Hörprobe,
  Automodelle und Stilprobe kommen deshalb jeweils vor dem, was auf ihnen aufbaut.
- **Speicher:** Ohne Streaming muss alles gleichzeitig geladen sein. Reicht das nicht, zieht das Streaming aus
  Meilenstein 5 vor oder das Viertel wird kleiner.

## Abnahme
Automatisch getestet:
- Jede Kreuzung ist lückenlos befahrbar, kein Auto fällt mit 300 km/h durch Straße oder Gebäude.
- Jeder Ort im Straßennetz ist von jedem anderen aus erreichbar.
- Verkehr und Polizei fahren eine Stunde Spielzeit, ohne dauerhaft stecken zu bleiben. ✔ 25 Verfolgungen, niemand
  steht länger als 40 s. Dieser Test läuft nur auf Wunsch.
- Gefasst, entkommen und jede Heat-Stufe treten genau nach ihren Regeln ein.
- Straßensperren sperren nie den einzigen Weg ohne Lücke, und Polizei erscheint nie im Sichtfeld.
- Gesicherter Respekt übersteht einen Neustart, ungesicherter geht beim Fassen verloren.
- Der Canyon fährt sich unverändert, alle Tests aus Meilenstein 2 bleiben grün.
- Simulation, Rendern und Ton allokieren im Spiel 0 Byte, solange der Editor zu ist.

Gemessen:
- 1440p auf der RTX 2070: 144 FPS auf Low und Medium, mindestens 60 FPS auf High und Ultra, auch in der dichtesten
  Straße mit Verkehr und Polizei. **Auf Medium bei Heat 4 nicht erreicht.** Fahrt durch das Viertel mit 14 Autos und
  dauernder Verfolgung bei Heat 4 (Release, Ryzen 7 3700X, 2560 × 1440, 30 s je Stufe):

  | Stufe | FPS im Mittel | GPU im Mittel | GPU 99 % unter |
  |---|---|---|---|
  | Low | 143 | 6,3 ms | 8,3 ms |
  | Medium | 131 | 7,6 ms | 9,5 ms |
  | High | 102 | 9,8 ms | 11,8 ms |
  | Ultra | 64 | 15,7 ms | 18,3 ms |

  Die teuersten Stellen liegen damit auf Low bei etwa 120 FPS und auf Ultra bei etwa 55. Ohne Verfolgung braucht Medium
  im Mittel 5,4 ms und läuft mit 144 FPS.
- höchstens 1 ms pro Simulationsschritt mit Verkehr und Verfolgung **(Vorschlag)**. Im Mittel ✔: 0,89 ms bei Heat 4,
  99 % unter 1,12 ms, einzelne Schritte bis 2,1 ms (31 686 Schritte)
- keine Meldungen der Vulkan-Validierung ✔ (alle vier Stufen, während einer Verfolgung)

Vom Fahrer beurteilt:
- Man will durch die Stadt fahren, auch ohne Ziel.
- Der Look der gewählten Miniviertel überzeugt, die nassen Straßen glänzen.
- Eine Flucht macht Herzklopfen, und Entkommen fühlt sich verdient an.
- Streifenwagen zu zerstören macht Spaß, Sperren und Nagelbänder sind hart, aber fair.
- Autos klingen und wirken nach Autos.
- Mara ist ein würdiger Boss.

## Offene Fragen
- Bleibt das Fahrzeug von Mara ein normales Auto in anderer Farbe und Form, oder bekommt es eigene Fahrwerte?
  Vorläufig umgesetzt: gleiches Auto, bessere Fahrerin.
- Welche Miniviertel bleiben? Das entscheidet die Stilprobe.
