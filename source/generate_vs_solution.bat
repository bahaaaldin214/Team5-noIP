@echo off
setlocal

REM Script to generate a build environment using Ninja Multi-Config
REM This is more reliable on ARM64 for cross-compiling x64 than the VS generator.

echo [INFO] Detecting architecture...
echo [INFO] Architecture detected: %PROCESSOR_ARCHITECTURE%

REM 1. Find Visual Studio (Insiders/Preview)
set "VS_PATH="
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" set "VSWHERE=%ProgramFiles%\Microsoft Visual Studio\Installer\vswhere.exe"

if exist "%VSWHERE%" (
    echo [INFO] Searching for Visual Studio installation...
    "%VSWHERE%" -latest -products * -prerelease -property installationPath > "%TEMP%\vs_path.txt"
    set /p VS_PATH=<"%TEMP%\vs_path.txt"
    del "%TEMP%\vs_path.txt"
)

if not defined VS_PATH (
    echo [ERROR] Visual Studio not found.
    exit /b 1
)

echo [INFO] Using Visual Studio at: "%VS_PATH%"

REM 2. Initialize cross-compilation environment (ARM64 host -> x64 target)
set "VCVARS_PATH=%VS_PATH%\VC\Auxiliary\Build\vcvarsall.bat"
if exist "%VCVARS_PATH%" (
    echo [INFO] Initializing environment (arm64_x64^)...
    call "%VCVARS_PATH%" arm64_x64
) else (
    echo [ERROR] vcvarsall.bat not found at "%VCVARS_PATH%"
    exit /b 1
)

REM 3. Configure CMake with Ninja Multi-Config
set "MATLAB_FLAG=-DUSE_MATLAB=OFF"

if exist build_ninja (
    echo [INFO] Cleaning build_ninja directory...
    rmdir /s /q build_ninja
)

echo [INFO] Generating build system with Ninja Multi-Config...
cmake -G "Ninja Multi-Config" ^
      -DCMAKE_C_COMPILER=cl ^
      -DCMAKE_CXX_COMPILER=cl ^
      %MATLAB_FLAG% ^
      -S . -B build_ninja

if %errorlevel% neq 0 (
    echo [ERROR] CMake configuration failed.
    exit /b 1
)

echo [SUCCESS] Build system generated in 'build_ninja' folder.
echo [INFO] To build Release: cmake --build build_ninja --config Release
echo [INFO] To build Debug:   cmake --build build_ninja --config Debug
