# Visual Studio C++ Debugging Setup Guide

## Overview
This guide explains how to set up your development environment to debug C++ code (MlCore, CpCore) while running the MAUI application in Visual Studio. You'll be able to:
- Set breakpoints in both C# (MAUI) and C++ code
- Step between C# and C++ code seamlessly
- Inspect C++ memory and variables while debugging

## Prerequisites
- Visual Studio 2022 Community/Professional/Enterprise (with C++ and .NET MAUI workloads)
- CMake 3.14+
- Ninja (recommended for faster builds)
- MATLAB Runtime (if MATLAB_RUNTIME_PATH is set)

## Setup Steps

### Step 1: Generate Visual Studio Solution

Instead of building with Ninja (default), generate a Visual Studio solution:

```bash
cd source
.\build_win.bat --vs
```

This will:
1. Auto-detect MATLAB Runtime path and set up environment variables
2. Generate a Visual Studio solution file (`build/Team5Project.sln`)
3. Include both C++ libraries (MlCore, CpCore) and references to the MAUI project
4. Build everything with proper debug symbols

**Flags:**
- `--vs` - Generate Visual Studio solution (instead of Ninja)
- `--test` - Also build test executables
- `MATLAB=ON` or `MATLAB=OFF` - Control MATLAB integration
- Examples:
  ```bash
  .\build_win.bat --vs MATLAB=OFF           # VS build, no MATLAB
  .\build_win.bat --vs --test               # VS build with tests
  .\build_win.bat --vs --test MATLAB=ON     # Full debug build with tests and MATLAB
  ```

### Step 2: Open the Unified Solution in Visual Studio

1. Open `source/build/Team5Project.sln` in Visual Studio
2. You should see a solution structure like:
   ```
   Solution 'Team5Project'
   ├── C++ Libraries
   │   ├── MatlabBridge (DLL)
   │   └── CpCore (DLL)
   └── UI
       └── DEAPlanningStudio.MAUI (C# Application)
   ```

### Step 3: Set Build Configuration

1. In Visual Studio, set the solution configuration to **Release** or **Debug** (top toolbar)
2. Set platform to **x64** (matching your system architecture)

### Step 4: Set C++ Breakpoints

1. Open a C++ source file (e.g., `CpCore/CpCore.cpp`)
2. Click in the left margin to set a breakpoint, or press **F9**
3. Example: Set a breakpoint in `CpCore::Initialize()` or your P/Invoke entry point

### Step 5: Set C# Breakpoints (MAUI)

1. In Solution Explorer, navigate to DEAPlanningStudio.MAUI → expand to find service files
2. Open a file that calls C++ (e.g., platform service that uses P/Invoke)
3. Set breakpoints where you call into C++ DLLs

### Step 6: Debug with Cross-Language Stepping

#### Option A: Debug from MAUI
1. In Visual Studio, select the DEAPlanningStudio.MAUI project
2. Right-click → "Set as Startup Project"
3. Press **F5** (Start Debugging)
4. When MAUI code calls C++ via P/Invoke:
   - Execution will halt at your C++ breakpoints
   - You can inspect C++ local variables, memory, call stack
   - Press **F10** (Step Over) or **F11** (Step Into) to step through C++ code
   - Press **F5** (Continue) to return to MAUI

#### Option B: Debug Individual C++ Test Executable
If you built with `--test`:
1. In Visual Studio, select the CpCore project (test executable)
2. Right-click → "Set as Startup Project"
3. Press **F5** to debug the standalone C++ tests

## P/Invoke & Debugging

When MAUI calls C++ via P/Invoke (DLL imports), the debugger will:
- Automatically break at C++ breakpoints
- Allow you to inspect C++ variables
- Show C++ call stack
- Let you step through C++ code

**Example MAUI P/Invoke call:**
```csharp
[DllImport("CpCore.dll", CallingConvention = CallingConvention.Cdecl)]
public static extern bool Initialize(/* parameters */);

// In MAUI code:
if (!Initialize(params)) // Breakpoint in C++ Initialize() will trigger here
{
    // Handle error
}
```

## Troubleshooting

### Breakpoints not hit in C++ code
- Ensure C++ binaries are compiled with Debug symbols (`/Zi` flag)
- Verify the DLLs in `source/bin/Release/` match the source code
- Check that MAUI is loading the correct DLL path
- Use Debug → Windows → Modules to verify DLL paths in debugger

### "Cannot open the project" error
- Ensure CMake ran successfully: `build/Team5Project.sln` exists
- Try deleting `build/` folder and regenerating: `.\build_win.bat --vs`
- Verify Visual Studio version: must be 2022 or later

### Symbol files (.pdb) not found
- Rebuild C++ projects in the solution (Build → Rebuild All)
- PDB files should appear in `source/bin/Release/` or `source/build/Release/`

## Switching Between Generators

You can switch between Ninja (fast builds) and Visual Studio (debugging):

```bash
# Switch to Ninja for faster iteration
.\build_win.bat                    # Default is Ninja

# Switch to VS for debugging
.\build_win.bat --vs

# Clean and rebuild
rmdir /s /q build                  # Remove old build
.\build_win.bat --vs               # Generate new VS solution
```

The two generators use different build directories and don't interfere with each other.

## Continuous Development Workflow

1. **Initial setup** (once):
   ```bash
   .\build_win.bat --vs
   ```

2. **Open in VS**:
   - `source/build/Team5Project.sln`

3. **Edit code and rebuild**:
   - In VS: **Build → Rebuild Solution**
   - Or: Ctrl+Shift+B

4. **Debug**:
   - **F5** to start debugging
   - Set breakpoints in both C# and C++
   - Observe cross-language stepping

## Advanced: Environment Variables

When you run `build_win.bat`, it sets these environment variables (persists to user profile):
- `MATLAB_RUNTIME_PATH` - Path to MATLAB Runtime
- `MATLAB_INCLUDE` - MATLAB header files path
- `MATLAB_LIB` - MATLAB library files path

These are used by CMake to configure the build. You can override them:
```bash
set MATLAB_RUNTIME_PATH=C:\custom\path\to\matlab\runtime
.\build_win.bat --vs
```

## References
- [CMake documentation](https://cmake.org/documentation/)
- [Visual Studio C++ debugging](https://learn.microsoft.com/en-us/visualstudio/debugger/debugging-native-code)
- [P/Invoke documentation](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke)
