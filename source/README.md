# Project Status & Tech Notes

Here is where the project stands right now. The pipeline is fully connected: **MAUI (C#) -> C++ Core -> MATLAB Runtime**.

### What's Working

* **GUI:** Evergine Viewport is up and running inside the MAUI shell.

* **Backend:** `CpCore` (Native C++) is successfully loading `MlCore` and `Run_DEALib`.

* **Integration:** We can call native C++ functions from C# and they successfully trigger the MATLAB runtime logic.

* **Environment:** The `.csproj` is set up to automatically copy necessary DLLs (including the runtime) to the AppX build folder.

### Architecture Spotlight: Patient Manager & Work Queue

The system is designed around a **Handle-Based Architecture** to support the "Work Queue" concept (running multiple DEAs back-to-back).

**1. The Decoupled Design**

* **C# (PatientManager):** Does **not** hold heavy data. It acts as a controller.

* **C++ (DataManager):** Acts as a thread-safe, in-memory database.

* **The Link:** C# holds `int` IDs (PatientID, SessionID, MeshID) that map to C++ pointers.

**2. How the Work Queue Works**

* **Submission:** The UI (`MainViewModel`) calls `CreatePatient` -> `CreateSession` -> `AddMesh`. 

* **State:** The C++ `DataManager` creates these nodes and returns integer IDs (e.g., `MeshID: 101`).

* **The Queue:** The `PatientManager` can add `101` to a `Queue<int>`.

* **Execution:** A `background worker` pops an ID (e.g., `101`) and calls `Native_RunPipeline_MakePatches(101)`.

  * *Why this matters:* The worker doesn't need file paths or object references. It just passes the number to C++.

  * *Thread Safety:* `DataManager.h` uses `std::recursive_mutex`, so the GUI can read data while the Queue processes data without crashing.

**3. Data Flow**

> `MainViewModel` (User Input) -> `PatientManager` (Queue Logic) -> `pao_core` (API Wrapper) -> `DataManager` (Lookup ID) -> `MatlabBridge` (Heavy Calculation).



[Image of System Architecture Data Flow]


### What's Missing / TODOs

* **MATLAB GUI Port:** The old MATLAB GUI logic needs to be recreated in C# (MAUI).

  * *Implication:* We need to expose more API-level functions in `pao_core.h` to drive this logic from the C# side.

* **MacCatalyst:** Currently broken. We need to implement a custom `EvergineViewHandler` for Mac (Evergine only gave us the Windows template).

* **Code Cleanup:** There are `// TODO` comments scattered throughout the code for specific implementation details we skipped to get the pipeline running.

* **ARM64:** Supported via cross-compilation (ARM64 host -> x64 target). Use `generate_vs_solution.bat` to set up the environment.

### How to Build & Run

**Prerequisites:**

1. **MATLAB Runtime (Crucial):**
   * Go to the `RunDEALib` folder and read `readme.txt`.
   * Download and install the specific version linked there.
   * **Important:** You must add the runtime `bin/win64` folder to your System PATH to compile the `MlCore` project successfully.

**Building C++ Components:**

You can build the native components (`MlCore`, `CpCore`) using the provided batch scripts:

*   **Standard Build (x64):**
    ```powershell
    .\build_win.bat
    ```
*   **Generate Visual Studio Solution (ARM64/x64):**
    If you are on an ARM64 machine or want a robust VS integration:
    ```powershell
    .\generate_vs_solution.bat
    ```
    This creates a `build_ninja` folder. You can open the project in Visual Studio using **File > Open > Folder** and selecting the root directory.

**Running the Application:**

* Open `DEAPlanningStudio.MAUI.sln` in Visual Studio.
* Select **Debug** configuration.
* Select **x64** (Targeting x64 is required for MATLAB Runtime compatibility).
* Run `DEAPlanningStudio.MAUI`.

**Note:** If you get a `DllNotFoundException` related to `Run_DEALib`, check that the runtime DLLs are correctly copying to the bin output (should be handled by the `.csproj` now).
