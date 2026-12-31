@echo off
setlocal
if "%~4"=="" exit /b 2
if not defined VCToolsInstallDir call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
set "W=%~f1"
set "P=%~f2"
set "B=%~f3"
set "S=%~f4"
if not exist "%B%" mkdir "%B%"
pushd "%B%" || exit /b 2
rem The planner uses unshared memory. MSVC does not implement C11 _Atomic.
powershell -NoProfile -Command "$s=[IO.File]::ReadAllText('%W%\include\wasm-rt.h'); $s=$s.Replace('#if __STDC_VERSION__ >= 201112L','#if 0'); [IO.File]::WriteAllText('%B%\wasm-rt.h',$s)"
if errorlevel 1 exit /b 1
"%W%\bin\wasm2c.exe" --module-name phony "%P%\phony\phony_wasm_bg.wasm" -o phony.c
if errorlevel 1 exit /b 1
"%W%\bin\wasm2c.exe" --module-name nrmlz "%P%\nrmlz\nrmlz_wasm_bg.wasm" -o nrmlz.c
if errorlevel 1 exit /b 1
cl /nologo /TC /std:c11 /O1 /bigobj /MT /c /DWASM_RT_MEMCHECK_BOUNDS_CHECK=1 /I "%S%" /I "%B%" /I "%W%\include" /I "%W%\share\wabt\wasm2c" phony.c nrmlz.c "%W%\share\wabt\wasm2c\wasm-rt-impl.c" "%W%\share\wabt\wasm2c\wasm-rt-mem-impl.c" "%W%\share\wabt\wasm2c\wasm-rt-exceptions-impl.c"
if errorlevel 1 exit /b 1
cl /nologo /utf-8 /std:c++17 /EHsc /O2 /MT /LD /DWASM_RT_MEMCHECK_BOUNDS_CHECK=1 /I "%S%" /I "%B%" /I "%W%\include" /I "%W%\share\wabt\wasm2c" "%~dp0KalePlannerNative.cpp" phony.obj nrmlz.obj wasm-rt-impl.obj wasm-rt-mem-impl.obj wasm-rt-exceptions-impl.obj /link /OUT:RTKalePlanner.dll
set rc=%errorlevel%
popd
exit /b %rc%