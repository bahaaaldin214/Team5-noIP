@echo off
setlocal

echo [INFO] Detecting architecture...
echo [INFO] Architecture detected: %PROCESSOR_ARCHITECTURE%

:: Check architecture to disable MATLAB on ARM64
if /I "%PROCESSOR_ARCHITECTURE%"=="ARM64" (
    echo [WARNING] ARM64 detected. MATLAB Runtime is not supported on this architecture.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
) else (
    :: If running on an x64 machine, leave MATLAB enabled (or set to ON)
    set MATLAB_FLAG=-DUSE_MATLAB=ON
)

echo [INFO] Checking for MSVC compiler environment...
where cl >nul 2>nul
:: If cl.exe is already in PATH, jump straight to configuring
if %errorlevel% equ 0 goto :ConfigureCMake

echo [INFO] Initializing Visual Studio 2026 ARM64 environment...
call "C:\Program Files\Microsoft Visual Studio\18\Insiders\VC\Auxiliary\Build\vcvarsall.bat" arm64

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