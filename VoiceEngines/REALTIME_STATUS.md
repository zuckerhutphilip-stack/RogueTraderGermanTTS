# Echtzeitprüfung

## Ergebnis

XTTS besitzt einen lokalen CUDA-Worker mit FP16-Gewichten. Parler besitzt
einen optionalen CUDA-Worker mit zwischengespeicherter Aufmerksamkeit und
Temperatur 0,6. Beide können Abschnitte während der Synthese abspielen.
Die bisherigen Worker bleiben als Rückfall erhalten. Orpheus und Bark
benutzen weiterhin ihre bisherigen Programme.

| System | Messung | Entscheidung |
|---|---|---|
| XTTS v2 | CPU 218,4 s, CUDA 55,5 s für neun Anfragen | CUDA-Paket lokal bereitgestellt |
| Orpheus | Abschnitt 64 Zeichen 2,04×, 96 Zeichen 1,90× Audiodauer | Weitere Qualitätsprüfung erforderlich |
| Parler | CUDA mit Cache und Temperatur 0,6: 0,61× bei 12 Tests | Lokal eingebunden, Worttreue weiter prüfen |
| Bark | 12 Zeichen 1,67×, 20 Zeichen 2,16× | Keine Änderung |

Die Faktoren sind Rechenzeit geteilt durch Audiodauer, jeweils über die
angegebenen Testfälle summiert. Ein Wert bis 1 bedeutet mindestens
Sprechgeschwindigkeit. Unterschiedliche Abschnittsgrößen können auch die
Audiodauer und den Inhalt verändern. Die Messungen liefen direkt über die
lokalen Worker, ohne Spiel und ohne dessen Grafiklast.

## XTTS

Auf der RTX 4060 wurden drei Sprecher mit jeweils drei Texten geprüft.
Die gewichtete Rechenzeit betrug 1,98× Audiodauer auf CPU und 0,44×
auf CUDA. Die mittlere absolute Laufzeit sank um den Faktor 3,93.
Der Median bis zum ersten Abschnitt lag bei 8,46 s auf CPU und
2,21 s auf CUDA. Modellstart und Textverarbeitung können weitere Zeit
hinzufügen. Die Testausgaben waren unterschiedlich lang.

Die automatische Worterkennung lag bei durchschnittlich 8,9 % Wortfehlern
auf CPU und 8,5 % auf CUDA. Einzelne Stimmen zeigten weiterhin zusätzliche
oder abweichende Wörter. Das Verfahren kann selbst Fehler machen.
Die vollständige Hör- und Ingame-Abnahme steht aus.

Der Mod-Dienst wurde mit drei Profilen geprüft. Die gestreamten PCM-Daten
stimmten jeweils bytegenau mit dem WAV des gleichen Auftrags überein.
Ein weiterer Lauf mit ausgeblendeter CUDA-GPU lieferte für alle drei
Profile die angeforderte Stimme über den CPU-Rückfall.

## Weitere Versuche

- Orpheus mit geändertem Top-k-Sortierverfahren lieferte in sechs
  Vergleichsfällen bytegleiche Audiodaten und keinen stabilen Zeitgewinn.
- Der optionale Orpheus-Cache brach beim ersten Syntheseauftrag ab und
  wurde deshalb nicht aktiviert.
- Der optionale Parler-Cache unter Vulkan erreichte in vier Fällen etwa 0,66 bis 0,68
  Sekunden Rechenzeit pro Audiosekunde. Die automatische Wortprüfung
  ergab jedoch bei mehreren Ausgaben starke Abweichungen. Die Audiodaten
  waren gegenüber dem Standard verschieden. Der Vulkan-Cache bleibt deaktiviert,
  bis Verständlichkeit und Sprecherqualität ausreichend geprüft sind.
- Ein neuer CUDA-Vergleich mit Temperatur 0,6 ergab bei allen vier
  Parler-Profilen und drei Texten zusammen 0,61× Rechenzeit pro Audiozeit.
  Die mittlere automatische Wortfehlerrate lag bei 38,9 %, zuvor unter
  Vulkan bei 39,3 %. Die Ergebnisse einzelner Profile unterscheiden sich.
  Zwei unabhängige Sätze mit vier Profilen ergaben 0,54× und 20,9 %
  gegenüber 2,91× und 33,2 % unter Vulkan. Die Worterkennung ersetzt
  keine Hörprüfung und die Qualität bleibt teilweise unzureichend.
- Parler mit Greedy-Auswahl brach bereits beim Aufwärmtext ab und wurde
  verworfen. CUDA ohne Cache erreichte ungefähr 2,1× Audiodauer.
- Die vier Parler-Profile lieferten im Mod-Sprachdienst die angeforderte
  Profilkennung. Die gestreamten Daten stimmten mit dem WAV überein.
  Ohne sichtbare CUDA-GPU funktionierte der Vulkan-Rückfall für alle vier.
- Orpheus unter CUDA ohne Cache erreichte in vier Tests 1,60×.
  Der CUDA-Cache brach ab. Die automatische Wortprüfung zeigte bei einem
  der beiden Sprecher erhebliche Abweichungen.
- Auch der neuere Vulkan-Build von Orpheus brach mit aktiviertem Cache ab.
- Der Bark-CUDA-Versuch mit zwei Profilen und zwei unabhängigen Sätzen
  benötigte insgesamt etwa 2,35× Audiodauer. Die automatische Wortprüfung
  zeigte weiterhin Abweichungen. Bark bleibt unverändert.
- Eine eingeschränkte Orpheus-Ausgabeschicht scheiterte bei der
  SNAC-Ausgabe. Sie wurde verworfen.
- Bei Bark und Parler wurden CPU-Varianten mit 8 und 16 Threads geprüft.
  Für die kurze Testphrase benötigte Bark auf Vulkan 5,52 s und auf CPU
  9,32 beziehungsweise 9,45 s. Parler benötigte 5,91 s auf Vulkan und
  10,47 beziehungsweise 10,13 s auf CPU. Die Audiodauern unterschieden sich
  bei Parler.
- Zusätzliche Quantisierung und frühere Abschnittstests ergaben keine
  verlässlich nutzbare Echtzeitlösung für die drei Systeme.

## Grenzen und nächster Schritt

Die CUDA-Ausführung braucht freien Grafikspeicher und kann mit dem Spiel
um GPU-Leistung konkurrieren. Bei weniger als 3 GiB freiem CUDA-Speicher
oder einem Fehler vor der ersten ausgegebenen Portion wird auf denselben
CPU-Sprecher zurückgefallen. Ein Fehler während der Wiedergabe wird
protokolliert. Der Spieltest mit gleichzeitiger Grafiklast steht aus.

Vor einer Veröffentlichung müssen CUDA-Weitergabebedingungen und
Modellrechte geprüft sowie Installer und Paketmanifest angepasst werden.
Die Mod-Version wurde beibehalten. Es erfolgte keine Veröffentlichung.

## Messung bei laufendem Spiel (28.12.2026)

Standalone-Tests bei laufendem WH40KRT.exe auf RTX 4060. RTF ist Erzeugungszeit / Audiodauer.

- XTTS CUDA · 9 Proben, RTF 0.694, erste Ausgabe Median 3.64 s; gleiche Proben ohne Spiel RTF 0.440, Median 2.21 s.
- Parler CUDA · 7 Proben, RTF 2.497, erste Ausgabe Median 7.85 s; gleiche Proben ohne Spiel RTF 0.671, Median 2.53 s.
- Bark Vulkan · 4 Proben, RTF 2.908, erste Ausgabe Median 6.02 s.
- Parler vorzeitig wegen Grafikspeicherdruck gestoppt. Orpheus nach dem Start vor einer fertigen Probe aus demselben Grund gestoppt. Bark ohne direkt vergleichbare Leerlaufmessung.
- Während der Messung mindestens 42 MiB freier GPU-Speicher im überwachten Gesamtzeitraum. Der Testwächter stoppte Testprozesse bei anhaltendem Speicherdruck. Keine Änderungen an der installierten Mod für diesen Test.
