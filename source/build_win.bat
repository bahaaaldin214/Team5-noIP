@echo off
setlocal

set "MATLAB_MODE=AUTO"
set "RUN_TESTS=0"
set "ALL_ARGS=%*"
for %%A in (%*) do (
    if /I "%%~A"=="--test" set "RUN_TESTS=1"
)
echo %ALL_ARGS% | findstr /I /C:"MATLAB=OFF" /C:"--matlab=off" >nul && set "MATLAB_MODE=OFF"
echo %ALL_ARGS% | findstr /I /C:"MATLAB=ON" /C:"--matlab=on" >nul && set "MATLAB_MODE=ON"

echo [INFO] Detecting architecture...
echo [INFO] Architecture detected: %PROCESSOR_ARCHITECTURE%
echo [INFO] MATLAB_MODE: %MATLAB_MODE%

:: 1. Set the correct architecture for vcvarsall.bat
set "VCVARS_ARCH=amd64"
if /I "%PROCESSOR_ARCHITECTURE%"=="x86" set "VCVARS_ARCH=x86"
if /I "%PROCESSOR_ARCHITECTURE%"=="ARM64" (
    set "VCVARS_ARCH=arm64"
    echo [WARNING] ARM64 detected. MATLAB Runtime is not supported on this architecture.
    set "MATLAB_MODE=OFF"
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

if /I "%MATLAB_MODE%"=="OFF" (
    echo [INFO] MATLAB support disabled for this build.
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
    if /I "%MATLAB_MODE%"=="ON" (
        echo [ERROR] MATLAB=ON was requested but MATLAB Runtime was not found.
        exit /b 1
    )
    echo [WARNING] MATLAB Runtime not found. Disabling MATLAB support.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

echo [INFO] MATLAB_RUNTIME_PATH is set to: %MATLAB_RUNTIME_PATH%
if not exist "%MATLAB_RUNTIME_PATH%\mclmcrrt*.dll" (
    if /I "%MATLAB_MODE%"=="ON" (
        echo [ERROR] MATLAB=ON was requested but MATLAB Runtime DLLs were not found at '%MATLAB_RUNTIME_PATH%'.
        exit /b 1
    )
    echo [WARNING] MATLAB Runtime DLLs not found at '%MATLAB_RUNTIME_PATH%'. Disabling MATLAB support.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

set "MATLAB_ROOT=%MATLAB_RUNTIME_PATH:\runtime\win64=%"
set "MATLAB_INCLUDE=%MATLAB_ROOT%\extern\include"
set "MATLAB_LIB=%MATLAB_ROOT%\extern\lib\win64\microsoft"

:: Note: setx without /m writes to user variables, so no admin is needed
setx MATLAB_INCLUDE "%MATLAB_INCLUDE%" >nul
setx MATLAB_LIB "%MATLAB_LIB%" >nul

if not exist "%MATLAB_INCLUDE%\mclmcrrt.h" (
    if /I "%MATLAB_MODE%"=="ON" (
        echo [ERROR] MATLAB=ON was requested but mclmcrrt.h was not found in %MATLAB_INCLUDE%
        exit /b 1
    )
    echo [WARNING] Could not find mclmcrrt.h in %MATLAB_INCLUDE%. Disabling MATLAB support.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

if not exist "%MATLAB_LIB%\mclmcrrt.lib" (
    if /I "%MATLAB_MODE%"=="ON" (
        echo [ERROR] MATLAB=ON was requested but mclmcrrt.lib was not found in %MATLAB_LIB%
        exit /b 1
    )
    echo [WARNING] Could not find mclmcrrt.lib in %MATLAB_LIB%. Disabling MATLAB support.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

:SkipMatlabCheck

:: 2. Locate Visual Studio dynamically using vswhere
set "VS_PATH="
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if exist "%VSWHERE%" (
    for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do (
        set "VS_PATH=%%i"
    )
)

echo [INFO] Checking for MSVC compiler environment...
where cl >nul 2>nul
if %errorlevel% equ 0 goto :FindCMake

if not defined VS_PATH (
    echo [ERROR] Visual Studio installation not found and 'cl' is not on PATH.
    exit /b 1
)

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

:FindCMake
:: 3. Find CMake (System PATH first, then Visual Studio Bundled CMake)
set "CMAKE_EXE="
where cmake >nul 2>nul
if %errorlevel% equ 0 (
    set "CMAKE_EXE=cmake"
    goto :ConfigureCMake
)

if defined VS_PATH (
    if exist "%VS_PATH%\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe" (
        set "CMAKE_EXE=%VS_PATH%\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"
        goto :ConfigureCMake
    )
)

echo [ERROR] CMake not found on PATH and not found inside Visual Studio.
exit /b 1

:ConfigureCMake
echo [INFO] Using CMake at: "%CMAKE_EXE%"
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

set "TEST_FLAG="
set "BUILD_CONFIG=Release"
if "%RUN_TESTS%"=="1" (
    echo [INFO] Building tests...
    set "TEST_FLAG=-DBUILD_TESTS=ON"
    set "BUILD_CONFIG=Debug"
)

echo [INFO] MATLAB_INCLUDE: %MATLAB_INCLUDE%
echo [INFO] MATLAB_LIB: %MATLAB_LIB%
echo [INFO] MATLAB_RUNTIME_PATH: %MATLAB_RUNTIME_PATH%
echo [INFO] BUILD_CONFIG: %BUILD_CONFIG%

:: 4. Run CMake safely wrapped in quotes
"%CMAKE_EXE%" %CMAKE_GENERATOR% ^
  %MATLAB_FLAG% ^
  %TEST_FLAG% ^
  -DMATLAB_INCLUDE_DIR="%MATLAB_INCLUDE%" ^
  -DMATLAB_LIB_DIR="%MATLAB_LIB%" ^
  -DMATLAB_ROOT_DIR="%MATLAB_ROOT%" ^
  -S . -B build

if errorlevel 1 (
    echo [ERROR] CMake configuration failed.
    exit /b 1
)

echo [INFO] Building project...
"%CMAKE_EXE%" --build build --config %BUILD_CONFIG%
if errorlevel 1 (
    echo [ERROR] Build failed.
    exit /b 1
)

echo [SUCCESS] Build completed.
