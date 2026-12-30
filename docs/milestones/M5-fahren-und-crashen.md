# Meilenstein 5: Eine Straße, die Spaß macht, und Crashs, die wehtun

Status: Prototyp-Karte, Bordsteine, umfahrbare Laternen und kleine Bäume sind gebaut, das Urteil des
Fahrers steht aus. NativeAOT wartet auf die Visual Studio Build Tools. Alles ab Schritt 3 braucht noch seine Freigabe. **(Vorschlag)** = noch nicht entschieden.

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
- **Bild:** Blech verformt sich, Scheiben reißen und zerbersten, Räder werden eingedrückt, drehen durch oder fliegen weg.
- **Schaden bleibt:** Jeder Crash erhöht ihn, und man sieht ihn dem Auto deutlich an. Nur die Werkstatt repariert ihn.
- **Totalschaden:** Bei vollem Schaden ist das Auto kaputt und der Respekt der Nacht verloren.
- **Canyon:** Auch durch Totalschaden verliert man ein Duell. Der Abgrund entscheidet weiterhin sofort.
- **Offen:** Ob Schaden das Auto langsamer macht. Empfehlung: nein, sonst wird aus einem Fehler eine Abwärtsspirale.
  Was eine Reparatur kostet. Ob das Geld der Nacht bei Totalschaden auch weg ist.

## Straßen
- **Höhe:** Straßen dürfen übereinander liegen. Verkehr, Polizei, Rennen, Karte und Editor kommen damit zurecht.
- **Details:** Ampeln, abwechslungsreiche Markierungen, Flicken und mehrere Arten von Asphalt.

## Reihenfolge
1. **Prototyp-Karte**, danach fährt der Fahrer Probe
2. Bordsteine, umfahrbare Laternen und Bäume, Release mit NativeAOT
3. Zerbrechende Dinge
4. Crash und Schaden
5. Verkehr und Polizei auf mehreren Ebenen, Editor für Brücken und Tunnel
6. Details der Straßen

## Abnahme
- Auf dem Prototyp: Der Fahrer will nach 20 Minuten weiterfahren.
- 0 Byte pro Bild und Simulationsschritt, 4K mit mindestens 60 FPS auf High, auch während eines Crashs
