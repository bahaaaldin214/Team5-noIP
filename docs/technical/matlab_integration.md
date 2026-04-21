# MATLAB Integration & Compilation Guide

**Target Audience:** Researchers and MATLAB Developers.
**Goal:** Modify MATLAB logic, compile it into a C++ library, and integrate it with the DEA Planning Studio.

## 1. Modifying MATLAB Code
The core clinical logic resides in the MATLAB scripts. The primary entry point for the C++ bridge is:
- `Original code/Consolidated_Hip_Process/HipProcessBridge.m`

If you need to change how a specific step (like "Run DEA" or "Cartilage Projection") works, modify the corresponding function or case inside `HipProcessBridge.m`.

## 2. Compiling the MATLAB Library
Once your changes are tested in MATLAB, you must compile them into a C++ shared library (.dll) so the C++ core (`MlCore`) can call them.

### Compilation Command
Use the MATLAB Compiler (`mcc`) in the MATLAB Command Window. Run this from the directory containing your main bridge file:

```matlab
mcc -W cpplib:HipProcessBridge -T link:lib HipProcessBridge.m -d ./output
```

**Parameters:**
- `-W cpplib:HipProcessBridge`: Defines the name of the generated C++ library and header.
- `-T link:lib`: Specifies that we want a shared library (DLL).
- `-d ./output`: Where to put the generated files.

## 3. Deployment (The "Current" Folder)
After compilation, you will have several files in your output folder. You need to move the following to `source/MatlabCompilations/current/`:
1. `HipProcessBridge.h`
2. `HipProcessBridge.lib`
3. `HipProcessBridge.dll`

## 4. Updating the Bridge Configuration (`current.h`)
If you change the **name** of your library (e.g., from `HipProcessBridge` to `NewDEAProcess`), you must update `source/MatlabCompilations/current.h`.

```cpp
// source/MatlabCompilations/current.h

// 1. Update this to your new library name
#define MATLAB_LIB_NAME NewDEAProcess

// 2. The system automatically handles the rest via macros,
//    but ensure the #include matches your .h filename.
#include "current/NewDEAProcess.h"
```

## 5. Summary of the Bridge Flow
1. **MAUI UI** calls `Native_RunHipProcessAction("RUN_DEA", sessionId)`.
2. **CpCore.dll** passes this to **MlCore.dll**.
3. **MlCore.dll** uses the macros in `current.h` to call the compiled MATLAB function `ML_Call` (which is aliased to `HipProcessBridge`).
4. **MATLAB Runtime** executes the logic in your `.m` file.
