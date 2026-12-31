@echo off
setlocal
if "%~1"=="" exit /b 2
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
set "ORT=%USERPROFILE%\.nuget\packages\microsoft.ml.onnxruntime\1.32.0"
if not exist "%~f1" mkdir "%~f1"
pushd "%~f1" || exit /b 2
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /LD /I "%ORT%\build\native\include" "%~dp0IpaNative.cpp" "%ORT%\runtimes\win-x64\native\onnxruntime.lib" /link /OUT:RTTinyTTS.dll
if errorlevel 1 exit /b 1
set rc=%errorlevel%
popd
exit /b %rc%
