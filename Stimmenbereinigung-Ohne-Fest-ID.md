# Bereinigung der Sprachsysteme ohne feste Zuordnung

XTTS, Qwen, Anna und Piper wurden aus der aktiven Mod entfernt. Die Prüfung
der gespeicherten Zuordnungen ergab für diese Systeme keine festen Profile.
Piper war bisher als technischer Rückfall vorgesehen. Dafür wird jetzt
pocket_rafael verwendet. Der Standarderzähler bleibt Reverb männlich.

## Ergebnis

- 736 Dateien aus der aktiven Mod entfernt
- 8.077.394.358 Byte logische Dateigröße entfernt (7,52 GiB)
- 4.063 gespeicherte Zuordnungen unverändert
- 185 ladbare Profile, davon 159 in den gespeicherten Zuordnungen verwendet
- 8 Sprachsysteme verbleiben
- Keine fehlenden Zuordnungen beim Laden der tatsächlichen Mod-Daten

Die entfernten Dateien wurden vorab in der bestehenden Projektsicherung
gesichert. Die großen Dateien sind dort über NTFS-Hardlinks erhalten.
Die logische Entfernung entspricht deshalb keiner entsprechenden Freigabe
von SSD-Speicher. Die Sicherung bleibt bis zur ausdrücklichen Freigabe erhalten.

## Prüfung

Der Windows-Release-Build lief mit 0 Fehlern und 3 Warnungen durch.
Die Warnungen betreffen Referenzkonflikte. Beim vorherigen Restore konnte
die NuGet-Sicherheitsabfrage außerdem nicht erreicht werden.

Je ein Sprachbeispiel mit BlueTTS, Scylla’s Band, TinyTTS, TinyVoca,
Kale, Reverb, Pocket und PocketKokoro lieferte gültige, nicht stumme
Audiodaten. Die Prüfung bestätigt die technische Ausgabe. Eine Hörbewertung
und ein Test im Spiel stehen noch aus.

Der Paketbau und die Paketprüfung schließen die entfernten Systeme aus.
Es wurde kein neues Veröffentlichungspaket gebaut oder veröffentlicht.

## Nächster Schritt

Im Spiel einen Dialog und die Erzählerausgabe prüfen, einschließlich eines
Rückfalls bei einem nicht verfügbaren Sprachsystem.
