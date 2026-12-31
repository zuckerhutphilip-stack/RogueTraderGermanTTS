@echo off
setlocal
if "%~1"=="" exit /b 2
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
set "ORT=%USERPROFILE%\.nuget\packages\microsoft.ml.onnxruntime\1.32.0"
set "OUT=%~f1"
if not exist "%OUT%" mkdir "%OUT%"
pushd "%OUT%"
if errorlevel 1 exit /b 1
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /I "%ORT%\build\native\include" /Fe:TinyTTSIpa.exe "%~dp0TinyTTS.cpp" "%ORT%\runtimes\win-x64\native\onnxruntime.lib"
if errorlevel 1 exit /b 1
copy /Y "%ORT%\runtimes\win-x64\native\onnxruntime.dll" . >nul
if errorlevel 1 exit /b 1
copy /Y "%ORT%\runtimes\win-x64\native\onnxruntime_providers_shared.dll" . >nul
if errorlevel 1 exit /b 1
popd
