# Randkorrektur für Sprachworker

Bei vorhandenen Hörproben wurde der Pegel am ersten und letzten Sample
untersucht. Bei 132 von 414 Proben außerhalb von Piper, PocketKokoro und
Reverb lag mindestens ein Rand über 0,015 Vollaussteuerung. Darunter waren
73 TinyVoca-, 22 MOSS-, 17 Pocket- und 7 XTTS-Proben.

Die Audiobearbeitung blendet solche Ränder bei nicht als ONNX-Modell
bezeichneten Ausgaben über höchstens 5 ms ein beziehungsweise aus.
PocketKokoro und Reverb bleiben unverändert. Die Korrektur verringert den
abrupten Sprung zum Nullpegel. Ob ein hörbares Klicken vorlag, wurde damit
noch nicht nachgewiesen.

Ein lokaler Durchlauf der C#-Bearbeitung prüfte 453 Nicht-Piper-Proben,
einschließlich 39 unveränderter Bypass-Proben. Es gab keine ungültigen
Samplewerte. Der Release-Build hatte 0 Fehler und 2 bekannte Warnungen.
Eine Hörprüfung und ein Spieltest stehen aus. Durchgehendes Rauschen,
falsche Wörter und unnatürliche Betonung werden durch diese kurze
Randkorrektur nicht behoben.

## Starke Gleichspannungsanteile

Bei Anna, Canora Lena, Canora Jonas, Martin und Victoria lag der mittlere
Samplewert betragsmäßig zwischen 0,033 und 0,077 der Vollaussteuerung.
Bei solchen auffälligen Ausgaben entfernt ein 35-Hz-Hochpass den Offset.
Die Bearbeitung greift erst ab einem Mittelwertbetrag von 0,01 und mindestens
12 % des RMS-Pegels. ONNX, PocketKokoro und Reverb bleiben ausgenommen.

Der erneute C#-Durchlauf über 453 Proben bestätigte bei diesen fünf Proben
einen Mittelwert nahe null. Die hörbare Wirkung und die Aussprache müssen
noch geprüft werden.

Zusätzlich wurden mit den installierten Original-Workern für Anna, beide
Canora-Stimmen und Martin je zwei neue Sätze erzeugt. Alle acht Ausgaben
hatten einen auffälligen Mittelwert. Nach der Korrektur lag er bei allen
acht nahe null. Ein Hörvergleich liegt im Arbeitsordner
NichtPiper-Optimierung unter Hoervergleich.html.

## Langsatzprüfung

22 Profile aus 13 Systemen wurden mit zwei langen Warhammer-Sätzen über
den Sprachdienst erzeugt. Alle 44 Anfragen lieferten das angeforderte Profil.
Die Proben sind eine Stichprobe und decken keine vollständige Hörprüfung ab.

Bei Supertonic enthielten zwei von vier Proben längere, nahezu stumme
Abschnitte. Nur dort wurde die Grenze zum Kürzen interner digitaler Stille
von 1,4 auf 0,9 Sekunden gesenkt. Es bleiben mindestens 0,55 Sekunden
erhalten. Markierte Auslassungspunkte und Absätze bleiben ausgenommen.
Die zwei betroffenen Proben wurden jeweils um rund 0,4 Sekunden kürzer.
Die automatische Wortprüfung zeigte bei vier Vergleichspaaren keine
Verschlechterung. Eine subjektive Abnahme steht aus.
