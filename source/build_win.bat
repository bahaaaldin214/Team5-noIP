@echo off
setlocal

echo [INFO] Detecting architecture...
set "HOST_ARCH=%PROCESSOR_ARCHITECTURE%"
if defined PROCESSOR_ARCHITEW6432 set "HOST_ARCH=%PROCESSOR_ARCHITEW6432%"
echo [INFO] Architecture detected: %HOST_ARCH%

:: 1. Set the correct architecture for vcvarsall.bat
set "VCVARS_ARCH=amd64"
if /I "%HOST_ARCH%"=="x86" set "VCVARS_ARCH=x86"
if /I "%HOST_ARCH%"=="ARM64" (
    set "VCVARS_ARCH=arm64"
    echo [WARNING] ARM64 detected. MATLAB Runtime is not supported on this architecture.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

set MATLAB_FLAG=-DUSE_MATLAB=ON

if defined MATLAB_RUNTIME_PATH (
    if not exist "%MATLAB_RUNTIME_PATH%\mclmcrrt*.dll" (
        if exist "%MATLAB_RUNTIME_PATH%\runtime\win64\mclmcrrt*.dll" (
            set "MATLAB_RUNTIME_PATH=%MATLAB_RUNTIME_PATH%\runtime\win64"
        )
    )
)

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

:: Note: setx without /m writes to user variables, so no admin is needed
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

:: 2. Locate Visual Studio dynamically using vswhere
set "VS_PATH="
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if exist "%VSWHERE%" (
    for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -requiresAny -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 Microsoft.VisualStudio.Component.VC.Tools.ARM64 -property installationPath`) do (
        set "VS_PATH=%%i"
    )
)

if not defined VS_PATH if exist "%VSWHERE%" (
    for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -property installationPath`) do (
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
set "CMAKE_MAKE_PROGRAM_FLAG="

if /I "%HOST_ARCH%"=="ARM64" (
    set "NINJA_EXE="
    where ninja >nul 2>nul
    if %errorlevel% equ 0 (
        set "NINJA_EXE=ninja"
    ) else if defined VS_PATH if exist "%VS_PATH%\Common7\IDE\CommonExtensions\Microsoft\CMake\Ninja\ninja.exe" (
        set "NINJA_EXE=%VS_PATH%\Common7\IDE\CommonExtensions\Microsoft\CMake\Ninja\ninja.exe"
    )

    if not defined NINJA_EXE (
        echo [ERROR] ARM64 builds require Ninja, but ninja.exe was not found on PATH or in Visual Studio.
        exit /b 1
    )

    echo [INFO] ARM64 detected. Forcing Ninja generator.
    set "CMAKE_GENERATOR=-G Ninja"
    if /I not "%NINJA_EXE%"=="ninja" (
        set "CMAKE_MAKE_PROGRAM_FLAG=-DCMAKE_MAKE_PROGRAM=""%NINJA_EXE%"""
    )
) else (
    where ninja >nul 2>nul
    if %errorlevel% equ 0 (
        echo [INFO] Ninja detected. Using Ninja generator.
        set "CMAKE_GENERATOR=-G Ninja"
    ) else (
        echo [INFO] Ninja not found. Letting CMake choose the default generator.
    )
)

if exist build (
    echo [INFO] Purging old build directory...
    rmdir /s /q build
)

echo [INFO] CMAKE_GENERATOR: %CMAKE_GENERATOR%
echo [INFO] MATLAB_FLAG: %MATLAB_FLAG%

set "TEST_FLAG="
set "BUILD_CONFIG=Release"
if /I "%~1"=="--test" (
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
  %CMAKE_MAKE_PROGRAM_FLAG% ^
  -DCMAKE_C_COMPILER=cl ^
  -DCMAKE_CXX_COMPILER=cl ^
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
