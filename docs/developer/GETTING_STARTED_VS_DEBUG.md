# 🚀 Next Steps: Getting Started with VS C++ Debugging

## What You Have Now

Your repository has been updated to support Visual Studio C++ debugging while running the MAUI application. Here's what changed:

### Files Modified
1. ✅ `source/CMakeLists.txt` - Added VS solution generation support
2. ✅ `source/build_win.bat` - Added `--vs` flag for VS solution generation
3. ✅ `docs/developer/vs_cpp_debugging_setup.md` - New comprehensive guide (created)
4. ✅ `docs/developer/workflow_reference.md` - Updated with VS debugging info

### What These Changes Enable
- Generate a complete Visual Studio solution (`.sln` file) with both C++ and C# projects
- Debug C++ code while running MAUI application
- Set breakpoints in both C# and C++ code
- Step seamlessly between languages during debugging

---

## 🎯 Your Next Steps (On Your Development Machine)

### Step 1: Generate the VS Solution
Open PowerShell and run:

```powershell
cd "C:\Users\bahaa\Documents\school\BME\senior design\Team5-\source"
.\build_win.bat --vs
```

**This will:**
- Detect your MATLAB Runtime (if installed)
- Find Visual Studio installation
- Generate a complete VS solution file at: `source/build_ninja (Open as Folder)`

**Expected output:**
```
[INFO] Generating Visual Studio solution (for VS debugging)...
[SUCCESS] Build completed.
```

### Step 2: Open in Visual Studio

```powershell
# Option A: Open directly
start build\Team5Project.sln

# Option B: Manual
# - Open Visual Studio
# - File → Open Project/Solution
# - Navigate to: source/build_ninja (Open as Folder)
```

### Step 3: Verify Solution Structure

In Visual Studio Solution Explorer, you should see:
```
Solution 'Team5Project'
├── C++ Libraries (folder)
│   ├── MatlabBridge (DLL project)
│   └── CpCore (DLL project)
├── UI (folder)
│   └── DEAPlanningStudio.MAUI (C# Application)
```

If you see this structure, **you're all set!**

### Step 4: Test Debugging

1. **Set a C++ breakpoint:**
   - Open: `CpCore/CpCore.cpp`
   - Find a function (e.g., `CpCore::Initialize()`)
   - Click in the left margin to set a breakpoint (red circle should appear)

2. **Set a C# breakpoint:**
   - Open: `DEAPlanningStudio.MAUI/Platforms/Windows/Services/` (find a service that calls C++)
   - Find the P/Invoke call
   - Set a breakpoint

3. **Debug:**
   - Right-click `DEAPlanningStudio.MAUI` → Set as Startup Project
   - Press **F5** to start debugging
   - When MAUI calls your C++ code → breakpoint will trigger
   - You can now:
     - Inspect C++ variables (Locals window)
     - Step through C++ code (F10, F11)
     - Return to C# by pressing F5 (Continue)

---

## 📚 Documentation to Read

Read in this order:

1. **00_START_HERE.md** (this folder)
   - Quick overview of what was implemented
   - 5-minute read

2. **ANSWERS_TO_YOUR_QUESTIONS.md** (this folder)
   - Detailed answers to each of your original questions
   - Design decisions explained
   - 10-minute read

3. **docs/developer/vs_cpp_debugging_setup.md**
   - Complete setup and debugging guide
   - Troubleshooting section
   - Reference for advanced scenarios
   - 15-minute read

4. **TESTING_AND_VERIFICATION.md** (this folder)
   - Step-by-step testing procedure
   - Troubleshooting during testing
   - Verification checklist
   - Use this if anything doesn't work

---

## ⚡ Quick Commands Reference

```powershell
# Generate VS solution for debugging (recommended)
cd source
.\build_win.bat --vs

# Build with Ninja (fast, for quick iteration)
cd source
.\build_win.bat

# Build for testing
cd source
.\build_win.bat --vs --test

# Build without MATLAB
cd source
.\build_win.bat --vs MATLAB=OFF

# Clean and rebuild
cd source
rm -Recurse -Force build
.\build_win.bat --vs
```

---

## 🎓 Understanding the Workflow

### When You Modify C++ Code
1. Edit `CpCore/CpCore.cpp` or `MlCore/MatlabBridge.cpp`
2. Run: `.\build_win.bat --vs` to regenerate solution
3. In VS: Rebuild → F5 to debug

### When You Modify MAUI C# Code
1. Edit MAUI project files
2. In VS: Rebuild MAUI project → F5 to debug

### When You Need to Debug
1. Open `source/build_ninja (Open as Folder)`
2. Set breakpoints in both C++ and C#
3. Press F5
4. Step through code

### When You Need to Clean
```powershell
# Remove all build artifacts
rm -Recurse -Force build
rm -Recurse -Force bin
```

---

## ✅ Success Criteria

You'll know everything is working when you can:

- [ ] Run `.\build_win.bat --vs` without errors
- [ ] Open `source/build_ninja (Open as Folder)` in Visual Studio
- [ ] See organized solution with C++ Libraries and UI folders
- [ ] Set breakpoint in C++ code (red circle appears)
- [ ] Set breakpoint in C# code (red circle appears)
- [ ] Press F5 and MAUI application launches
- [ ] When MAUI calls C++ code, execution stops at C++ breakpoint
- [ ] Can inspect C++ variables in VS Locals window
- [ ] Can step through C++ code with F10/F11
- [ ] Can press F5 to continue back to C# code

---

## 🆘 Troubleshooting

### Problem: "Visual Studio not found"
**Solution:**
- Install Visual Studio 2022 with C++ and .NET MAUI workloads
- Verify installation: Check `C:\Program Files\Microsoft Visual Studio\`

### Problem: "CMake not found"
**Solution:**
- Install CMake 3.14+ from cmake.org
- Or use CMake bundled in VS: `C:\Program Files\...\Common7\IDE\CommonExtensions\Microsoft\CMake`

### Problem: "Team5Project.sln not created"
**Solution:**
- Check for errors in the `.\build_win.bat` output
- Make sure you're in the `source/` directory
- Try: `rm -Recurse -Force build && .\build_win.bat --vs`

### Problem: "Breakpoints not hit"
**Solution:**
- Ensure C++ project is built (Build → Rebuild All in VS)
- Check that DLLs in `bin/Release/` are recent
- Verify VS debugger is attached (Debug → Windows → Modules, look for your DLL)

**For more troubleshooting:** See `TESTING_AND_VERIFICATION.md` or `docs/developer/vs_cpp_debugging_setup.md`

---

## 💡 Tips & Tricks

1. **Keep MATLAB disabled while developing UI:**
   ```powershell
   .\build_win.bat --vs MATLAB=OFF
   ```
   Faster builds, fewer dependencies.

2. **Use Debug configuration for better symbols:**
   - In VS: Change `Release` to `Debug` in dropdown (if available)
   - Or rebuild with: `.\build_win.bat --vs --test`

3. **Re-generate solution after major CMake changes:**
   ```powershell
   rm -Recurse -Force build
   .\build_win.bat --vs
   ```

4. **Keep separate builds for iteration vs debugging:**
   - Fast iteration: `.\build_win.bat` (Ninja)
   - Debugging: `.\build_win.bat --vs` (Visual Studio)

---

## 📞 Need Help?

1. **Setup issues?** → See `docs/developer/vs_cpp_debugging_setup.md`
2. **Testing problems?** → See `TESTING_AND_VERIFICATION.md`
3. **Want to understand the design?** → See `ANSWERS_TO_YOUR_QUESTIONS.md`
4. **Questions about the workflow?** → See `docs/developer/workflow_reference.md`

---

## 🎉 You're All Set!

You now have professional C++ debugging setup integrated with MAUI. 

**To get started right now:**
```powershell
cd "C:\Users\bahaa\Documents\school\BME\senior design\Team5-\source"
.\build_win.bat --vs
start build\Team5Project.sln
```

Then set some breakpoints and press F5!

Happy debugging! 🚀
