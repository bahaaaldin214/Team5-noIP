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

* **ARM64:** Configs exist, but untested. Stick to x64 for now.

### How to Build & Run

**Prerequisites:**

1. **MATLAB Runtime (Crucial):**

   * Go to the `RunDEALib` folder and read `readme.txt`.

   * Download and install the specific version linked there.

   * **Important:** You must add the runtime `bin/win64` folder to your System PATH to compile the `MlCore` project successfully.

**Running:**

* Open the solution in Visual Studio.

* Select **Debug** configuration.

* Select **x64** (ARM64 might fail, x86 definitely will).

* Run `DEAPlanningStudio.MAUI`.

**Note:** If you get a `DllNotFoundException` related to `Run_DEALib`, check that the runtime DLLs are correctly copying to the bin output (should be handled by the `.csproj` now).
