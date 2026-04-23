@echo off
setlocal

echo [INFO] Detecting architecture...
echo [INFO] Architecture detected: %PROCESSOR_ARCHITECTURE%

:: 1. Find Visual Studio (Insiders/Preview)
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

:: 2. Initialize environment
set "VCVARS_PATH=%VS_PATH%\VC\Auxiliary\Build\vcvarsall.bat"
if exist "%VCVARS_PATH%" (
    echo [INFO] Initializing Visual Studio environment...
    call "%VCVARS_PATH%" arm64
) else (
    echo [ERROR] Could not find vcvarsall.bat at "%VCVARS_PATH%".
    exit /b 1
)

:: Check architecture to disable MATLAB on ARM64
if /I "%PROCESSOR_ARCHITECTURE%"=="ARM64" (
    echo [WARNING] ARM64 detected. MATLAB Runtime is not supported on this architecture.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
) else (
    :: If running on an x64 machine, leave MATLAB enabled (or set to ON)
    set MATLAB_FLAG=-DUSE_MATLAB=ON
)

:: Using 'errorlevel 1' instead of %errorlevel% avoids delayed expansion bugs
if errorlevel 1 (
    echo [ERROR] Could not find or load vcvarsall.bat. Please verify your VS 2026 installation path.
    exit /b 1
)

:ConfigureCMake
echo [INFO] Configuring CMake...

:: Completely purge the build directory to avoid GCC vs MSVC cache conflicts
if exist build (
    echo [INFO] Purging old build directory...
    rmdir /s /q build
)

:: Run CMake with explicit MSVC compilers and the MATLAB toggle
cmake -G Ninja -DCMAKE_C_COMPILER=cl -DCMAKE_CXX_COMPILER=cl %MATLAB_FLAG% -S . -B build
if errorlevel 1 (
    echo [ERROR] CMake configuration failed.
    exit /b 1
)

echo [INFO] Building project...
cmake --build build --config Release
if errorlevel 1 (
    echo [ERROR] Build failed.
    exit /b 1
)

echo [SUCCESS] Build completed.