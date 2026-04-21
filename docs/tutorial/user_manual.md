# Clinical User Manual (DEA Planning Studio)

**Target Audience:** Physicians, Surgeons, and Clinical Staff.
**Goal:** Successfully manage patient data and navigate the surgical planning workflow.

## 1. Getting Started: The Patient Dashboard
When you open the application, you will see the **Patient Dashboard**. This is your central hub for managing cases.

- **Create a Patient:** Click the "+" or "Add Patient" button. Enter the Patient's Name and Hospital ID. This creates a secure folder on your computer for their scans.
- **Select a Patient:** Tap on a patient's name in the list to open their specific planning workspace.
- **Edit/Delete:** Use the "Edit" (pencil) or "Delete" (trash can) icons to update patient details or remove old records.

## 2. Navigating the 8-Step Workflow
Once a patient is selected, the **Workflow Panel** will guide you through the process sequentially. You must complete each step to unlock the next.

### Step 1: Load Surfaces
Click "Pick STL" to select the bone models (usually exported from Mimics or 3D Slicer). You typically need a **Pelvis** and a **Femur** model.

### Step 2: Session Metadata
Confirm the patient's information and select the **Laterality** (Left or Right hip).

### Step 3: Cartilage Projection
The system will automatically generate the cartilage layers between the joint surfaces. This may take a few moments as the 3D model updates.

### Step 4: Alignment
Properly orient the femur and pelvis models. You can interact with the 3D viewer to verify the position.

### Step 5: Cut PAO Fragment
The system simulates the Periacetabular Osteotomy (PAO). You will see the bone fragment being separated for repositioning.

### Step 6: Run DEA
This runs the "Discrete Element Analysis" to simulate joint stresses. A progress bar will indicate the status.

### Step 7: Calculate Overexposures
The system calculates how well the femoral head is covered by the acetabulum (the socket).

### Step 8: Regional Contact Stresses
View the final stress map. Different colors represent pressure levels, helping you plan the optimal fragment position.

## 3. Using the 3D Viewer
- **Rotate:** Left-click and drag.
- **Zoom:** Use the mouse scroll wheel.
- **Pan:** Right-click and drag.
- **Visibility:** Use the buttons on the right to show or hide specific parts (e.g., "Hide Femur" to see inside the socket).
