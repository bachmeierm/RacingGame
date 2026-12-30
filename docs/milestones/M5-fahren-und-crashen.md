# Meilenstein 5: Eine Straße, die Spaß macht, und Crashs, die wehtun

Status: Prototyp-Karte, Bordsteine, umfahrbare Laternen und kleine Bäume sind gebaut. Erstes Urteil des Fahrers:
Brücke und Tunnel sehr gut, Bordsteine deutlich besser, Straßennetz schon besser. Crash und Takedowns sind nach
seiner zweiten Rückmeldung überarbeitet. Die Details der Straßen passen fürs Erste und kommen später noch einmal dran.
Schritt 6 ist gebaut. Zu ihm und zu den zerbrechenden Dingen fehlt sein Urteil noch. **(Vorschlag)** = noch nicht
entschieden.

## Ziel
Man fährt freiwillig weiter, weil die Straßen Spaß machen. Fehler tun weh, sehen aber großartig aus.

## Nicht in diesem Meilenstein
Die fertige neue Stadt, neue Bosse, Story, Texturen aus Dateien, Musik, Helikopter.

## Prototyp-Karte
Eine eigene kleine Karte aus einfachen Formen, gestartet mit `--prototype`. Die heutige Stadt bleibt unverändert. Der
Fahrer beurteilt nur, ob die Straßen Spaß machen.

- **Vorbilder:** die Karten von NFS Carbon und Hot Pursuit: wenige, lange, verschlungene Straßen in großen Schleifen
  statt vieler Blöcke, dazu eine Schnellstraße als Rückgrat.
- **Befund der heutigen Stadt:** 147 Straßen mit 25 km auf etwa 1,5 × 1,7 km. Alle 170 m kommt im Mittel eine Kreuzung,
  bei 150 km/h also alle vier Sekunden.
- **Größe:** etwa 2 × 2 km, mindestens 400 m zwischen zwei Kreuzungen im Mittel **(Vorschlag)**
- **Inhalt:** Schnellstraße, Brücke über eine andere Straße, Tunnel, Serpentinen, lange schnelle Kurven, mindestens
  80 m Höhenunterschied **(Vorschlag)**
- **Abkürzungen:** drei Stück, auf der Minimap gestrichelt. Tore aus Bauzaun, Holz oder Maschendraht zersplittern beim
  Durchfahren. Leuchtend gelbe Tore wie in Burnout wirken in diesem Spiel fremd, eine Warnleuchte reicht.
- **Verstecke:** zwei Stück. Wer dort ungesehen steht, entkommt schneller. Beute sichert man weiter nur in der Garage.
- **Pursuit Breaker:** zwei Stück. Wer die Stütze rammt, begräbt die Verfolger unter den Trümmern.

## Fahren und Zerstörung
- **Bordsteine:** Drift und Überfahren kippen das Auto nicht um und werfen es nicht aus der Bahn.
- **Umfahren:** Laternen, Ampeln und kleine Bäume geben nach. Dicke Stämme halten.
- **Zerbrechen statt Wegfliegen:** Glas der Haltestelle splittert, Bäume brechen, Laternen verbiegen und verlieren Teile.

## Crash
- **Ablauf:** harter Treffer, Zeitlupe mit Action-Kamera, gegen Ende wieder Echtzeit, danach steht das Auto auf der
  Straße und fährt weiter.
- **Bild:** Blech verformt sich, Scheiben reißen und zerbersten, Räder werden schief, eiern oder fliegen weg.
- **Schaden bleibt:** Jeder Crash erhöht ihn, und man sieht ihn dem Auto deutlich an. Er macht das
  Auto nicht schlechter, sonst wird aus einem Fehler eine Abwärtsspirale.
- **Reparatur:** nur in der Werkstatt und vorerst kostenlos. So bleibt niemand ohne Geld mit einem kaputten Auto stehen.
- **Totalschaden:** Bei vollem Schaden sind Respekt und Geld der Nacht verloren wie bei einer Festnahme. Gesichertes
  bleibt. Je länger man unterwegs ist, desto mehr steht auf dem Spiel. Danach steht das Auto repariert in der Werkstatt.
- **Canyon:** Auch durch Totalschaden verliert man ein Duell. Der Abgrund entscheidet weiterhin sofort.

## Takedowns
Wer einen Gegner zerlegt, sieht ihn kurz in Zeitlupe, bekommt vollen Boost und Respekt.

- **Arten:** T-Bone (in die Seite), Heck-Takedown, Grinding (an einer Wand zerrieben), Traffic Check (ein geschobenes
  Zivilauto trifft ihn), Vertical (von oben gelandet), Pursuit Breaker, sonst ein einfacher Takedown.
- **Frontal ist kein Takedown:** Wer frontal in Polizei oder Gegner fährt, crasht selbst. Sonst wäre es zu einfach, alles
  frontal zu nehmen.
- **Polizei:** Ein zerstörter Wagen bleibt liegen und erhöht den Heat wie bisher.
- **Rennen:** Ein Gegner verliert nur einige Sekunden und fährt dann weiter. Wäre er draußen, gewänne man durch Rammen
  statt durch Fahren.
- **Mara im Canyon** ist ausgenommen, dort entscheiden Abstand und Abgrund.
- **Kamera wie in Burnout Paradise:** Sie zoomt auf das Opfer, zeigt, wie es zerlegt wird, und kommt zurück. Es darf nie
  wie ein eigener Crash aussehen. Solange fährt das Auto von selbst weiter, damit man danach ungestört weiterfährt.
- **Zeitlupe:** nicht bei jedem Treffer, damit man noch zum Fahren kommt **(Vorschlag)**

## Straßen
- **Höhe:** Straßen dürfen übereinander liegen. Verkehr, Polizei, Rennen, Karte und Editor kommen damit zurecht.
- **Details:** Ampeln, abwechslungsreiche Markierungen, Flicken und mehrere Arten von Asphalt. Ampeln blinken nachts gelb.

## Reihenfolge
1. **Prototyp-Karte**, danach fährt der Fahrer Probe
2. Bordsteine, umfahrbare Laternen und Bäume
3. Crash, Schaden und Takedowns: erst die Regeln und Kameras, dann Blech, Scheiben und Räder
4. Zerbrechende Dinge
5. Details der Straßen, vom Fahrer vorgezogen
6. Verkehr und Polizei auf mehreren Ebenen, Editor für Brücken und Tunnel

Der Release mit NativeAOT ist verschoben und gehört nicht mehr zu diesem Meilenstein.

## Abnahme
- Auf dem Prototyp: Der Fahrer will nach 20 Minuten weiterfahren.
- 0 Byte pro Bild und Simulationsschritt, 4K mit mindestens 60 FPS auf High, auch während eines Crashs
