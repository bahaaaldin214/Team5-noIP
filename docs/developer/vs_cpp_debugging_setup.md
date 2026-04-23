# Visual Studio C++ Debugging Setup Guide

## Overview
This guide explains how to set up your development environment to debug C++ code (MlCore, CpCore) while running the MAUI application in Visual Studio. You'll be able to:
- Set breakpoints in both C# (MAUI) and C++ code
- Step between C# and C++ code seamlessly
- Inspect C++ memory and variables while debugging

## Prerequisites
- Visual Studio 2022 Community/Professional/Enterprise or Visual Studio 18 Insiders (with C++ and .NET MAUI workloads)
- CMake 3.14+
- Ninja (recommended for faster builds)
- MATLAB Runtime (if MATLAB_RUNTIME_PATH is set)

## Setup Steps

### Step 1: Generate build environment

For robust Visual Studio integration (especially on ARM64), use the dedicated generator script:

```bash
cd source
.\generate_vs_solution.bat
```

This will:
1. Auto-detect Visual Studio installation (including Preview/Insiders)
2. Initialize the MSVC environment for cross-compilation (if on ARM64)
3. Generate a Ninja Multi-Config build system in `source/build_ninja`
4. Configure Debug and Release targets with proper symbols

### Step 2: Open the folder in Visual Studio

Instead of opening a `.sln` file for the C++ projects, open the **source** folder:
1. Open Visual Studio
2. **File > Open > Folder...**
3. Select the `source` directory.
4. Visual Studio will detect the `CMakeLists.txt` and load the project.

### Step 3: Set Build Configuration

1. In the top toolbar, ensure the configuration is set to **Release** or **Debug**.
2. If on an ARM64 machine, ensure the target architecture is correctly identified as x64 for the DLLs.

### Step 4: Set C++ Breakpoints

1. Open a C++ source file (e.g., `CpCore/CpCore.cpp`)
2. Click in the left margin to set a breakpoint, or press **F9**

### Step 5: Set C# Breakpoints (MAUI)

1. Open your separate MAUI solution `DEAPlanningStudio.MAUI.sln` if needed, or manage via the Folder view if VS supports it.
2. Set breakpoints where you call into C++ DLLs via P/Invoke.

### Step 6: Debug with Cross-Language Stepping

1. Set `DEAPlanningStudio.MAUI` as your startup item.
2. Press **F5** (Start Debugging).
3. When MAUI code calls C++ via P/Invoke:
   - Execution will halt at your C++ breakpoints.
   - You can inspect C++ local variables, memory, and the call stack.

## P/Invoke & Debugging

When MAUI calls C++ via P/Invoke (DLL imports), the debugger will automatically break at C++ breakpoints if the symbols (.pdb) are found in the output directory.

## Troubleshooting

### Breakpoints not hit in C++ code
- Ensure C++ binaries are compiled with Debug symbols.
- Verify that `CpCore.dll` and its `.pdb` file are in the same folder as the MAUI `.exe`.
- Check **Debug > Windows > Modules** to see if your DLL is loaded and symbols are active.

### Switching Between Generators

```bash
# Fast iteration (Ninja)
.\build_win.bat

# Visual Studio Integration
.\generate_vs_solution.bat
```

## Advanced: Environment Variables

When you run `generate_vs_solution.bat`, it initializes the environment for that session. Ensure `MATLAB_RUNTIME_PATH` is set if you need MATLAB support.
