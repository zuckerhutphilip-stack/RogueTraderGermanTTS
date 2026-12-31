@echo off
setlocal
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
set "DEPS=%~f1"
pushd "%DEPS%\Workers"
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /bigobj /MD /I "%DEPS%\torchcpu\torch\include" /I "%DEPS%\torchcpu\torch\include\torch\csrc\api\include" "%~dp0Kale.cpp" /link /LIBPATH:"%DEPS%\torchcpu\torch\lib" torch.lib torch_cpu.lib c10.lib
if errorlevel 1 exit /b 1
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /bigobj /MD /I "%DEPS%\torchcpu\torch\include" /I "%DEPS%\torchcpu\torch\include\torch\csrc\api\include" "%~dp0Akin.cpp" /link /LIBPATH:"%DEPS%\torchcpu\torch\lib" torch.lib torch_cpu.lib c10.lib
if errorlevel 1 exit /b 1
popd
