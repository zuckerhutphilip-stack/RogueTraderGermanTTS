@echo off
setlocal
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
set "T=%~f1\torchcpu\torch"
pushd "%~f2" || exit /b 2
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /bigobj /MD /LD /I "%T%\include" /I "%T%\include\torch\csrc\api\include" "%~dp0TinyNative.cpp" /link /LIBPATH:"%T%\lib" torch.lib torch_cpu.lib c10.lib /OUT:RTTinyVoca.dll
set rc=%errorlevel%
popd
exit /b %rc%
