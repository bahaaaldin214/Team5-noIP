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

set "VCVARS_ARCH=amd64"
if /I "%PROCESSOR_ARCHITECTURE%"=="x86" set "VCVARS_ARCH=x86"
if /I "%PROCESSOR_ARCHITECTURE%"=="ARM64" (
    set "VCVARS_ARCH=arm64"
    echo [WARNING] ARM64 detected. MATLAB Runtime might not run native.
    if /I "%MATLAB_MODE%"=="AUTO" (
        echo [INFO] Disabling MATLAB support for ARM build by default.
        set "MATLAB_MODE=OFF"
    )
)

if /I "%MATLAB_MODE%"=="OFF" (
    echo [INFO] MATLAB support disabled.
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

set MATLAB_FLAG=-DUSE_MATLAB=ON

if not defined MATLAB_RUNTIME_PATH (
    echo [INFO] MATLAB_RUNTIME_PATH not set. Searching...
    for /d %%G in ("%ProgramFiles%\MATLAB\MATLAB Runtime\R*") do (
        if exist "%%G\runtime\win64\mclmcrrt*.dll" (
            set "MATLAB_RUNTIME_PATH=%%G\runtime\win64"
        )
    )
)

if not defined MATLAB_RUNTIME_PATH (
    echo [WARNING] MATLAB Runtime not found. 
    if /I "%MATLAB_MODE%"=="ON" (
        echo [ERROR] MATLAB=ON but no Runtime!
        exit /b 1
    )
    set MATLAB_FLAG=-DUSE_MATLAB=OFF
    goto :SkipMatlabCheck
)

set "MATLAB_ROOT=%MATLAB_RUNTIME_PATH:\runtime\win64=%"
set "MATLAB_INCLUDE=%MATLAB_ROOT%\extern\include"
set "MATLAB_LIB=%MATLAB_ROOT%\extern\lib\win64\microsoft"

:SkipMatlabCheck

:: Find VS
set "VS_PATH="
set "VSWHERE_PATH=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE_PATH%" set "VSWHERE_PATH=%ProgramFiles%\Microsoft Visual Studio\Installer\vswhere.exe"

if exist "%VSWHERE_PATH%" (
    for /f "usebackq tokens=*" %%i in (`"%VSWHERE_PATH%" -latest -prerelease -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do (
        set "VS_PATH=%%i"
    )
)

if not defined VS_PATH (
    :: Fallback to common 2022/2025/2026 paths if vswhere fails
    if exist "%ProgramFiles%\Microsoft Visual Studio\2022\Preview\VC\Auxiliary\Build\vcvarsall.bat" set "VS_PATH=%ProgramFiles%\Microsoft Visual Studio\2022\Preview"
    if exist "%ProgramFiles%\Microsoft Visual Studio\2026\Preview\VC\Auxiliary\Build\vcvarsall.bat" set "VS_PATH=%ProgramFiles%\Microsoft Visual Studio\2026\Preview"
)

if not defined VS_PATH (
    echo [ERROR] Visual Studio not found.
    exit /b 1
)

set "VCVARS_PATH=%VS_PATH%\VC\Auxiliary\Build\vcvarsall.bat"
echo [INFO] Initializing VS environment...
call "%VCVARS_PATH%" %VCVARS_ARCH%

:: Find CMake
set "CMAKE_EXE=cmake"
where cmake >nul 2>nul || (
    if exist "%VS_PATH%\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe" (
        set "CMAKE_EXE=%VS_PATH%\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"
    ) else (
        echo [ERROR] CMake not found.
        exit /b 1
    )
)

echo [INFO] Configuring CMake...
if exist build rmdir /s /q build
if exist bin rmdir /s /q bin

set "BUILD_CONFIG=Release"
set "TEST_FLAG="
if "%RUN_TESTS%"=="1" (
    set "BUILD_CONFIG=Debug"
    set "TEST_FLAG=-DBUILD_TESTS=ON"
)

"%CMAKE_EXE%" -G Ninja ^
  %MATLAB_FLAG% ^
  %TEST_FLAG% ^
  -DMATLAB_INCLUDE_DIR="%MATLAB_INCLUDE%" ^
  -DMATLAB_LIB_DIR="%MATLAB_LIB%" ^
  -DMATLAB_ROOT_DIR="%MATLAB_ROOT%" ^
  -S . -B build

if errorlevel 1 exit /b 1

echo [INFO] Building...
"%CMAKE_EXE%" --build build --config %BUILD_CONFIG%
if errorlevel 1 exit /b 1

echo [SUCCESS] Build completed. DLLs in .\bin
