# Meilenstein 4: Eine Stadt mit Charakter und ein Grund weiterzufahren

Status: Entwurf, noch nicht freigegeben. **(Vorschlag)** = noch nicht entschieden.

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
- Geld, eine Tuning-Werkstatt zum Hineinfahren und mehr Events, mit denen man Zonen übernimmt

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
- **Zonen:** Die große Karte färbt jedes Miniviertel nach seinem Besitzer: Mara oder du. Die Minimap zeigt die Grenzen
  schwächer **(Vorschlag)**. Wie eine Zone den Besitzer wechselt, steht unter „Zonen und Events“.
- **Straßennamen:** Jede Straße hat einen Namen, das HUD zeigt den aktuellen. Eine Straße behält ihren Namen über
  Kreuzungen hinweg. Die Namen sind erfunden, passen zum Miniviertel und lassen sich im Editor ändern.
- **HUD:** eine gemeinsame Gestaltung für Tacho, Boost, Heat, Respekt, Geld, Rennen, Karte und Menüs. Sie ist sauber und
  modern, aber nicht steril, und trägt das Gefühl der Rennspiele der 90er, 2000er und 2010er: runder Tacho mit
  leuchtender Nadel, schräge Kanten, Neon-Akzente, etwas Glas und Metall, kurze und knackige Bewegungen
  **(Vorschlag)**. Der erste Schritt zeigt das am Tacho, bevor der Rest folgt.
- **Schrift:** scharf statt der eingebauten Pixelschrift. Dafür kommt eine freie Schrift dazu, zum Beispiel unter der SIL
  Open Font License **(Vorschlag)**. Der Fahrer gibt die konkrete Schrift frei.

## Pausemenü
- **Öffnen** mit Esc oder der Menü-Taste. Das Spiel und alle Geräusche halten an.
- **Inhalt (Vorschlag):** Weiter, Karte, Rennen neu starten oder abbrechen, Einstellungen, Beenden. Einstellungen sind
  Grafikstufe, Lautstärke und Vollbild, sie bleiben nach dem Beenden erhalten.
- **Bedienung** vollständig mit Controller, Tastatur und Maus. Karte und Werkstatt nutzen dieselben Menüs.
- **Kein Ausweg:** Wer beendet, verliert die ungesicherte Beute der Nacht, wie bisher. Das Menü warnt davor.

## Straßennetz
- **Befund:** 91 von 129 Straßen sind völlig gerade, 42 von 73 Kreuzungen haben vier Arme.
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
  sichtbaren Wechsel.
- **Canyon oben:** Die Straße endet heute im Nichts. Künftig führt eine zweite Straße vom Gipfel zurück in den Osten der
  Stadt, so entsteht eine große Runde. Östlich der heutigen Straße ist dafür Platz. Mit gleicher Steigung wird sie
  rund 4,5 km lang. Sie ist schneller und flüssiger als die Duellstrecke, mit weiten Bögen und Blick auf die Stadt
  **(Vorschlag)**. Oben verbindet beide ein Aussichtsplatz.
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
  Neon-Turm, Kathedrale, Riesenrad, Hafenkran, Villa auf dem Felsen, großes Tor, Glockenturm.

## Straßenrand
- **Zerstörbar:** Bushaltestellen, Schilder, Mülltonnen, Zeitungskästen, Bänke, Hydranten, Zäune und Marktstände. Sie
  fliegen weg und bremsen kaum. Das nutzt die Technik der Schilder im Canyon.
- **Hart:** Laternen und große Bäume bleiben stehen **(Vorschlag)**.
- **Pflanzen:** Sträucher, Hecken, Blumenkübel, Straßenbäume und bewachsene Mauern.
- **Belohnung:** Zerstören lädt den Boost ein wenig **(Vorschlag)**. Alles steht wieder, sobald der Spieler
  weit weg ist.

## Autos
Mehr Form und Details, weiterhin berechnet: sauberere Linien, Innenraum hinter Glas, Spiegel, Lampen mit Tiefe,
Lack mit Spiegelung. Der Fahrer beurteilt zuerst ein Auto, danach folgen die übrigen.

## Zonen und Events
- **Zonen:** Jedes der sieben Miniviertel ist eine Zone und gehört am Anfang Mara. Wer die Events einer Zone gewinnt,
  übernimmt sie. Das ist die Idee aus Carbon **(Vorschlag)**.
- **Mara** nimmt das Duell an, sobald genug Zonen dir gehören. Das ersetzt die Grenze von 1000 Respekt. Respekt gibt es
  weiterhin, er entscheidet, welche Teile die Werkstatt verkauft **(Vorschlag)**.
- **Events:** mindestens eines je Zone, verteilt auf Sprint, Rundkurs und Drift **(Vorschlag)**.
- **Alte Spielstände:** Wer Mara schon besiegt hat, besitzt alle Zonen.

## Geld, Werkstatt und Tuning
- **Geld** gibt es für dieselben Dinge wie Respekt und für Rennen. Es gehört zur Beute der Nacht: Wer gefasst wird,
  verliert es, am Unterschlupf ist es sicher **(Vorschlag)**.
- **Werkstatt:** Der Unterschlupf wird zu einer Tuning-Werkstatt, die schon von außen auffällt: Rolltor, Neonschild,
  Reifenstapel, Werkzeug, Licht, das auf die Straße fällt. Man fährt hinein, das Tor schließt sich, und das Menü
  öffnet ohne Ladebildschirm. Mit Verfolgern bleibt das Tor zu.
- **Kamera wie in Carbon:** Sie schwingt lässig um das Auto und fährt zu dem Teil, das man auswählt: Spoiler nach
  hinten, Motor zur Front mit offener Haube, Felgen tief ans Rad. Jede Fahrt ist kurz, beschleunigt schnell, federt
  leicht nach und lässt sich jederzeit durch die nächste Auswahl unterbrechen.
- **Befriedigend:** Jedes Teil ist sofort am Auto zu sehen, noch vor dem Kauf. Balken zeigen, was es bringt. Beim Kauf
  gibt es einen satten Klang, einen Lichtblitz und beim Motor einen Gasstoß.
- **Leistung:** Motor, Reifen, Bremsen, Getriebe und Boost in je drei Stufen **(Vorschlag)**. Jede Stufe ändert nur
  Werte, die es im Fahrmodell schon gibt. Das Fahrgefühl des Serienautos bleibt gleich.
- **Aussehen:** Lack in freien Farben, matt oder glänzend, Felgen, Spoiler, Motorhauben, Unterbodenlicht. Jede Art hat
  mehrere Teile, alle berechnet wie die Autos.
- **Gegner:** Mara und die Polizei bleiben, wie sie sind. Tuning soll sich wie ein Vorsprung anfühlen, deshalb wächst
  niemand heimlich mit **(Vorschlag)**.

## Schritte
Jeder Schritt wird einzeln freigegeben, geprüft und committet. Nach jedem Block entscheidet der Fahrer, ob die Richtung
stimmt.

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
9. **Sprint, Unterschlupf, Verkehr und Polizei** im neuen Netz prüfen und einstellen

**Block C: eine Stadt mit Charakter**

10. **Leistung schaffen:** verdeckte und ferne Blöcke nicht mehr zeichnen
11. **Geschlossene Fronten** und mehr Abwechslung der Häuser
12. **Chinatown und Universität**
13. **Wahrzeichen**
14. **Zerstörbare Dinge** am Straßenrand
15. **Pflanzen** in der Stadt
16. **Autos**

**Block D: ein Grund weiterzufahren**

17. **Geld,** Speichern und Anzeige
18. **Werkstatt:** Gebäude, Einfahrt und Innenraum
19. **Tuning-Menü** mit Kamera, Lack, Felgen, Spoilern und Hauben
20. **Leistungsstufen**
21. **Events und Zonen,** mit Übernahme und Maras Freischaltung
22. **Messungen und Abnahme**

## Risiken
- **Umfang:** Das ist mehr als Meilenstein 3. Allein die Rückstraße ist so lang wie der heutige Canyon.
  Nach Block C ist ein sauberer Schnitt möglich, Block D würde dann Meilenstein 5.
- **Leistung:** Der Monitor des Fahrers hat 4K. Dort erreicht High bei Heat 4 heute 59 FPS, es gibt also keine Reserve
  für mehr Häuser, Dinge und Pflanzen. Deshalb kommt Schritt 10 vor den neuen Inhalten.
- **Berechnetes Straßennetz:** Ob Kurven Spaß machen, zeigt nur das Fahren. Schritt 6 kommt deshalb vor jeder Arbeit
  an der Bebauung.
- **Verkehr und Polizei** sind auf das heutige Netz eingestellt. Enge Kurven und kleine Plätze können sie überfordern.

## Abnahme
Automatisch getestet:
- Alle Tests aus Meilenstein 3 gelten auch im neuen Netz, einschließlich einer Stunde Spielzeit ohne Festhängen.
- Höchstens ein Drittel der Straßen ist gerade **(Vorschlag)**, und keine Straße endet offen.
- Jede Straße hat einen Namen, und die Route auf der Karte ist die, die das Rennen verlangt.
- Keine Straßenfront hat eine Lücke, die weder geschlossen noch ein gestalteter Durchgang ist.
- Geld, gekaufte Teile, Zonen und Einstellungen überstehen einen Neustart, ungesichertes Geld geht beim
  Fassen verloren. Alte Spielstände laden weiterhin.
- Simulation, Rendern und Ton allokieren im Spiel 0 Byte.

Gemessen auf der RTX 2070, in einer Verfolgung bei Heat 4:
- 4K: mindestens 60 FPS auf High **(Vorschlag)**
- 1440p: mindestens so schnell wie am Ende von Meilenstein 3
- höchstens 1 ms pro Simulationsschritt im Mittel

Vom Fahrer beurteilt:
- Man findet ohne große Karte zum Unterschlupf zurück.
- Es gibt Strecken in der Stadt, die man nur wegen der Kurven fährt.
- Jedes Miniviertel ist auf den ersten Blick zu erkennen.
- HUD und Menüs sehen nach fertigem Spiel aus, sauber, aber mit dem Gefühl der alten Rennspiele.
- Die Kamera in der Werkstatt ist schnell und befriedigend, nichts lässt einen warten.
- Tuning ist spürbar, und man will das nächste Teil.
