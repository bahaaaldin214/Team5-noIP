@echo off
setlocal

echo [INFO] Detecting architecture...
echo [INFO] Architecture detected: %PROCESSOR_ARCHITECTURE%

if /I "%PROCESSOR_ARCHITECTURE%"=="ARM64" (
    echo [WARNING] ARM64 detected. MATLAB Runtime is not supported on this architecture.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

set MATLAB_FLAG=-DUSE_MATLAB=ON

if not defined MATLAB_RUNTIME_PATH (
    echo [INFO] MATLAB_RUNTIME_PATH not set. Searching in Program Files...
    for /d %%G in ("%ProgramFiles%\MATLAB\MATLAB Runtime\R*") do (
        if exist "%%G\runtime\win64\mclmcrrt*.dll" (
            set "MATLAB_RUNTIME_PATH=%%G\runtime\win64"
            setx MATLAB_RUNTIME_PATH "%%G\runtime\win64" >nul
            echo [INFO] Saved MATLAB_RUNTIME_PATH to user environment variables.
        )
    )
)

if not defined MATLAB_RUNTIME_PATH (
    echo [WARNING] MATLAB Runtime not found.
    goto :SkipMatlabCheck
)

echo [INFO] MATLAB_RUNTIME_PATH is set to: %MATLAB_RUNTIME_PATH%
if not exist "%MATLAB_RUNTIME_PATH%\mclmcrrt*.dll" (
    echo [WARNING] MATLAB Runtime DLLs not found at '%MATLAB_RUNTIME_PATH%'.
)

set "MATLAB_ROOT=%MATLAB_RUNTIME_PATH:\runtime\win64=%"
set "MATLAB_INCLUDE=%MATLAB_ROOT%\extern\include"
set "MATLAB_LIB=%MATLAB_ROOT%\extern\lib\win64\microsoft"

setx MATLAB_INCLUDE "%MATLAB_INCLUDE%" >nul
setx MATLAB_LIB "%MATLAB_LIB%" >nul

if not exist "%MATLAB_INCLUDE%\mclmcrrt.h" (
    echo [ERROR] Could not find mclmcrrt.h in %MATLAB_INCLUDE%
    exit /b 1
)

if not exist "%MATLAB_LIB%\mclmcrrt.lib" (
    echo [ERROR] Could not find mclmcrrt.lib in %MATLAB_LIB%
    exit /b 1
)

:SkipMatlabCheck

echo [INFO] Checking for MSVC compiler environment...
where cl >nul 2>nul
if %errorlevel% equ 0 goto :ConfigureCMake

echo [INFO] Initializing Visual Studio environment...

:: Find the installation path of the latest Visual Studio
set "VS_PATH="
for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do (
    set "VS_PATH=%%i"
)

if not defined VS_PATH (
    echo [ERROR] Visual Studio installation not found.
    exit /b 1
)

set "VCVARS_PATH=%VS_PATH%\VC\Auxiliary\Build\vcvarsall.bat"

if exist "%VCVARS_PATH%" (
    echo [INFO] Found: "%VCVARS_PATH%"
    call "%VCVARS_PATH%" %VCVARS_ARCH%
) else (
    echo [ERROR] vcvarsall.bat not found at %VCVARS_PATH%
    exit /b 1
)

if errorlevel 1 (
    echo [ERROR] Initialization failed. Please verify your VS installation path.
    exit /b 1
)

:ConfigureCMake
echo [INFO] Configuring CMake...

set "CMAKE_GENERATOR="
where ninja >nul 2>nul
if %errorlevel% equ 0 (
    echo [INFO] Ninja detected. Using Ninja generator.
    set "CMAKE_GENERATOR=-G Ninja"
) else (
    echo [INFO] Ninja not found. Letting CMake choose the default generator.
)

if exist build (
    echo [INFO] Purging old build directory...
    rmdir /s /q build
)

echo [INFO] CMAKE_GENERATOR: %CMAKE_GENERATOR%
echo [INFO] MATLAB_FLAG: %MATLAB_FLAG%
echo [INFO] MATLAB_INCLUDE: %MATLAB_INCLUDE%
echo [INFO] MATLAB_LIB: %MATLAB_LIB%
echo [INFO] MATLAB_RUNTIME_PATH: %MATLAB_RUNTIME_PATH%

cmake %CMAKE_GENERATOR% ^
  -DCMAKE_C_COMPILER=cl ^
  -DCMAKE_CXX_COMPILER=cl ^
  %MATLAB_FLAG% ^
  -DMATLAB_INCLUDE_DIR="%MATLAB_INCLUDE%" ^
  -DMATLAB_LIB_DIR="%MATLAB_LIB%" ^
  -DMATLAB_ROOT_DIR="%MATLAB_ROOT%" ^
  -S . -B build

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