@echo off
setlocal
if "%~2"=="" exit /b 2
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
set "O=%USERPROFILE%\.nuget\packages\microsoft.ml.onnxruntime\1.32.0"
if not exist "%~f1" mkdir "%~f1"
pushd "%~f1" || exit /b 2
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /LD /I "%O%\build\native\include" "%~dp0KaleOnnx.cpp" /link /LIBPATH:"%O%\runtimes\win-x64\native" onnxruntime.lib /OUT:RTKale.dll
if errorlevel 1 exit /b 1
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MD /LD /I "%O%\build\native\include" "%~dp0TinyVocaOnnx.cpp" /link /LIBPATH:"%O%\runtimes\win-x64\native" onnxruntime.lib /OUT:RTTinyVoca.dll
if errorlevel 1 exit /b 1
popd
exit /b 0