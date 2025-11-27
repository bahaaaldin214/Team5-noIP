#include "stdafx.h"

#include "MatlabBridge.h"
#include "Run_DEALib.h"
#include <iostream>

MatlabBridge& MatlabBridge::Instance() {
    static MatlabBridge instance;
    return instance;
}


static int MyPrintHandler(const char* s) {
    // Forward to Visual Studio Output window for debugging
    OutputDebugStringA(s); 
	std::cout << s <<std::endl; // Also print to console
    return strlen(s); // return number of chars "written"
}

static int MyErrorHandler(const char* s) {
    OutputDebugStringA(s);
	std::cerr << s << std::endl;
    return strlen(s);
}

bool MatlabBridge::Initialize() {
    std::lock_guard<std::mutex> lock(_mtx);
    if (isInitialized) return true;

    // Define options strictly
    // -nodisplay: Essential for background processing in a GUI app
    // -logfile: Captures the specific error if it fails
    const char* options[] = {
        "-logfile",
        "-nojvm",
        "mcr_error_log.txt"
    };


    if (!mclInitializeApplication(options, std::size(options))) {
        std::cerr << "[MlCore] Error: mclInitializeApplication failed." << std::endl;
        return false;
    }

    // Initialize the library
    if (!Run_DEALibInitializeWithHandlers(MyPrintHandler, MyErrorHandler)) {
        std::cerr << "[MlCore] Error: Run_DEALibInitialize failed." << std::endl;

        // Print detailed MATLAB error to debugger
        const char* msg = mclGetLastErrorMessage();
        std::cerr << msg << std::endl;

        return false;
    }

    isInitialized = true;
    std::cout << "[MlCore] MATLAB Runtime Initialized." << std::endl;
    return true;
}

void MatlabBridge::Terminate() {
    std::lock_guard<std::mutex> lock(_mtx);
    if (isInitialized) {
        Run_DEALibTerminate();
        isInitialized = false;
    }
}

mwArray CreateVWStruct(const char* filePath) {
    const char* fields[] = { "ActiveFile", "CurrentAxes" };
    mwArray vwStruct(1, 1, 2, fields);
    vwStruct.Get("ActiveFile", 1, 1).Set(mwArray(filePath));
    vwStruct.Get("CurrentAxes", 1, 1).Set(mwArray(0));
    return vwStruct;
}

void MatlabBridge::MakePatches(const char* filePath) {
    // Lock effectively serializes all MATLAB calls
    std::lock_guard<std::mutex> lock(_mtx);

    // Note: We don't call Initialize() here directly because Initialize() also locks.
    // Since we used std::mutex (non-recursive), calling Initialize() from here would deadlock.
    // Instead, we check the flag directly or use a recursive_mutex if we wanted that pattern.
    // For simplicity, we just check the flag here assuming single-threaded logic inside the lock.
    if (!isInitialized) {
        
        if (!Run_DEALibInitializeWithHandlers(NULL, 0) || !Run_DEALibInitialize()) {
            std::cerr << "Failed to auto-init MCR." << std::endl;
            return;
        }
        isInitialized = true;
    }

    try {
        std::cout << "[MlCore] Calling makePatches_Willey..." << std::endl;
        mwArray vw = CreateVWStruct(filePath);
        makePatches_Willey(vw);
        std::cout << "[MlCore] makePatches_Willey completed." << std::endl;
    }
    catch (const mwException& e) {
        std::cerr << "[MlCore] MATLAB Exception: " << e.what() << std::endl;
    }
}

void MatlabBridge::CalculateNormals(const char* filePath) {
    std::lock_guard<std::mutex> lock(_mtx);
    // Similar implementation...
}