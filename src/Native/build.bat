@echo off
setlocal enabledelayedexpansion
cd /d "%~dp0"
set "VCVARS="
for %%v in (2022 18) do for %%e in (BuildTools Community Professional Enterprise) do (
  if exist "C:\Program Files\Microsoft Visual Studio\%%v\%%e\VC\Auxiliary\Build\vcvars64.bat" set "VCVARS=C:\Program Files\Microsoft Visual Studio\%%v\%%e\VC\Auxiliary\Build\vcvars64.bat"
  if exist "C:\Program Files (x86)\Microsoft Visual Studio\%%v\%%e\VC\Auxiliary\Build\vcvars64.bat" set "VCVARS=C:\Program Files (x86)\Microsoft Visual Studio\%%v\%%e\VC\Auxiliary\Build\vcvars64.bat"
)
if not defined VCVARS (echo Visual Studio with C++ was not found & exit /b 1)
call "!VCVARS!" >nul || exit /b 1
if not exist out mkdir out
ml64 /nologo /c /Fo out\version_stubs.obj version_stubs.asm || exit /b 1
cl /nologo /O2 /MT /W4 /WX /EHs-c- /GS /std:c++17 /c /Foout\native.obj native.cpp || exit /b 1
link /nologo /DLL /MACHINE:X64 /DEF:version.def /OUT:out\CottonTrainer.Native.dll out\native.obj out\version_stubs.obj kernel32.lib || exit /b 1
echo OK out\CottonTrainer.Native.dll
