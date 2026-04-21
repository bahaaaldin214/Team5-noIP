# Technical Design: DEA Planning Studio

This document outlines the architectural design of the DEA Planning Studio, a multi-layered application integrating MATLAB computational logic with a modern .NET MAUI frontend.

## Architectural Overview

The application is structured into four primary layers:

1.  **MATLAB Computational Layer**
2.  **MlCore (C++ MATLAB Bridge)**
3.  **CpCore (C++ Native API)**
4.  **DEAPlanningStudio.MAUI (.NET Frontend)**

---

## 1. MATLAB Computational Layer
- **Location**: `Original code/Consolidated_Hip_Process/`
- **Key Files**:
    - `HipProcessBridge.m`: Acts as a central dispatcher/router for all computational actions requested by the application.
    - `DataModelHandle.m`: A MATLAB class that holds the session state, including geometry (STLs), parameters, and results.
- **Role**: Performs the heavy-duty biomechanical calculations (Discrete Element Analysis - DEA), mesh processing, and alignment.

## 2. MlCore (C++ MATLAB Bridge)
- **Location**: `source/MlCore/`
- **Role**: Interfaces with the MATLAB Runtime (MCR).
- **Key Components**:
    - `MatlabBridge`: A singleton that manages the lifecycle of the MCR and handles the loading of the compiled MATLAB library (`HipProcessBridge.dll`).
    - `DataModel`: A C++ wrapper around the MATLAB `DataModelHandle` object, allowing C++ to set/get properties and pass state back to MATLAB.
- **Technology**: Built using the MATLAB Data Analysis Library C++ API.

## 3. CpCore (C++ Native API)
- **Location**: `source/CpCore/`
- **Role**: Provides a simplified, stable C-style interface for the .NET layer.
- **Key Components**:
    - `pao_core.h/cpp`: Exports functions using `extern "C"` to ensure name mangling doesn't interfere with P/Invoke.
    - `DataManager`: Manages the session instances of `MlCore`.
- **API Pattern**: Uses P/Invoke compatible signatures (e.g., `const char*` for strings, primitive types).

## 4. DEAPlanningStudio.MAUI (.NET Frontend)
- **Location**: `source/DEAPlanningStudio.MAUI/`
- **Role**: Provides the user interface, 3D visualization (via Evergine), and orchestrates the workflow.
- **Technology**: .NET MAUI (C#), Evergine (3D Engine).
- **Integration**: Uses `NativeMethods` (P/Invoke) to call into `CpCore.dll`.

---

## Data Flow
1.  **UI Action**: User triggers an action (e.g., "Load Patient").
2.  **MAUI to CpCore**: C# calls `Native_RunHipProcessAction` in `CpCore.dll`.
3.  **CpCore to MlCore**: `CpCore` forwards the request to the `MatlabBridge` in `MlCore`.
4.  **MlCore to MATLAB**: `MatlabBridge` invokes the compiled `HipProcessBridge.m` dispatcher within the MATLAB Runtime.
5.  **Computation**: MATLAB processes the data and updates the `DataModelHandle`.
6.  **Return**: Results flow back through the layers to update the UI or 3D viewport.
