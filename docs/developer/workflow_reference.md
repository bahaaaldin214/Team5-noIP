# Workflow Guide: DEA Planning Studio

This document describes the operational workflows for both users (clinical/research) and developers working on the codebase.

## Clinical/User Workflow

The application follows a sequential "Wizard" style workflow for Hip PAO (Periacetabular Osteotomy) planning:

1.  **Data Ingestion**:
    - Load patient-specific STL files (Pelvis, Femur).
    - Initialize the session data model.
2.  **Alignment**:
    - Align Pelvis to a standard coordinate system.
    - Align Femur to the Pelvis.
3.  **Anatomical Processing**:
    - Cut and Cap operations (often involving Python/Blender scripts triggered via MATLAB).
    - Cartilage generation and sphere fitting.
4.  **DEA Simulation**:
    - Configure simulation parameters (material properties, loads).
    - Run the Discrete Element Analysis (DEA) to calculate contact stress.
5.  **Visualization & Planning**:
    - Review Stress/Strain maps on the 3D models.
    - Adjust osteotomy positions and re-run simulations to optimize the surgical plan.

## Developer Workflow

### 1. Modifying MATLAB Logic
- Changes are made in `Original code/Consolidated_Hip_Process/`.
- After modification, the MATLAB code must be recompiled into a DLL using the MATLAB Library Compiler (targeting C++ Data Analysis Library).
- The resulting headers and DLLs should be updated in `source/MatlabCompilations/`.

### 2. Modifying C++ Bridges (`MlCore` / `CpCore`)
- Open the `source/` directory in a C++ capable editor (VS Code with CMake Tools or Visual Studio).
- Ensure `MATLAB_RUNTIME_PATH` environment variable is set.
- Rebuild using `build_win.bat`.

### 3. Modifying MAUI Frontend
- Open `source/DEAPlanningStudio.MAUI.sln` in Visual Studio 2022.
- Ensure the C++ DLLs (`CpCore.dll`, `MlCore.dll`, and MATLAB compiled DLLs) are in the application's runtime directory (usually automated via post-build steps or manual copy to `bin/`).
- Run/Debug the `DEAPlanningStudio.MAUI` project.

---

## Build Commands (Windows)

- **C++ Build**:
  ```powershell
  cd source
  .\build_win.bat
  ```
- **MAUI Build**:
  ```powershell
  dotnet build source/DEAPlanningStudio.MAUI/DEAPlanningStudio.MAUI.csproj -c Release
  ```
