# Sprachvorbereitung im Gebiet

Die Vorbereitung beginnt nach dem Laden des Gebiets und frühestens eine Sekunde später. Wartet das Spiel auf die Eingabe zum Betreten, kann die Vorbereitung bereits im Ladebildschirm laufen. Der Knopf bleibt jederzeit nutzbar. Nach dem Betreten zeigt eine unabhängige Anzeige oben im Spiel den weiteren Fortschritt. Beim Verlassen des Gebiets werden Aufträge abgebrochen und der Sprachcache geleert.

Während der Suche zeigt der Balken eine Bewegung ohne Prozentwert. Danach zählt er die bearbeiteten, erkannten Texte einschließlich fehlgeschlagener Versuche. Die Anzeige nennt Fehler und eine Pause an der Cachegrenze. Nach Abschluss verschwindet sie im Spiel nach acht Sekunden. Die Zahl erfasst zugängliche Texte, keine Garantie für sämtliche Gebietsdialoge oder dauerhaft im Cache gehaltene Audiodateien.

Texte von Weltobjekten und Dialogzeilen ohne zugeordneten Figurensprecher in Weltinteraktionen erhalten automatisch die Erzählerstimme. Ausdrücklich zugeordnete Figuren behalten ihre Stimmen. Für diese Erzählertexte gelten Lautstärke und Tempo der Dialoge.

## Reihenfolge

1. Zwischensequenzen und ihre Dialoge
2. Weltinteraktionen innerhalb von 20 Metern
3. Dialoge von Figuren innerhalb von 20 Metern
4. Weitere erreichbare Dialogreferenzen und Verzweigungen
5. Erkannte optionale Äußerungen bei Annäherung

Die Entfernung wird regelmäßig erneut geprüft. Laufende wichtige Sprachausgabe erhält Vorrang. Die Vorbereitung nutzt den vorhandenen adaptiven Cache und pausiert bei 90 % Auslastung. Bedingungen und Spielaktionen werden beim Lesen der Referenzen nicht ausgeführt.

## Grenzen und Prüfung

Erfasst werden Referenzen aus geladenen Szenen, unterstützten Interaktionen, Dialogen, Skriptzonen und Zwischensequenzen. Dynamisch ermittelte Sprecher und Texte ohne sicher auflösbare Zuordnung werden übersprungen. Nicht alle Spielaktionen und Szenenformen sind abgedeckt. Bei Start einer Zwischensequenz werden ihre zugänglichen Referenzen zusätzlich aufgenommen.

Der Release-Build wurde erfolgreich erstellt. Die installierte DLL wurde nach Sicherung der vorherigen Version anhand der SHA256-Prüfsumme verifiziert. Die Prüfung im Spiel steht noch aus. Im Mod-Protokoll erscheinen Meldungen mit `[AREA-WARM]` über Start, Fortschritt, Cachegrenze und Abschluss. `[AREA-WARM-ERROR]` weist auf einen Abbruch der Vorbereitung hin.

Für den Spieltest nach einem Gebietswechsel die Ladezeit und den Beginn einer Zwischensequenz sowie einer nahen Weltinteraktion vergleichen. Auch prüfen, ob beim Wechsel in ein weiteres Gebiet die Vorbereitung neu startet.

## Korrekturen zur Dialogreihenfolge und Vorbereitung

Erkannte Weltinteraktionen warten mit der Ausgabe auf laufende wichtige Sprache und auf die Vorbereitung eines geöffneten Dialogsatzes. Mehrere Weltinteraktionen werden in Anforderungsreihenfolge behandelt. Beim Gebietswechsel werden ausstehende Bark-Ausgaben verworfen.

Figurengebundene Dialogreferenzen behalten beim Erfassen ihren Besitzer. Die Anzeige zählt weiterhin nur erkannte Vorbereitungseinträge. Lange Dialogzeilen können am ersten vollständigen Satz aufgeteilt werden, damit die weitere Ausgabe während der Wiedergabe vorbereitet wird. `[DIALOG-WAIT-DONE]` protokolliert die Wartezeit und `[DIALOG-WARM-HIT]` unterscheidet fertige von noch laufenden Vorbereitungen.

Für die Sprachausgabe werden alleinstehendes „Vox“ und Wortverbindungen als „Woks“ vorbereitet. Abgesetzte Gedankenstriche werden als kurze Interpunktion weitergegeben. Der sichtbare Spieltext bleibt unverändert.

Release-Build erfolgreich mit 0 Fehlern und 3 Warnungen. Die Aussprachevorbereitung wurde mit drei Textfällen geprüft. Die installierte DLL wurde nach Sicherung ersetzt und per SHA256 verglichen. Die Wiedergabe im Spiel und die tatsächliche Aussprache sind noch zu prüfen.

## Prioritäten und Cache-Anzeige

Die Wiedergabe prüft die Priorität vor dem Start. Zwischensequenzen haben Vorrang vor Figurendialogen, danach folgen Erzählertexte von Weltinteraktionen, spontane Äußerungen und Kampf- beziehungsweise Bewegungskommentare. Eine höhere Priorität beendet niedrigere Mod-Ausgaben. Gleichrangige Ausgaben werden nicht überlagert. Erkannte Interaktionssprecher erhalten Dialogpriorität.

Die Gebietsanzeige zählt unterschiedliche erkannte Texte mit Sprecher und Kategorie. Ein Text zählt als im Cache, wenn alle vorbereiteten Abschnitte noch im Audiocache liegen. Nicht auflösbare oder nicht unterstützte Spielreferenzen können fehlen. Die Anzeige prüft die Cache-Belegung regelmäßig und berücksichtigt Verdrängung.

„Vox“ wird als deutsches /vɔks/ vorbereitet. TinyTTS und Anna erhalten die Lautschrift direkt, andere Systeme die Schreibweise „Woks“. Die akustische Wirkung und die Prioritätswechsel müssen im Spiel geprüft werden.
