#!/bin/bash

BASE_DIR="/Applications/MATLAB/MATLAB_Runtime"

if [ ! -d "$BASE_DIR" ]; then
    echo "[ERROR] MATLAB Runtime not found at $BASE_DIR."
    exit 1
fi

MATLAB_VER_DIR=$(ls -1d $BASE_DIR/v* 2>/dev/null | sort -r | head -n 1)

if [ -z "$MATLAB_VER_DIR" ]; then
    echo "[ERROR] No MATLAB Runtime version folders found in $BASE_DIR."
    exit 1
fi

MATLAB_INC="$MATLAB_VER_DIR/extern/include"
ARCH=$(uname -m)

if [ "$ARCH" = "arm64" ]; then
    MATLAB_LIB_DIR="$MATLAB_VER_DIR/runtime/maca64"
else
    MATLAB_LIB_DIR="$MATLAB_VER_DIR/runtime/maci64"
fi

if [ ! -f "$MATLAB_INC/mclmcrrt.h" ]; then
    echo "[ERROR] mclmcrrt.h not found in $MATLAB_INC."
    exit 1
fi

mkdir -p build
cd build

cmake .. -DMATLAB_INC="$MATLAB_INC" -DMATLAB_LIB_DIR="$MATLAB_LIB_DIR"
if [ $? -ne 0 ]; then exit 1; fi

cmake --build . --config Release
if [ $? -ne 0 ]; then exit 1; fi