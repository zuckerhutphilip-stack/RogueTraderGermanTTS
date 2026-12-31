# Auswahl der Sprachsysteme

Auswertung vom 28.12.2026. „Ausgabe gezielt optimieren“ gilt als bestanden für die weitere Entwicklung. Die Entscheidung bezieht sich auf die getestete Anbindung und repräsentative Profile.

| System oder Modell | Testergebnis | Entscheidung |
|---|---|---|
| de_DE-audio_book-medium.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-eva_k-x_low.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-glados-high.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-glados-turret-high.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-jarvis-high.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-karlsson-low.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-kerstin-medium.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-lila_hokuspokus-high.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-mls-medium.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-pavoque-low.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-ramona-low.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| de_DE-thorsten-high.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| dii_de-DE.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| mio_tts_v1.onnx | Hörprüfung ohne überzeugende Verbesserung | Entfernt |
| miro_de-DE.onnx | Geschwindigkeit geeignet | Weiterverwenden |
| akinvox.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| anna.engine | Geschwindigkeit geeignet | Weiterverwenden |
| bark.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| bluetts.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| canora.engine | Geschwindigkeit geeignet | Wegen Hörqualität entfernt |
| chatterbox.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| css.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| humaneness.engine | Technischer Fehler | Ausgeschlossen |
| kale.engine | Geschwindigkeit geeignet | Weiterverwenden |
| kani.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| kantodel.engine | Nach Hör- und Pausentests entfernt | Ausgeschlossen |
| kittentts.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| kokorode.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| kugel.engine | Grafikspeicher nicht verfügbar | Ausgeschlossen |
| libra-tts.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| mailabs.engine | Geschwindigkeit geeignet | Weiterverwenden |
| martin.engine | Nach Hörbewertung entfernt | Ausgeschlossen |
| ming.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| moss.engine | Grafikspeicher nicht verfügbar | Ausgeschlossen |
| omnivoice.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| orpheus.engine | Grafikspeicher nicht verfügbar | Ausgeschlossen |
| orpheussynth.engine | Technischer Fehler | Ausgeschlossen |
| parler.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| phonon.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| pocket.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| pocketkokoro.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| qwen.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| reverb.engine | Geschwindigkeit geeignet | Weiterverwenden |
| scyllasband.engine | Geschwindigkeit geeignet | Weiterverwenden |
| supertonic.engine | Nach Hör- und Pausentests entfernt | Ausgeschlossen |
| tinytts.engine | Geschwindigkeit geeignet | Weiterverwenden |
| tinyvoca.engine | Geschwindigkeit geeignet | Weiterverwenden |
| victoria.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| voxcpm.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| voxtral.engine | In dieser Anbindung zu langsam | Ausgeschlossen |
| xtts.engine | Ausgabe gezielt optimieren | Weiterverwenden |
| zonos.engine | Technischer Fehler | Ausgeschlossen |

## Umfang und Grenzen

35 von 53 Modellgruppen bleiben für die weitere Entwicklung zugelassen, davon 10 mit gezieltem Optimierungsbedarf. 18 Gruppen sind ausgeschlossen. BlueTTS, Scylla’s Band und Sopro waren nur in der Testumgebung vorhanden. Ihre Zulassung installiert sie noch nicht.

Die Geschwindigkeitsprüfung verwendete repräsentative Profile. Die Wortprüfung bewertet erzeugte Proben automatisch. Klang, Emotionen und die Funktion aller Einzelprofile sind damit noch nicht vollständig bestätigt. Pausen wurden aus Einzelzeiten geschätzt.

## Bereinigung

Ausgeschlossene aktive Laufzeitverzeichnisse und zugehörige separate Modelldaten wurden in die Sicherung unter Desktop/Neuer Ordner/RT119_V20_Staging/Auswahl_Sprachsysteme_20261228 verschoben. Gemeinsam genutzte Daten bleiben erhalten. Die Quellcode-Registrierung und Paketvorbereitung wurden angepasst. Die installierte DLL wurde bei dieser Bereinigung beibehalten.

Der Release-Build war mit 0 Fehlern und 2 Referenzwarnungen erfolgreich. Thorsten, MLS und Supertonic erzeugten mit der installierten DLL sowie dem neuen Build jeweils eine Sprachprobe. Eine vollständige Ingame-Abnahme steht aus.

Kantodel und Supertonic wurden auf Nutzerwunsch entfernt. Die frühere Auswertung und die gesicherten Laufzeitdateien bleiben als Nachweis erhalten.
