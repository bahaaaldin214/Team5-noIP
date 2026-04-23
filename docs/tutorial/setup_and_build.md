# Tutorial: Environment Setup & First Build

This tutorial will guide you through setting up your machine to build and run the DEA Planning Studio.

## Prerequisites

1.  **MATLAB 2024b** (or version specified in `build_win.bat`):
    - Must have "MATLAB Compiler" and "MATLAB Compiler SDK" installed.
2.  **MATLAB Runtime (MCR) 2024b**:
    - Essential for running the application without a full MATLAB license (though for development, the full SDK is needed).
3.  **Visual Studio 2022**:
    - Workloads: ".NET Multi-platform App UI development", "Desktop development with C++".
4.  **CMake** (v3.20+).
5.  **Python 3.x** (with `numpy`, `trimesh` if doing mesh processing).

## Step 1: Set Environment Variables

You must tell the build system where your MATLAB installation resides.

1.  Find your MATLAB root (e.g., `C:\Program Files\MATLAB\R2024b`).
2.  Set `MATLAB_RUNTIME_PATH` to this directory.
3.  Add the MATLAB `bin\win64` directory to your system `PATH`.

## Step 2: Build the C++ Core

1.  Open a terminal (PowerShell or Command Prompt).
2.  Navigate to the `source` directory.
3.  Run the appropriate build script:
    - **Standard x64 Build:**
      ```powershell
      .\build_win.bat
      ```
    - **ARM64 or Visual Studio Integration:**
      ```powershell
      .\generate_vs_solution.bat
      ```
4.  Verify that `CpCore.dll` and `MlCore.dll` are generated in `source/build/bin/Release` (or `source/bin/Release`).

## Step 3: Run the MAUI Application

1.  Open `source/DEAPlanningStudio.MAUI.sln` in Visual Studio 2022.
2.  Select `DEAPlanningStudio.MAUI` as the startup project.
3.  Set the target to `Windows Machine`.
4.  **CRITICAL**: Copy all DLLs from `source/MatlabCompilations/current/` and your C++ build output to the `bin` folder of the MAUI project, or ensure the post-build events in the `.csproj` are correctly configured.
5.  Press `F5` to build and run.

## Troubleshooting

- **"Could not load file or assembly 'CpCore.dll'"**: Ensure all dependencies (including MATLAB Runtime DLLs) are in the same folder as the `.exe` or in the system PATH.
- **MCR Initialization Failure**: Check `mcr_error_log.txt` in the execution directory for detailed MATLAB Runtime errors.
