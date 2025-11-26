#include "stdafx.h"

#include "MatlabBridge.h"
#include "Run_DEALib.h"
#include <iostream>

MatlabBridge& MatlabBridge::Instance() {
    static MatlabBridge instance;
    return instance;
}

bool MatlabBridge::Initialize() {
    // Lock ensures only one thread initializes the engine
    std::lock_guard<std::mutex> lock(_mtx);

    if (isInitialized) return true;

    if (!Run_DEALibInitializeWithHandlers(NULL, 0)) {
        std::cerr << "[MlCore] Error: Could not initialize MATLAB Runtime." << std::endl;
        return false;
    }

    if (!Run_DEALibInitialize()) {
        std::cerr << "[MlCore] Error: Could not initialize Run_DEALib." << std::endl;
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
        // Temporary unlock to allow Initialize to take the lock? 
        // Or better: Just inline the check.
        // Since Initialize() is public and locked, we should have a private internal init 
        // or just rely on the user to init. 
        // For robustness, let's just do the check here without calling the public locked method.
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