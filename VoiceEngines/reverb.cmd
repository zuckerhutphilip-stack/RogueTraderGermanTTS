@echo off
setlocal
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
set "DEPS=%~f1"
set "LIBROOT=%DEPS%\AudioCpp181"
pushd "%DEPS%\Workers"
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /I "%LIBROOT%\include" "%~dp0Reverb.cpp" /link /LIBPATH:"%LIBROOT%\libs" audiocpp.lib
if errorlevel 1 exit /b 1
popd
