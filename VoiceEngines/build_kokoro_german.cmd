@echo off
setlocal
if "%~1"=="" exit /b 2
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
if not exist "%~1" mkdir "%~1"
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /Fo"%~1\KokoroGerman.obj" /Fe"%~1\KokoroGerman.exe" "%~dp0KokoroGerman.cpp"
exit /b %errorlevel%
