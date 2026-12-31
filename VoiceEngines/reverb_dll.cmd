@echo off
setlocal
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
if not exist "%~f1\include\audiocpp.h" exit /b 2
if not exist "%~f2\." exit /b 3
pushd "%~f2" || exit /b 4
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /LD /I "%~f1\include" "%~dp0ReverbDll.cpp" /link /LIBPATH:"%~f1\libs" audiocpp.lib /OUT:RTReverb.dll
set rc=%errorlevel%
popd
exit /b %rc%
