@echo off
setlocal
if "%~1"=="" exit /b 2
set "DEPS=%~f1"
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
if not exist "%DEPS%\Workers" mkdir "%DEPS%\Workers"
pushd "%DEPS%\Workers"
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /Fe:Victoria.exe /I "%DEPS%\legacy\sherpa_onnx\include" "%~dp0Sherpa.cpp" "%DEPS%\legacy\sherpa_onnx\lib\sherpa-onnx-c-api.lib"
if errorlevel 1 exit /b 1
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /bigobj /MD /I "%DEPS%\torchcpu\torch\include" /I "%DEPS%\torchcpu\torch\include\torch\csrc\api\include" "%~dp0TinyVoca.cpp" /link /LIBPATH:"%DEPS%\torchcpu\torch\lib" torch.lib torch_cpu.lib c10.lib
if errorlevel 1 exit /b 1
popd
