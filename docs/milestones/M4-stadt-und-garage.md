# Meilenstein 4: Eine Stadt mit Charakter und ein Grund weiterzufahren

Status: gebaut und in `main`, das Urteil des Fahrers steht aus. Alles mit **(Vorschlag)** ist freigegeben und gilt, bis
der Fahrer es ändert. 1440p ist nicht ganz so schnell wie am Ende von Meilenstein 3, siehe Abnahme.

## Ziel
Man findet sich in der Stadt ohne Nachdenken zurecht, erkennt jede Ecke wieder und will ihre Kurven noch einmal fahren.
Wer eine Nacht übersteht, macht mit dem Geld sein Auto schneller und schöner.

Grundlage ist das Urteil des Fahrers nach Meilenstein 3: Alle fünf Miniviertel bleiben. Die Stadt ist aber zu
gleichmäßig, das Netz wirkt wie ein Raster, zwischen den Häusern sind Löcher, es fehlen Dinge am Straßenrand, und das
HUD ist nicht hübsch genug und hat keine Karte.

## Umfang
- Minimap, große Karte mit Zonen, Straßennamen, ein neu gestaltetes HUD und ein Pausemenü
- ein neues Straßennetz mit Kurven und eine zweite Canyon-Straße zurück in die Stadt
- geschlossene Straßenfronten, dazu Chinatown, Universität und Wahrzeichen
- zerstörbare Dinge am Straßenrand und mehr Pflanzen
- schönere Autos
- vier Renntypen mit inszeniertem Start, mit denen man Zonen übernimmt, und Mara in zwei Teilen
- Geld und eine Werkstatt zum Hineinfahren, mit Leistungstuning und Optik

## Nicht enthalten
Weitere Viertel, Canyons und Bosse, Laden in Kacheln, Helikopter, ganze Bodykits und Vinyls, Autokauf, Schaden an der
Karosserie, Story, Fußgänger, Musik.

## Karte und HUD
- **Minimap** unten links: Straßen, Gegner, Polizei, Events, Unterschlupf und Mara. Sie dreht sich mit dem Auto und
  zeigt bei hohem Tempo mehr Umgebung **(Vorschlag)**.
- **Polizei auf der Karte (Vorschlag):** Streifen sind immer zu sehen, Verfolger blinken. Während der Suche zeigt die
  Karte, wo die Polizei dich vermutet. So wird das Abtauchen planbar.
- **Große Karte** mit M oder der View-Taste: ganzes Viertel samt Canyon, verschieben und zoomen, Straßennamen,
  Legende. Das Spiel hält solange an **(Vorschlag)**.
- **Route:** Bei Rennen ist der Weg auf beiden Karten eingezeichnet. Auf der großen Karte lässt sich auch ein eigenes
  Ziel setzen **(Vorschlag)**.
- **Zonen:** Die große Karte färbt jedes Miniviertel nach seinem Besitzer: Mara oder du. Auf der Minimap leuchten die
  Straßen schwach in dieser Farbe **(Vorschlag)**. Wie eine Zone den Besitzer wechselt, steht unter „Zonen und Rennen“.
- **Straßennamen:** Jede Straße hat einen Namen, das HUD zeigt den aktuellen. Eine Straße behält ihren Namen über
  Kreuzungen hinweg. Die Namen sind erfunden, passen zum Miniviertel und lassen sich im Editor ändern.
- **HUD:** eine gemeinsame Gestaltung für Tacho, Boost, Heat, Respekt, Geld, Rennen, Karte und Menüs. Sie ist sauber und
  modern, aber nicht steril, und trägt das Gefühl der Rennspiele der 90er, 2000er und 2010er: runder Tacho mit
  leuchtender Nadel, schräge Kanten, Neon-Akzente, etwas Glas und Metall, kurze und knackige Bewegungen
  **(Vorschlag)**. Der erste Schritt zeigt das am Tacho, bevor der Rest folgt.
- **Schrift:** scharf statt der eingebauten Pixelschrift. Dafür kommt eine freie Schrift dazu, zum Beispiel unter der
  SIL Open Font License **(Vorschlag)**. Der Fahrer urteilt darüber im Spiel.

## Pausemenü
- **Öffnen** mit Esc oder der Menü-Taste. Das Spiel und alle Geräusche halten an.
- **Inhalt (Vorschlag):** Weiter, Karte, Rennen neu starten oder abbrechen, Einstellungen, Beenden. Einstellungen sind
  Grafikstufe, Lautstärke und Vollbild, sie bleiben nach dem Beenden erhalten.
- **Folge:** Rennen und Duell startet am Controller jetzt X, denn die Menü-Taste (Start) öffnet das Menü.
- **Bedienung** vollständig mit Controller, Tastatur und Maus. Karte und Werkstatt nutzen dieselben Menüs.
- **Kein Ausweg:** Wer beendet, verliert die ungesicherte Beute der Nacht, wie bisher. Das Menü warnt davor.

## Straßennetz
- **Befund im alten Netz:** 93 von 129 Straßen waren gerade, 42 von 73 Kreuzungen hatten vier Arme.
- **Gebaut (Schritt 6):** 147 Straßen mit 25 km, davon 19 gerade, 23 von 91 Kreuzungen haben vier Arme. Der Campus und
  zwei runde Plätze sind noch Wiese, sie bekommen ihren Inhalt in den Schritten 12 und 13.
- **Neuer Entwurf** auf derselben Fläche, wieder berechnet und danach im Editor änderbar. Jedes Miniviertel bekommt eine
  eigene Form:

  | Miniviertel | Straßen |
  |---|---|
  | Neon-Allee | breite, geschwungene Hauptachse mit schnellen S-Kurven |
  | Altstadt | enge, unregelmäßige Gassen und kleine Plätze |
  | Promenade | lange Bögen am Meer |
  | Hafen | weite Flächen, Kehren um Becken und Hallen |
  | Villenhang | Serpentinen |
  | Chinatown | enge Hauptstraße mit Toren, dichte Seitengassen |
  | Universität | Ring um den Campus, Wege durch den Park als Abkürzung |

- **Rundkurse:** Mehrere Schleifen ohne enge Abbiegung, auf denen man driften und im Fluss fahren kann.
- **Canyon unten:** Die Straße geht als Kurve in die Stadt über, mit gleicher Breite, Leitplanken und Randbebauung, ohne
  sichtbaren Wechsel. Gebaut als Landstraße mit S-Kurve, die am Ring in die Stadt mündet. Dort beginnen die Häuser.
- **Canyon oben:** Die „Alte Passstraße“ führt vom Gipfel zurück in den Osten der Stadt, so entsteht eine große Runde.
  Sie ist 4,2 km lang und 12 m breit, schneller und flüssiger als die Duellstrecke, mit weiten, geneigten Bögen und
  Blick auf die Stadt. Sie fällt um höchstens 12 %. Oben verbindet beide der „Gipfelring“, der Platz für einen
  Aussichtspunkt lässt.
- **Preis der Rückstraße:** Das ist fast ein zweiter Canyon, mit eigenem Gelände, Leitplanken, Schildern und Pflanzen.
  Regeln und Editor aus Meilenstein 2 lassen sich dafür nutzen.
- **Die Duellstrecke bleibt unverändert.** Sie ist abgenommen.
- **Folgen:** Unterschlupf, Sprint und die Orte der Blöcke werden neu gesetzt. Brücken und Unterführungen bleiben
  unmöglich, weil das Gelände an jeder Stelle nur eine Höhe kennt.

## Bebauung
- **Keine Löcher:** Lücken in der Straßenfront schließen Mauern, Zäune, Hecken, Garagen und Marktstände. Durchgänge in
  die Höfe bleiben als Abkürzung, werden aber zu erkennbaren Toren und überbauten Bögen.
- **Mehr Abwechslung:** Eckhäuser, Türme, zurückgesetzte Obergeschosse, Vordächer und verschiedene Dächer. Benachbarte
  Häuser unterscheiden sich in Farbe, Fenstern und Nutzung.
- **Chinatown:** rote Laternen über der Straße, Tore, dichte Leuchtschilder. Die Schriftzeichen sind abstrakt oder
  geprüft, damit nichts Unsinniges dort steht.
- **Universität:** Backstein, Säulen, Glockenturm, Park mit altem Baumbestand.
- **Wahrzeichen:** mindestens eines je Miniviertel, von weitem sichtbar und auf der Karte eingezeichnet **(Vorschlag)**:
  Neon-Turm, Kathedrale, Riesenrad, Hafenkran, Villa auf dem Felsen, Pagode, Glockenturm. Die Pagode ersetzt das große
  Tor, weil man sie auch von weitem sieht. Tore stehen dafür an allen Grenzen von Chinatown.

## Straßenrand
- **Zerstörbar:** Bushaltestellen, Schilder, Mülltonnen, Zeitungskästen, Bänke, Hydranten, Zäune und Marktstände. Sie
  fliegen weg und bremsen kaum. Das nutzt die Technik der Schilder im Canyon.
- **Hart:** Laternen in der Stadt und große Bäume bleiben stehen. Im Canyon lassen sich Laternen weiter umfahren.
- **Pflanzen:** Sträucher, Hecken, Blumenkübel, Straßenbäume und bewachsene Mauern. Blumenkübel lassen sich umfahren,
  Hecken und Sträucher durchfahren.
- **Belohnung:** Zerstören lädt den Boost ein wenig. Alles steht wieder, sobald der Spieler
  weit weg ist.

## Autos
Mehr Form und Details, weiterhin berechnet: sauberere Linien, Innenraum hinter Glas, Spiegel, Lampen mit Tiefe,
Lack mit Spiegelung. Alle Autos entstehen aus demselben Generator und wurden deshalb zusammen umgebaut.

## Zonen und Rennen
- **Zonen:** Jedes der sieben Miniviertel ist eine Zone und gehört am Anfang Mara. Wer die Rennen einer Zone gewinnt,
  übernimmt sie. Das ist die Idee aus Carbon.
- **Renntypen** wie in Carbon:

  | Typ | Regel |
  |---|---|
  | Sprint | von A nach B gegen Gegner |
  | Rundkurs | mehrere Runden gegen Gegner |
  | Kontrollpunkt | allein gegen die Uhr, jeder Punkt gibt Zeit dazu |
  | Drift | Punkte für Winkel, Tempo und Dauer, eine Berührung beendet die Serie und kostet ihre Punkte |

- **Verteilung:** mindestens zwei Rennen je Zone, jeder Typ mindestens dreimal im Viertel.
- **Gegner:** bis zu drei zugleich. Spätere Rennen haben stärkere Autos. Ihre Stufe ist fest und vor dem
  Rennen zu sehen, niemand wächst heimlich mit.
- **Alte Spielstände:** Wer Mara schon besiegt hat, besitzt alle Zonen und alle Freischaltungen.

## Rennstart
- **Kamerafahrt:** Sie zieht an den Autos der Gegner vorbei und endet hinter dem eigenen, dann läuft der Countdown.
  Motoren heulen auf, Reifen drehen durch und qualmen, der Auspuff knallt.
- **Kurz:** höchstens gut fünf Sekunden, mit einem Knopf zu überspringen, bei einer Wiederholung nur der
  Countdown.
- **Durchdrehende Reifen** gibt es im Fahrmodell nicht, damit das Auto leicht abzustimmen bleibt. Vor dem Start stehen
  die Autos fest, deshalb genügen dort Drehung, Qualm, Spuren und Klang ohne neue Physik.

## Mara
- **Freischalten:** fünf der sieben Zonen, das ersetzt die Grenze von 1000 Respekt. Respekt bleibt als Beute der Nacht
  und bestimmt, wie viel Geld ein Rennen bringt.
- **Erster Teil in der Stadt:** ein Rennen durch mehrere Zonen. Erst wer es gewinnt, darf in den Canyon. Dieser Sieg
  bleibt gespeichert, eine Niederlage im Canyon kostet ihn nicht **(Vorschlag)**.
- **Zweiter Teil im Canyon:** das Duell mit zwei Runden auf der unveränderten Strecke.
- **Auftritt vor dem Canyon:** Mara fährt dramatisch auf den Spieler zu, stellt sich quer, macht direkt vor ihm einen
  Burnout und lässt den Auspuff knallen. Die Kamera fährt dicht mit, dazu eigene Klänge. Erst dann beginnt das Duell.
  Auch dieser Auftritt lässt sich überspringen und kommt bei Wiederholungen nicht erneut.
- **Ihr Auto** ist fest getunt. Mit Serienteilen ist sie kaum zu schlagen, mit guten Teilen entscheidet das Können.

## Geld, Werkstatt und Tuning
- **Geld** gibt es für dieselben Dinge wie Respekt und für Rennen. Es gehört zur Beute der Nacht: Wer gefasst wird,
  verliert es, am Unterschlupf ist es sicher.
- **Werkstatt:** Der Unterschlupf wird zu einer Tuning-Werkstatt, die schon von außen auffällt: Rolltor, Neonschild,
  Reifenstapel, Werkzeug, Licht, das auf die Straße fällt. Man fährt hinein, das Tor schließt sich, und das Menü
  öffnet ohne Ladebildschirm. Mit Verfolgern bleibt das Tor zu.
- **Kamera wie in Carbon:** Sie schwingt lässig um das Auto und fährt zu dem Teil, das man auswählt: Spoiler nach
  hinten, Motor zur Front mit offener Haube, Felgen tief ans Rad. Jede Fahrt ist kurz, beschleunigt schnell, federt
  leicht nach und lässt sich jederzeit durch die nächste Auswahl unterbrechen.
- **Klang der Kamera:** Jede Fahrt hat einen kurzen Luftzug und ein sattes Einrasten am Ziel, passend zum Bauteil:
  Metall am Motor, Druckluft an den Rädern, Zischen am Turbo.
- **Befriedigend:** Jedes Teil ist sofort am Auto zu sehen, noch vor dem Kauf. Balken zeigen, was es bringt. Beim Kauf
  gibt es einen satten Klang, einen Lichtblitz und beim Motor einen Gasstoß.
- **Leistung** ist der Kern des Tunings, wie in Carbon, mit je drei Stufen **(Vorschlag)**:

  | Bauteil | Wirkung |
  |---|---|
  | Motor | mehr Schub bei jedem Tempo, höheres Höchsttempo |
  | Turbo | mehr Schub bei hohem Tempo, hörbares Pfeifen und Abblasen |
  | Getriebe | mehr Schub bei niedrigem Tempo, schnellere Gangwechsel |
  | Reifen | mehr Grip |
  | Bremsen | kürzerer Bremsweg |
  | Fahrwerk | direktere Lenkung, weniger Wanken |
  | Boost | mehr Kraft und längere Dauer |

- **Freischalten durch Rennen:** Siege schalten neue Stufen frei, danach kauft man sie mit Geld. Jedes Rennen zeigt
  vorher, was es freischaltet **(Vorschlag)**.
- **Eingriff ins Fahrmodell:** Für Turbo und Getriebe hängt der Schub vom Tempo ab. Beim Serienauto bleibt er bei jedem
  Tempo gleich, also auch das Fahrgefühl.
- **Aussehen:** Lack in freien Farben, matt oder glänzend, Felgen, Spoiler, Motorhauben, Unterbodenlicht. Jede Art hat
  mehrere Teile, alle berechnet wie die Autos. Einmal gekaufte Teile lassen sich kostenlos tauschen.
- **Polizei** bleibt, wie sie ist. Tuning soll sich bei der Flucht wie ein Vorsprung anfühlen **(Vorschlag)**.

## Schritte
Alle Schritte sind freigegeben und entstehen der Reihe nach. Jeder wird einzeln geprüft, committet und in `main`
übernommen. Der Fahrer testet zwischendurch und ändert die Richtung, wenn ihm etwas nicht gefällt.

**Block A: Man weiß, wo man ist**
1. **HUD-Stil:** Schrift und Gestaltung zuerst am Tacho, danach an allen übrigen Anzeigen
2. **Straßennamen** in Daten, Editor und HUD
3. **Minimap**
4. **Große Karte** mit Zonen und Routen
5. **Pausemenü** mit Einstellungen

**Block B: Straßen, die Spaß machen**

6. **Neues Straßennetz,** zuerst nur mit den heutigen Regeln bebaut, zum Probefahren
7. **Canyon-Anschluss** unten
8. **Rückstraße** vom Gipfel in die Stadt
9. **Sprint, Unterschlupf, Verkehr und Polizei** im neuen Netz prüfen und einstellen. In einer Stunde Spielzeit mit 20
   Verfolgungen stand kein Auto länger als 77 s. Bekannte, hingenommene Schwächen:
   - Steht ein Auto in einer 10 m breiten Kurve im Weg, rempeln sich dahinter Wagen im Stau an (2 von 16 Läufen über
     fünf Minuten, vor Schritt 8 waren es 4 von 16). Zum Teil ist es Gegenverkehr an einer Kreuzung.
   - Steht der Spieler abseits der Straße hinter einer Hausecke, erreicht ihn die Polizei manchmal nicht.
   - Ein Streifenwagen, der nicht zurücksetzen kann, wendet in Gassen oft nicht (12 von 24 Stellen, im alten Netz
     21 von 30).
   - Auf Heat 4 fährt auf breiten Straßen in 44 % der Zeit ein Wagen vor dem Spieler, in engen Kurven nur in 10 bis
     20 %.

**Block C: eine Stadt mit Charakter**

10. **Leistung schaffen:** verdeckte Wände nicht mehr berechnen. Geplant war, verdeckte und ferne Blöcke nicht mehr
    zu zeichnen. Die Messung zeigte aber, dass in 4K die Pixel kosten und nicht die Geometrie.
11. **Geschlossene Fronten** und mehr Abwechslung der Häuser
12. **Chinatown und Universität**
13. **Wahrzeichen**
14. **Zerstörbare Dinge** am Straßenrand
15. **Pflanzen** in der Stadt
16. **Autos**

**Block D: ein Grund weiterzufahren**

17. **Renntypen:** Sprint mit mehreren Gegnern, Rundkurs, Kontrollpunkt und Drift
18. **Rennstart** mit Kamerafahrt, Burnout und Klang
19. **Geld und Zonen:** Belohnung, Übernahme, Speichern und Anzeige

**Block E: ein Auto, das deins ist**

20. **Werkstatt:** Gebäude, Einfahrt und Innenraum
21. **Leistungstuning:** alle Bauteile, Freischaltung und Menü mit Kamera und Klang
22. **Optik:** Lack, Felgen, Spoiler, Hauben und Unterbodenlicht. Die offene Haube beim Motor gehört auch dazu, weil
    die Haube erst hier ein eigenes Teil wird
23. **Mara:** Rennen in der Stadt, Auftritt und Duell im Canyon
24. **Messungen und Abnahme**

## Risiken
- **Umfang:** Das ist mehr als Meilenstein 3. Allein die Rückstraße ist so lang wie der heutige Canyon.
  Nach Block C ist ein sauberer Schnitt möglich, die Blöcke D und E würden dann Meilenstein 5.
- **Leistung:** Der Monitor des Fahrers hat 4K. Dort erreicht High bei Heat 4 heute 59 FPS, es gibt also keine Reserve
  für mehr Häuser, Dinge und Pflanzen. Deshalb kommt Schritt 10 vor den neuen Inhalten.
- **Berechnetes Straßennetz:** Ob Kurven Spaß machen, zeigt nur das Fahren. Schritt 6 kommt deshalb vor jeder Arbeit
  an der Bebauung.
- **Balance:** Rennen, Geld, Teile und Gegner hängen voneinander ab. Simulierte Fahrer mit jeder Tuningstufe fahren
  deshalb jedes Rennen, das findet grobe Fehler. Ob es sich fair anfühlt, zeigt nur das Spielen.
- **Rennen im Drift:** Der KI-Fahrer kann Drifts bisher nur in Kehren. Drift-Rennen haben deshalb keine Gegner auf der
  Strecke, sondern Punktzahlen zum Schlagen **(Vorschlag)**.
- **Verkehr und Polizei** sind auf das heutige Netz eingestellt. Enge Kurven und kleine Plätze können sie überfordern.

## Abnahme
Automatisch getestet:
- Alle Tests aus Meilenstein 3 gelten auch im neuen Netz, einschließlich einer Stunde Spielzeit ohne Festhängen.
- Höchstens ein Drittel der Straßen ist gerade **(Vorschlag)**, und keine Straße endet offen.
- Jede Straße hat einen Namen, und die Route auf der Karte ist die, die das Rennen verlangt.
- Keine Straßenfront hat eine Lücke, die weder geschlossen noch ein gestalteter Durchgang ist.
- Jede Tuningstufe verbessert genau ihre Werte, und ohne Tuning fährt das Auto exakt wie am Ende von Meilenstein 3.
- Jedes Rennen ist mit den bis dahin freigeschalteten Teilen zu gewinnen, kein Teil sperrt sich selbst. Ein simulierter
  Fahrer gewinnt mit Stufe 2 alle Rennen und das Duell gegen Mara, wenn er gut genug fährt. Drift-Rennen sind
  ausgenommen, dafür gibt es keinen simulierten Fahrer. Mit Stufe 2 und 3 gewinnt er oft mit mehreren hundert Metern
  Vorsprung, die Gegner könnten also zu leicht sein.
- Geld, gekaufte Teile, Zonen und Einstellungen überstehen einen Neustart, ungesichertes Geld geht beim
  Fassen verloren. Alte Spielstände laden weiterhin.
- Simulation, Rendern und Ton allokieren im Spiel 0 Byte.

Gemessen auf der RTX 2070, in einer Verfolgung bei Heat 4:
- 4K: mindestens 60 FPS auf High **(Vorschlag)** ✔: 116 FPS im Mittel auf einer Fahrt durch die Stadt, 99 % der Bilder
  unter 12,6 ms, das längste 14,5 ms (30 s, Release)
- 1440p: mindestens so schnell wie am Ende von Meilenstein 3. **Nicht erreicht.** An 30 festen Stellen ohne Verfolgung
  braucht die GPU im Mittel länger, vor allem für die Schatten der Bäume. Im Mittel bleiben alle Stufen außer Ultra unter
  den 6,9 ms für 144 FPS:

  | Stufe | Ende von Meilenstein 3 | jetzt | teuerste Stelle jetzt |
  |---|---|---|---|
  | Low | 3,6 ms | 4,3 ms | 6,3 ms |
  | Medium | 4,1 ms | 4,7 ms | 7,0 ms |
  | High | 5,1 ms | 5,9 ms | 8,4 ms |
  | Ultra | 8,9 ms | 9,7 ms | 13,4 ms |

- höchstens 1 ms pro Simulationsschritt im Mittel ✔: 0,2 ms, einzelne Schritte bis 1,6 ms (Ryzen 7 3700X, von der
  Polizei eingekesselt bei Heat 4, 31 686 Schritte)

Vom Fahrer beurteilt:
- Man findet ohne große Karte zum Unterschlupf zurück.
- Es gibt Strecken in der Stadt, die man nur wegen der Kurven fährt.
- Jedes Miniviertel ist auf den ersten Blick zu erkennen.
- HUD und Menüs sehen nach fertigem Spiel aus, sauber, aber mit dem Gefühl der alten Rennspiele.
- Die Kamera in der Werkstatt ist schnell und befriedigend, nichts lässt einen warten.
- Tuning ist spürbar, und man will das nächste Teil.
- Der Rennstart macht Gänsehaut, besonders Maras Auftritt.
