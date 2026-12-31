@echo off
setlocal
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
if not exist "%~f1\onnxruntime_cxx_api.h" exit /b 2
set "inc=%~f1"
pushd "%~f2" || exit /b 3
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /LD /I "%inc%" "%~dp0BlueV3.cpp" /link /OUT:RTBlue.dll
set rc=%errorlevel%
popd
exit /b %rc%
