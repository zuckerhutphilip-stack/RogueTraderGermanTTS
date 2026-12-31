# Veröffentlichung 1.0.0

Voraussetzungen sind Windows x64, .NET, Python 3.11 oder neuer, Visual Studio
Build Tools mit C++ und Inno Setup 7. Spielassemblies werden nur lokal beim
Kompilieren referenziert und gehören nicht in die Pakete.

## Mod bauen

```powershell
dotnet build RogueTraderGermanTTS.csproj -c Release
cmd /c VoiceEngines\build_onnx_voices.cmd C:\Build\RtOnnx unused
```

Der zweite Befehl nutzt das NuGet-Paket Microsoft.ML.OnnxRuntime 1.32.0 im
lokalen Paketcache. Die Modellgewichte müssen aus einer berechtigten lokalen
Installation stammen. Die Exportprogramme für Kale und TinyVoca liegen unter
VoiceEngines. Sie benötigen die jeweiligen Originalquellen, Konfigurationen,
PyTorch und ONNX als Entwicklungsabhängigkeiten.

## Paket erstellen

Das Paket baut auf einer vollständigen lokalen Mod-Installation auf. Ein neues
Ausgabeverzeichnis auf demselben NTFS-Laufwerk verwenden. Die Dateien im
Staging können Hardlinks zu lokalen Laufzeitdateien sein und dürfen nicht
direkt verändert werden.

```powershell
$ort = "$env:USERPROFILE\.nuget\packages\microsoft.ml.onnxruntime\1.32.0\runtimes\win-x64\native"
python Installer/build_release.py --installed $Mod --build .\bin\Release\netstandard2.1\RogueTraderGermanTTS.dll --output $Release --native-reverb $ReverbDll --native-blue $BlueDir --native-tiny $TinyDll --native-pocket $PocketDll --native-kale $KaleDll --native-kale-planner $KalePlannerDll --native-ipa $IpaDir --kale-onnx $KaleOnnx --tinyvoca-onnx $TinyOnnx --onnx-runtime $ort
python Installer/package_zip.py "$Release/staging/RogueTraderGermanTTS" "$Release/Output/RogueTraderGermanTTS_1.0.0_Manuell.zip"
& $ISCC "/DSourceFolder=$Release/staging/RogueTraderGermanTTS" "/O$Release/Installer" Installer/Setup.iss
python Installer/verify_release.py "$Release/staging/RogueTraderGermanTTS" --zip "$Release/Output/RogueTraderGermanTTS_1.0.0_Manuell.zip" --full-zip-test
```

Für GitHub können das manuelle ZIP und sämtliche Installer-Bestandteile
einzeln hochgeladen werden. Große Dateien lassen sich mit
package_github.py in nummerierte Teile verpacken. Die beigefügte Prüfsummenliste
dient zur Kontrolle nach dem Download.
Der deutsche Kale-Planer läuft als RTKalePlanner.dll. Die ursprünglichen
Sprachdaten bleiben erhalten. Die Bibliothek wird mit
VoiceEngines/build_kale_planner.cmd aus den Entwicklungsquellen erstellt.
Node, JavaScript und WebAssembly werden zur Laufzeit nicht benötigt.