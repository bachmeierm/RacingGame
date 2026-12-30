# Nightshift (Arbeitstitel) – Game Design Dokument v0.1

Status: erste Fassung, alles darf sich ändern. **(Vorschlag)** = noch nicht entschieden.

## Vision
Arcade-Rennspiel in einer offenen Küstenstadt bei Nacht. Du kommst mit einem alten Wagen an und holst dir Revier für Revier die Stadt.

Leitsätze:
1. Tempo vor Realismus
2. Jede Fahrt lohnt sich, auch ohne Event
3. Risiko ist deine Wahl

## Vorbilder
| Bereich | Vorbild |
|---|---|
| Open World, Reviere, Bosse, Canyon-Duelle | NFS Carbon |
| Polizei | NFS Carbon, NFS Most Wanted |
| Fahrgefühl | Forza Horizon (griffig, verzeihend) |
| Tuning | NFS Underground |
| Schaden, Sandbox | Burnout Paradise |

Alle Namen, Autos, Figuren und Assets sind eigene oder lizenziert. Keine echten Marken.

## Core Loop (Vorschlag)
Garage → freie Fahrt → Events (Geld, Respekt) → Heat steigt → weiterfahren (höherer Multiplikator) oder heimfahren und sichern. Bei Festnahme ist die Beute der Nacht weg.

## Welt
```
              NORD-CANYON
                   |
 KÜSTE ────────  CITY  ──────── OST-CANYON
                   |
              SÜD-CANYON
```
- **Stil:** Mittelmeer-Küstenstadt bei Nacht, Neon, nasser und spiegelnder Asphalt. Das Süd-Viertel besteht aus
  Minivierteln mit eigenem Look: Neon-Allee, Altstadt, Promenade, Hafen und Villenhang, ab Meilenstein 4 auch Chinatown
  und Universität. Jedes hat eigene Straßenformen und Wahrzeichen.
- **Straßen:** Kurven, die Spaß machen, statt eines Rasters. Jede Straße hat einen Namen.
- **City:** Neon-Zentrum, Altstadtgassen, Abkürzungen, Sprünge
- **Küste (West):** Hafen, Promenade
- **Nord:** Wald, enge Haarnadeln, technisch
- **Ost:** Steinbruch, breit, schnell, Sprünge
- **Süd:** Serpentinen über dem Meer, Finale
- **Vororte:** Übergang zwischen City und Canyons
- **Größe (Vorschlag):** rund 12 × 12 km einschließlich Meer, davon etwa 5 × 5 km Stadt mit mehreren Vierteln. Mit
  150 km/h dauert die Durchquerung rund fünf Minuten. Gebaut wird von innen nach außen, die Technik erlaubt mehr.
- Keine Ladebildschirme, Laden in Kacheln

## Reviere und Bosse
Wie in NFS Carbon besitzen die Bosse Stadtviertel. Vororte und Canyons gehören niemandem. Jeder Boss trägt seine
Duelle in einem Canyon nahe seinem Viertel aus.

Besetzung **(Vorschlag)**, die Reviere sind die Viertel in der jeweiligen Himmelsrichtung:
| Revier | Boss | Stil |
|---|---|---|
| Hafen | Rosa „Anvil“ Brandt | rammt, schweres Muscle Car |
| Nord | Jin „Ghost“ Arakawa | Drift, fährt ohne Licht |
| Ost | Nico Ferraz | Nitro, schummelt |
| Süd | Mara | alte Partnerin, Canyon-Spezialistin |
| City (Finale) | Viktor Sand | Supersportwagen, hat Teile der Polizei gekauft |

Entschieden ist Mara: Sie besitzt das Süd-Viertel und ist der erste Boss, in Meilenstein 3.

Das Viertel eines Bosses besteht aus Zonen, im Süden sind es die Miniviertel. Wer die Rennen einer Zone gewinnt,
übernimmt sie. Gehören dir genug Zonen, kannst du den Boss herausfordern **(Vorschlag)**. Er muss zuerst in einem
Rennen in der Stadt geschlagen werden, erst danach folgt das Duell im Canyon. Die Karte zeigt, was wem gehört.

Besiegte Bosse können der Crew beitreten (Blocker, Scout, Fixer).

## Events
- Zuerst: Canyon-Duell mit zwei Runden (verfolgen, dann führen). Es entsteht als Erstes, denn trägt das Duell, trägt
  das Spiel.
- Danach: Sprint, Rundkurs, Kontrollpunkt und Drift, wie in NFS Carbon
- Später: Flucht, Takedown

## Polizei
| Heat | Verhalten |
|---|---|
| 1 | ein Verfolger |
| 2 | mehrere Wagen, rammen |
| 3 | Straßensperren |
| 4 | Nagelbänder, SUVs, Einkesseln |
| 5 | Helikopter, koordinierte Manöver |

Auslöser: Eine Streife sieht Raserei oder Rammen. Streifenwagen lassen sich zerstören, das erhöht den Heat. Wer
gefasst wird, verliert Geld und Respekt dieser Nacht. Sicher sind sie erst am Unterschlupf.

Regeln: nichts erscheint im Sichtfeld, Sperren werden per Funk angekündigt, Entkommen durch Sichtkontakt abbrechen und abtauchen.

Startwerte für die erste Verfolgung, später einstellbar:
- **Gefasst:** Der Spieler steht drei Sekunden fast still, und ein Verfolger ist direkt daneben.
- **Entkommen:** Der Abstand beträgt lange genug mehr als 200 m: 20 Sekunden bei Heat 1, je Stufe 15 mehr. Je mehr Heat,
  desto länger. In einem Versteck geht es viermal so schnell, damit sich der Weg dorthin lohnt.

## Fahrphysik
Arcade mit Gewicht, Drift, Boost. Controller zuerst.

Der Boost lädt sich durch riskantes Fahren auf, wie in Burnout Paradise und NFS Hot Pursuit:
- sehr hohes Tempo
- Drift
- Fahren im Gegenverkehr
- Beinahe-Unfälle
- Windschatten

## Tuning
Leistung steht im Mittelpunkt: Motor, Turbo, Getriebe, Reifen, Bremsen, Fahrwerk und Boost. Neue Stufen schaltet man mit
Rennen frei. Dazu kommen Farbe, Felgen, Spoiler und Hauben, später ganze Bodykits und Vinyls. Getunt wird in einer
Werkstatt, in die man hineinfährt. Die Kamera schwingt wie in NFS Carbon zu dem Teil, das man auswählt, schnell und
befriedigend.

## HUD und Menüs
Sauber und modern, aber nicht steril, mit dem Gefühl der Rennspiele der 90er, 2000er und 2010er.

## Schaden
Zuerst Kratzer, Funken, Crash-Kamera. Später Verformung und abfallende Teile. Schaden macht das Auto nicht schlechter,
sammelt sich aber an. Die Werkstatt repariert ihn vorerst kostenlos. Bei Totalschaden sind Geld und Respekt dieser Nacht
verloren wie bei einer Festnahme.

## Technik
- C#, Vulkan über Silk.NET, eigener Code in diesem Repo (PlanetEngine nur als Referenz), eigene RHI
- Physik: eigene Lösung, zugeschnitten auf Autos
- Audio: OpenAL Soft, alle Geräusche berechnet
- Editor im Spiel (Dear ImGui): Straßen-Splines, Events, Speichern als JSON
- Fester Physik-Zeitschritt, datengetriebene Inhalte, keine Allokationen im Frame-Loop

## Meilensteine
1. **Testfahrt:** Kasten auf vier Rädern, Controller, flaches Gelände
2. **Canyon-Duell:** eine Canyon-Strecke mit Gelände und Editor, ein Gegner, Nachtstimmung
3. **Vertical Slice:** Süd-Viertel mit Kreuzungen und dünnem Verkehr, Sound, Polizei bis Heat 4, Mara als
   Boss
4. **Stadt und Garage:** Karte und HUD, Straßen mit Kurven, mehr Abwechslung in der Stadt, Geld, Garage und Tuning
5. **Ausbau:** Küste, Nord, Ost, alle Bosse, Story. Wird vor Beginn weiter aufgeteilt.

## Vorerst nicht
Multiplayer, Filmsequenzen, Tag-Nacht-Wechsel, echte Fahrzeugmarken.

## Offene Fragen
- Nur für dich oder später veröffentlichen? (Vorschlag: für dich, lizenzsauber)
- Reviere: In welchen Canyons finden die Duelle für Hafen und City statt? Beide grenzen an keinen eigenen Canyon.
- Zivilverkehr: In Meilenstein 3 dünn und nur im Süd-Viertel. Wie dicht wird er danach?
- Multiplayer irgendwann? (Vorschlag: nein)
- Endgültiger Titel
