# Meilenstein 2: Canyon-Duell

Status: freigegeben.

## Ziel
Ein glaubwürdiges Canyon-Duell wie in NFS Carbon: nachts, Serpentinen, Abgrund, ein Gegner. Ist das richtig gut, trägt
das Spiel. Dieses eine Duell soll deshalb schon Atmosphäre haben und nicht nur Technik zeigen.

## Umfang
- eine Strecke von A nach B im Süd-Canyon mit Serpentinen, scharfen Kurven und viel Gefälle
- echtes Gelände mit Felswand auf der einen und Abgrund auf der anderen Seite
- schwarz-gelbe Leitplanken, die wirklich brechen
- ein KI-Gegner und ein Duell mit zwei Runden
- Start und Ziel, abgesteckt mit funkensprühenden Fackeln
- Nacht mit Nebel, Mond und der Stadt in der Ferne
- Editor im Spiel für Strecke, Gelände und Leitplanken
- Details, die das Duell lebendig machen: Straßenrand, Bewuchs, Reifenspuren, Qualm, Auspuffflammen und ein HUD

## Nicht enthalten
Polizei, Stadt, Kreuzungen, Verkehr, Sound, Menüs, Streaming, Tuning, Story. Die Autos bleiben Kästen,
Modelle brauchen erst eine Entscheidung über Herkunft und Format.

## Strecke
- etwa 4,6 km, knapp drei Minuten pro Runde
- überwiegend bergab wie in Carbon, mit einzelnen Kuppen. Insgesamt etwa 400 m Höhenunterschied, im
  Schnitt 9 %, die steilsten Stücke 16 %
- **Die Abfahrt am Berg ist der Hauptteil**, etwa 3,6 km an einem offenen Hang. Eine enge Schlucht mit Bachbett bildet
  nur das Finale.
- **Rhythmus:** Lange, steile Geraden, mehrere scharfe Kurven direkt hintereinander, Schlangenlinien, Wellen und
  gemächliche Bögen wechseln sich ab. Auf leichte Kurven folgt auch einmal eine extrem scharfe. Kein Abschnitt gleicht
  dem vorigen.
- **Ausblick:** Die Strecke führt nach Westen aufs Meer und nach Norden auf die Stadt zu. Der Hang bleibt dorthin offen,
  siehe Atmosphäre.
- **Entstehung:** Ein berechneter Entwurf liefert Verlauf und Gelände. Danach wird nur noch im Editor daran gearbeitet,
  der Entwurf wird nicht neu erzeugt.
- **Gefahr sitzt außen:** In scharfen Kurven liegen die gefährlichen Stellen an der Außenseite, dahinter fällt eine
  steile Klippe ab. An der Innenseite sind sie nutzlos, dort fliegt niemand hinaus. Acht von elf Stellen sichert eine
  schwarz-gelbe Planke, drei bleiben ganz offen.
- **Abwechslung:** Die Fahrbahn bleibt meist gleich breit, der Raum daneben wechselt: mal steht die Leitplanke direkt an
  der Fahrbahn, mal liegen Kies oder Dreck dazwischen, mal ersetzt eine Felswand die Planke. Manche Kurven haben außen
  eine schraffierte Sperrfläche als Sicherheitszone.
- **Untergrund:** Auf Kies, Dreck und im Gelände haben die Reifen weniger Haftung, und das Auto wird langsamer. Die
  Sperrfläche fährt sich wie Asphalt.
- **Form:** Kontrollpunkte mit Position, Breite und Querneigung, dazwischen eine glatte Kurve. Fahrbahn, Ränder,
  Leitplanken und Kollision entstehen daraus.
- **Datei:** Die Strecke liegt als lesbares JSON in `Data`. Gespeichert werden nur Kontrollpunkte, die Netze
  berechnet das Spiel beim Laden.
- **Straßenrand in der Datei:** Jeder Kontrollpunkt legt für links und rechts fest, was bis zum nächsten Punkt steht:
  Art und Breite des Randstreifens (Sperrfläche, Kies, Dreck) und dahinter nichts, eine feste Planke, eine brechende
  Planke oder eine Felswand. Der Rand wechselt also nur an Kontrollpunkten. Eigene Abschnitte in Metern würden
  verrutschen, sobald sich die Kurve ändert.
- **Böschung:** Jeder Kontrollpunkt legt für links und rechts fest, auf wie vielen Metern das Gelände in die Straße
  übergeht. Schmal ergibt Felswand oder Abgrund, breit einen sanften Hang.
- **Probestrecke:** Eine etwa 1 km lange Strecke führt zum Testgelände mit Rampen und Pylonen. Sie bleibt für die
  Abstimmung und die automatischen Tests, damit Änderungen am Canyon keine Tests zerstören. Das Spiel startet im
  Canyon, `--test-track` öffnet die Probestrecke.

## Gelände
- **Höhenraster mit 2 m Abstand:** einfach zu speichern, zu zeichnen und für Kollisionen schnell zu durchsuchen.
  Überhänge und Tunnel sind damit nicht möglich, Felsen lassen sich später als eigene Objekte aufsetzen.
- Das Gelände passt sich beim Laden an die Straße an, die Datei enthält es unberührt. So schließt sich ein alter
  Einschnitt von selbst, wenn die Straße verschoben wird.
- Im Editor lässt es sich anheben, senken und glätten. Neben der Straße wirkt das nur außerhalb des Übergangs voll.
- Die Höhen liegen in einer Binärdatei, als JSON wären sie zu groß.

## Editor
- **F3** öffnet den Editor und startet daraus die Testfahrt. Das Auto steht dann in Fahrtrichtung auf der Straße, an der
  Stelle, die der Kamera am nächsten ist. Ungespeicherte Änderungen lassen sich so sofort fahren.
- **Kamera:** die freie Kamera wie bei F2, die linke Maustaste bearbeitet.
- **Punkte verschieben:** Ziehen verschiebt waagerecht, Umschalt+Ziehen ändert nur die Höhe. So verstellt niemand
  aus Versehen das Gefälle.
- **Mehrere Punkte:** Umschalt+Klick wählt alles bis zu einem Punkt aus. Das Fenster zeigt die Werte des ersten, eine
  Änderung gilt für alle.
- **Punkte einfügen und löschen:** Einfg setzt einen Punkt in die Mitte bis zum nächsten, am Ende verlängert es die
  Straße um 40 m. Entf löscht.
- **Gelände:** ein runder Pinsel mit weichem Rand hebt an, senkt oder glättet. Ein Strich ist ein Schritt.
- **Straßenrand:** Einfg setzt ein Objekt unter die Maus und dreht es passend zur Straße. Ziehen verschiebt,
  Umschalt+Ziehen dreht, Entf löscht. Die Höhe folgt immer dem Boden.
- **Natur:** ein runder Pinsel pflanzt die gewählte Art mit einstellbarem Abstand und einstellbarer Größe oder
  radiert alles weg, mit Umschalt immer. Die Straße bleibt frei. Ein Strich ist ein Schritt.
- **Strg+Z, Strg+Y, Strg+S:** rückgängig, wiederholen, speichern. Schließen mit ungespeicherten Änderungen warnt einmal.
- **Ungültige Straße:** Zu enge oder zu steile Stellen meldet das Fenster. Zu sehen bleibt die letzte gültige Straße,
  Speichern und Testfahrt sind gesperrt. In engen Haarnadeln kann schon ein eingefügter Punkt dazu führen.

## Leitplanken
- **Feste Leitplanken** sind stahlgrau und halten jedem Aufprall stand.
- **Schwarz-gelbe Leitplanken** stehen an fast allen Stellen mit Abgrund. Schwarz-gelb heißt Lebensgefahr, wie in
  Carbon. Leichte Berührungen halten sie aus. Ein harter Aufprall lässt das getroffene Stück brechen: Teile fliegen
  weg, das Auto verliert Tempo und kann abstürzen.
- **Bruch:** Ein Stück ist etwa 4 m lang. Es zählt nur das Tempo quer zur Planke, wer sauber an ihr entlangschrammt,
  bleibt auf der Straße. Neben einem gebrochenen Stück reicht das halbe Tempo, sonst bliebe das Auto im Loch stecken.
- Die Bruchstücke sind echte Körper der Physik mit fester Höchstzahl, die ältesten verschwinden zuerst. Welche Stücke
  brechen können, legt der Editor fest.
- Wie viel eine Planke aushält und wie viel Tempo der Bruch kostet, ist im Tuning-Fenster einstellbar.

- **Kamera:** Sie bleibt vor Felsen und über dem Gelände. Ist der Platz hinter dem Auto zu klein, rückt sie sofort heran
  und danach weich zurück.
- **Funken und Staub:** Wo die Karosserie an Planken, Fels oder Asphalt schrammt, sprühen Funken, beim Bruch ein
  ganzer Schwall. Aufschläge und Rutschen im Gelände wirbeln Staub auf. Das war für Schritt 12 geplant, gehört aber
  zum Aufprall.
- **Zeitlupe:** Bricht der Spieler durch, läuft die Zeit etwa eine Sekunde lang mit einem Viertel des Tempos und kommt
  dann weich zurück. Lenken geht weiter. Stärke und Dauer stehen im Tuning-Fenster, Tempo 1 schaltet sie ab.
- **Nach dem Absturz:** Der Sturz läuft weiter, solange man zusehen will. **R** oder **Y** stellt das Auto auf die
  Straße zurück, dorthin, wo es sie verlassen hat, in Fahrtrichtung und stehend. Alle Planken und Schilder stehen
  dann wieder. Im Duell verliert, wer abstürzt, siehe unten.

## Duell
Die Regeln orientieren sich an Carbon. Die Zahlen stehen in `Data/duel.json` und im Tuning-Fenster unter „Duel“.

- **Runde 1, verfolgen:** Der Gegner fährt voraus. Je näher du dran bist, desto schneller steigen deine Punkte.
- **Runde 2, führen:** Du fährst voraus. Je näher der Gegner ist, desto schneller fallen die Punkte aus Runde 1.
- **Sieg:** Am Ende von Runde 2 sind noch Punkte übrig.
- **Überholen:** Wer als Verfolger 10 Sekunden lang vorne bleibt, gewinnt das Duell sofort.
- **Absturz:** Wer in den Abgrund fällt, verliert sofort. Das gilt auch für den Gegner.
- **Abgehängt:** Wer als Verfolger 10 Sekunden lang mehr als 200 m zurückliegt, verliert.
- **Punkte:** Stoßstange an Stoßstange sind es 100 pro Sekunde, ab 100 m Abstand keine mehr. Dazwischen zählt die Nähe
  quadratisch, also lohnt sich dichtes Auffahren besonders. Wer als Verfolger vorne liegt, gilt als ganz nah. Gehen
  die Punkte in Runde 2 aus, ist das Duell sofort verloren.
- **Ablauf:** Das Spiel beginnt mit freier Fahrt. **Enter** oder **Start** beginnt das Duell oben am Berg mit einem
  Countdown. Eine Runde endet, sobald das erste Auto 150 m vor dem Ende der Strecke ist, dann halten beide von selbst
  an. Nach dem Zwischenstand startet Runde 2 auf Knopfdruck, nach dem Ergebnis ein neues Duell. Während einer Runde
  gibt dieselbe Taste das Duell auf.
- **R** oder **Y** stellt dich in einer Runde auf die Straße zurück, der Gegner fährt weiter. Die verlorene Zeit ist die
  Strafe. Kaputte Leitplanken bleiben bis zur nächsten Runde kaputt.
- **Abgestürzt** ist, wer mehr als 4 m unter der Straße liegt.
- **Anzeige:** Punkte groß oben in der Mitte, darunter ein Balken für die Richtung der Punkte, der Abstand und der Weg
  bis zum Ziel. Läuft eine Frist für Überholen oder Abhängen, steht sie darunter.

## Gegner
- Er fährt über `VehicleInput` mit demselben Fahrmodell und eigenen Fahrwerten.
- **Leichter Gummiband-Effekt:** Liegt er zurück, hat er etwas mehr Leistung, liegt er vorne, etwas weniger, je 100 m
  Abstand bis zu 15 %. Dicht beieinander fahren beide gleich. Grip und Bremsen bleiben unverändert, die Stärke ist
  einstellbar und lässt sich abschalten.
- **Vorne** zieht er auf deine Seite, sobald du bis auf 25 m heran bist. **Hinten** hängt er sich an dich und schiebt
  dich auf Geraden mit leichten Remplern an.
- **Hart, aber fair:** In Kurven hält er Abstand und fährt seine Linie, neben dir lässt er dir Platz. Bist du viel zu
  langsam oder stehst, fährt er vorbei. Die Aggressivität ist einstellbar.
- Er folgt einer Ideallinie, bremst vor Kurven, driftet durch Haarnadeln, verteidigt vorne und drängt von hinten.
- **Ohne Bedrängnis fährt er sauber:** Er bleibt auf der Fahrbahn, berührt nichts und hält am Ende der Strecke. Den
  Boost nutzt er nicht. Er plant mit 87 % von Grip und Bremsen, das ist zügig, aber schlagbar. Das Tempo, der Abstand
  zum Rand und ab welcher Kurve er driftet, stehen im Tuning-Fenster unter „Opponent“.
- **In freier Fahrt** wartet er im Canyon etwa 25 m vor dem Spieler und fährt los, sobald der Spieler
  Gas gibt. **R** oder **Y** stellt auch ihn zurück. **F4** wechselt, ob er vor oder hinter dem Spieler startet.
- **Fehler unter Druck:** Bleibst du dicht hinter ihm, bremst er ab und zu für eine Kurve zu spät, im Schnitt etwa
  einmal pro Fahrt. Meist kostet ihn das nur Tempo, selten bricht er durch eine Leitplanke. Die Häufigkeit ist
  einstellbar.
- **Gerät er von der Strecke,** setzt er zurück und fährt selbst weiter. Im Abgrund oder auf dem Dach bleibt er liegen.

## Atmosphäre
- **Licht:** schwacher, kühler Mond, Scheinwerfer und Rücklichter, warme Fackeln am Start und Ziel
- **Düster, aber lesbar:** Der Mond zeigt Hang, Kurvenverlauf und Abgrund als dunkle Formen, Farbe und Details gibt es
  im Scheinwerferlicht. Noch dunkler sähe man scharfe Kurven bei hohem Tempo zu spät.
- **Bremslichter** leuchten heller als Rücklichter. So sieht man, wann der Gegner bremst.
- **Schatten** werfen der Mond und die Scheinwerfer des Spielers. Ohne sie schiene der Mond durch Felsen, und das
  Scheinwerferlicht ginge durch Planken und Gegner hindurch.
- **Nebel:** dichter im Tal, dünner auf der Höhe, von Scheinwerfern angestrahlt. Er entsteht volumetrisch, mit echten
  Lichtkegeln und Schwaden.
- **Ferne:** Tausende berechnete Lichter bilden im Norden die Küstenstadt, im Westen spiegelt sich der Mond im Meer.
  Beides liegt fest in der Welt und braucht keine fremden Assets.
- **Fackeln:** Funkenfontänen wie Bühnenfeuerwerk, je zwei Paare bilden ein Tor an Start und Ziel. Sie brennen immer,
  damit man beide auch bei freier Fahrt sieht. Beim Startsignal und wenn ein Auto im Duell das Ziel erreicht, schießen
  sie kurz höher.
- **Keine Kollision mit Fackeln:** Sie stehen außen auf dem Seitenstreifen am Fuß der Absperrung. Kein Duell soll durch
  eine Fackel entschieden werden.
- **Effekte:** Funken an Leitplanken und Fackeln, Bloom, HDR mit Tonemapping
- Dafür entsteht der Render Graph, siehe `../ARCHITECTURE.md`.
- Die Grafikstufen Low bis Ultra beginnen hier mit den ersten Effekten, die sich abstufen lassen.

## Details
Nach der ersten Abnahme wirkte der Canyon noch zu leer. Diese Punkte gehören deshalb noch zum Duell. Alle Formen
berechnet das Spiel selbst, fremde Assets kommen nicht dazu.

- **Leitplanken:** ein schlankes, gewelltes Blech an Pfosten statt massiver Kästen. Wann eine Planke bricht, bleibt
  gleich.
- **Reifen:** Bremsspuren auf der Straße, Qualm beim Driften und harten Bremsen, Staub auf Kies und Dreck
- **HUD:** ein runder Tacho unten rechts mit Drehzahl, Gang, Tempo und dem Boost als blauem Bogen außen. Nur im Editor
  ist er ausgeblendet.
- **Gänge,** sechs und ein Rückwärtsgang, berechnet das Spiel aus Tempo und Gas, nur für Anzeige, Auspuff und später
  den Sound. Das Fahrgefühl ändern sie nicht.
- **Auspuff:** blaue Flammen beim Boost, Fehlzündungen beim Hochschalten und Gaswegnehmen. Beides
  beleuchtet die Umgebung. Der Gegner nutzt keinen Boost und hat deshalb nur Fehlzündungen.
- **Straßenrand:** Kurvenschilder, Warnbarken und einzelne Laternen, im Editor platzierbar. Sie lassen sich umfahren,
  fliegen dann weg und bremsen kaum. Laternen gehen dabei aus. Mit **R** und zu jeder Runde steht alles wieder.
  Der erste Entwurf im Canyon hat 52 Kurvenschilder, 36 Barken und 12 Laternen. Die KI fährt keines davon um.
- **Natur:** dunkle Kiefern, dazwischen einzelne kahle Bäume, Büsche und Felsbrocken. Das passt zu Küste, Fels und
  düsterer Stimmung. Sie stehen in lockeren Gruppen mit Lücken, damit Stadt, Meer und die nächsten Kurven sichtbar
  bleiben. Bäume und große Felsen sind fest. Büsche bremsen nicht und bleiben stehen, nur Blätter wirbeln auf.
  Der erste, berechnete Entwurf hat 4168 Kiefern, 856 kahle Bäume, 1602 Felsen und 3718 Büsche.

## Schritte
Jeder Schritt wird einzeln geprüft und committet. ✔ = fertig. Nach jedem Block entscheidet der Fahrer, ob die
Richtung stimmt.

**Block A: eine Straße, die Spaß macht**
1. ✔ **Dreieckskollision:** Räder und Karosserie auf Dreiecksnetzen, ohne Hängenbleiben an Kanten
2. ✔ **Straße:** Spline, Netz und feste Leitplanken aus einer Datei, befahrbar
3. ✔ **Gelände:** Höhenraster mit Kollision, passt sich an die Straße an
4. ✔ **Editor:** Strecke und Gelände bearbeiten, rückgängig, speichern, sofort testen
5. ✔ **Canyon:** Strecke gemeinsam bauen und das Fahrgefühl darauf abstimmen

**Block B: ein Duell, das fesselt**

6. ✔ **Brechende Leitplanken:** Bruch, Trümmer, Funken, Staub, Zeitlupe, Absturz und Zurücksetzen
7. ✔ **Fahrer-KI:** fährt die Strecke selbstständig und sauber
8. ✔ **Gegner:** verfolgen, verteidigen, Fehler, Gummiband
9. ✔ **Regeln:** zwei Runden, Punkte, Sieg und Niederlage, Anzeige

**Block C: Atmosphäre**

10. ✔ **Render Graph, HDR, Bloom, Tonemapping,** dazu Kantenglättung und die Grafikstufen
11. ✔ **Licht und Nebel:** Mond, Scheinwerfer, Nebel, Stadt in der Ferne
12. ✔ **Fackeln** an Start und Ziel, Funken mit Bloom abstimmen
13. ✔ **Messungen** für die Abnahme, dazu die Entscheidung über die Physik

**Block D: Details**

14. ✔ **Leitplanken** mit gewelltem Blech und Pfosten
15. ✔ **Reifen:** Bremsspuren, Qualm und Staub
16. ✔ **HUD** mit Tacho, Drehzahl, Gang und Boost
17. ✔ **Auspuff:** Boost-Flammen und Fehlzündungen
18. ✔ **Straßenrand:** Schilder, Barken und Laternen, im Editor platzierbar
19. ✔ **Natur** und die Messungen für die Abnahme

Offen ist nur noch das Urteil des Fahrers, siehe Abnahme.

Danach ist der Umfang geschlossen: Neue Ideen kommen in die Planung von Meilenstein 3, nur Fehler werden noch behoben.

## Risiken
- **Kollision mit Dreiecken** war das größte technische Risiko und kam deshalb zuerst. Die eigene Physik trägt und
  bleibt, siehe `../ARCHITECTURE.md`.
- **Umfang:** Der Meilenstein ist deutlich größer als der erste. Jeder Block ergibt für sich etwas Spielbares.
- **Leistung:** Bäume, Laternen und Qualm kosten am meisten. Nach Block D neu gemessen, die Bildraten der Abnahme
  sind weiterhin erreicht.

## Abnahme
Automatisch getestet:
- Eine schleifende Karosserie rutscht über eine glatte Fläche aus vielen Dreiecken, ohne ruckartig langsamer zu werden
  oder abzuheben.
- Kein Auto fällt durch Straße, Gelände oder feste Leitplanken, auch nicht mit 300 km/h. Geprüft im echten Canyon mit
  960 Crashs aus zufälliger Richtung, die Hälfte davon taumelnd.
- Schwarz-gelbe Leitplanken halten leichte Berührungen aus und brechen bei harten.
- Speichern und Laden ändert nichts an Strecke und Gelände.
- Die KI fährt die Strecke zehnmal, ohne abzustürzen oder stecken zu bleiben, solange niemand sie bedrängt.
- Simulation und Rendern allokieren im Spiel 0 Byte, solange der Editor zu ist.

Gemessen:
- höchstens 0,5 ms pro Simulationsschritt im Duell, auch während eine Leitplanke bricht. ✔ Release-Build, nach
  Block D: im Schnitt 0,03 ms, in 99,9 % der Schritte unter 0,14 ms und höchstens 0,31 ms, gemessen über zwei
  Fahrten mit Gegner und 240 Crashs mit 70 Brüchen. Ausnahme ist die erste Fahrt nach dem Start: Solange .NET noch
  Code übersetzt, dauern einzelne Schritte länger, früher gemessen bis zu 12 ms. Vergleichsläufe ohne Natur hatten
  auch später einen einzelnen Ausreißer von 0,8 ms.
- 1440p auf der RTX 2070: 144 FPS auf Low und Medium, mindestens 60 FPS auf High und Ultra. ✔ GPU-Zeit an 60 Stellen
  der ganzen Strecke (2548 × 1414): nach Block D auf Low im Schnitt 2,9 ms und höchstens 4,4 ms, auf
  Medium 3,4 und 5,2 ms, auf High 4,1 und 5,8 ms, auf Ultra 6,8 und 9,3 ms. In einem früheren Lauf waren es auf Ultra
  höchstens 11,2 ms, also immer noch fast 90 FPS. In 4K wurde nur vor Block D gemessen: 144 FPS auf High, rund
  118 FPS auf Ultra.
- keine Meldungen der Vulkan-Validierung ✔

Vom Fahrer beurteilt:
- Der Canyon wirkt düster und bedrohlich, der Abgrund macht Respekt.
- Ein Bruch durch die Leitplanke fühlt sich heftig an.
- Der Gegner wirkt gefährlich, aber fair.
- Nach einer Niederlage will man sofort noch einmal.
