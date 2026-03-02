@echo off
setlocal enabledelayedexpansion

set BASE_DIR=C:\Program Files\MATLAB\MATLAB Runtime

if not exist "%BASE_DIR%" (
    echo [ERROR] MATLAB Runtime not found at %BASE_DIR%.
    exit /b 1
)

set MATLAB_VER_DIR=
for /f "delims=" %%D in ('dir /b /ad /o-n "%BASE_DIR%" 2^>nul') do (
    set MATLAB_VER_DIR=%BASE_DIR%\%%D
    goto :found_win
)

echo [ERROR] No MATLAB Runtime version folders found in %BASE_DIR%.
exit /b 1

:found_win
set MATLAB_INC=%MATLAB_VER_DIR%\extern\include
set MATLAB_LIB_DIR=%MATLAB_VER_DIR%\extern\lib\win64\microsoft

if not exist "%MATLAB_INC%\mclmcrrt.h" (
    echo [ERROR] mclmcrrt.h not found in %MATLAB_INC%.
    exit /b 1
)

if not exist build mkdir build
cd build

cmake .. -DMATLAB_INC="%MATLAB_INC%" -DMATLAB_LIB_DIR="%MATLAB_LIB_DIR%"
if %errorlevel% neq 0 exit /b %errorlevel%

cmake --build . --config Release
if %errorlevel% neq 0 exit /b %errorlevel%