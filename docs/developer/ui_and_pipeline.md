# Developer Guide: UI Pipeline & Workflow

**Target Audience:** Software Engineers / Junior Developers.
**Goal:** Understand the MAUI UI architecture and how to extend the clinical workflow.

## 1. The Pipeline Architecture
The workflow is implemented as a **Sequential Command Pipeline** in `source/DEAPlanningStudio.MAUI/Views/WorkflowPage.xaml.cs`.

Each step is defined in the `_pipelineCommands` list:
```csharp
_pipelineCommands = new List<PipelineCommandModel>
{
    new("Step Name", MethodToExecute, undoAsync: UndoMethod),
    // ...
};
```

## 2. Adding a New Button or Step
To add a new processing step (e.g., "Export Results"):

### Step A: Define the Logic in WorkflowPage.xaml.cs
Create an `async Task<PipelineStepResult>` method:
```csharp
private async Task<PipelineStepResult> ExportResults(CancellationToken ct)
{
    // 1. Notify the Native Bridge to tell MATLAB to do something
    await PatientManager.Instance.RunActionAsync("EXPORT_ACTION", ct);
    
    // 2. Return success
    return PipelineStepResult.Success();
}
```

### Step B: Add to the Pipeline List
Add your new step to the `_pipelineCommands` constructor in `WorkflowPage`.

### Step C: Update Mesh Visibility (Optional)
If your new step needs to show/hide specific 3D models, update the `_stepVisibility` array at the top of the file.

## 3. The Native Bridge (`Native.cs`)
All UI calls to MATLAB go through `source/DEAPlanningStudio.MAUI/Services/Native.cs`. This class uses `[DllImport]` to call the C++ code.

If you add a new low-level capability (like a new property getter), you must:
1. Declare it in `Native.cs`.
2. Implement it in `CpCore.cpp`.
3. Link it to `MlCore.cpp`.

## 4. Patient Persistence & Database
The application uses SQLite for patient data.
- **Model:** `source/DEAPlanningStudio.MAUI/Models/Patient.cs`
- **Manager:** `source/DEAPlanningStudio.MAUI/Services/PatientManager.cs`

When a workflow step finishes, the `PatientManager` usually updates the `ActivePatient` object and saves it to the database so that the user's progress is saved.

## 5. Helpful Tips for Junior Devs
- **Background Tasks:** Never run heavy processing on the UI thread. Use `await PatientManager.Instance.RunActionAsync(...)`.
- **Error Handling:** Use `try-catch` blocks and return `PipelineStepResult.Error("Message")` to show a popup to the user.
- **XAML Bindings:** The UI mostly binds to `MainViewModel`. If you add a new UI element, ensure it's represented in the ViewModel.
