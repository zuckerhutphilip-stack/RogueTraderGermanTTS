@echo off
setlocal
if "%~2"=="" exit /b 2
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
set "T=%~f1"
if not exist "%~f2" mkdir "%~f2"
pushd "%~f2" || exit /b 2
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /bigobj /MD /LD /I "%T%\include" /I "%T%\include\torch\csrc\api\include" "%~dp0KaleNative.cpp" /link /LIBPATH:"%T%\lib" torch.lib torch_cpu.lib c10.lib user32.lib /OUT:RTKale.dll
set rc=%errorlevel%
popd
exit /b %rc%
