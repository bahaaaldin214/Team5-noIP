#!/bin/bash

BASE_DIR="/Applications/MATLAB/MATLAB_Runtime"
USE_MATLAB_FLAG="-DUSE_MATLAB=ON"
MATLAB_INC=""
MATLAB_LIB_DIR=""

if [ ! -d "$BASE_DIR" ]; then
    echo "[WARNING] MATLAB Runtime not found at $BASE_DIR. Disabling MATLAB."
    USE_MATLAB_FLAG="-DUSE_MATLAB=OFF"
else
    MATLAB_VER_DIR=$(ls -1d $BASE_DIR/v* 2>/dev/null | sort -r | head -n 1)

    if [ -z "$MATLAB_VER_DIR" ]; then
        echo "[WARNING] No MATLAB Runtime version folders found. Disabling MATLAB."
        USE_MATLAB_FLAG="-DUSE_MATLAB=OFF"
    else
        MATLAB_INC="$MATLAB_VER_DIR/extern/include"
        ARCH=$(uname -m)

        if [ "$ARCH" = "arm64" ]; then
            MATLAB_LIB_DIR="$MATLAB_VER_DIR/runtime/maca64"
        else
            MATLAB_LIB_DIR="$MATLAB_VER_DIR/runtime/maci64"
        fi

        if [ ! -f "$MATLAB_INC/mclmcrrt.h" ]; then
            echo "[WARNING] mclmcrrt.h not found in $MATLAB_INC. Disabling MATLAB."
            USE_MATLAB_FLAG="-DUSE_MATLAB=OFF"
        fi
    fi
fi

mkdir -p build
cd build

cmake .. $USE_MATLAB_FLAG -DMATLAB_INC="$MATLAB_INC" -DMATLAB_LIB_DIR="$MATLAB_LIB_DIR"
if [ $? -ne 0 ]; then exit 1; fi

cmake --build . --config Release
if [ $? -ne 0 ]; then exit 1; fi