#include "stdafx.h"
#include "MatlabBridge.h"
#include <iostream>



MatlabBridge& MatlabBridge::Instance() {
    static MatlabBridge instance;
    return instance;
}

#ifdef USE_MATLAB

static int MyPrintHandler(const char* s) {
#if defined(_WIN32)
    // Forward to Visual Studio Output window for debugging
    OutputDebugStringA(s);
#endif
    std::cout << s << std::endl; // Also print to console
    return strlen(s); // return number of chars "written"
}

static int MyErrorHandler(const char* s) {
#if defined(_WIN32)
    OutputDebugStringA(s);
#endif
    std::cerr << s << std::endl;
    return strlen(s);
}


mwArray CreateVWStruct(const char* filePath) {
    const char* fields[] = { "ActiveFile", "CurrentAxes" };
    mwArray vwStruct(1, 1, 2, fields);
    vwStruct.Get("ActiveFile", 1, 1).Set(mwArray(filePath));
    vwStruct.Get("CurrentAxes", 1, 1).Set(mwArray(0));
    return vwStruct;
}

#endif // USE_MATLAB



bool MatlabBridge::Initialize() {
    std::lock_guard<std::mutex> lock(_mtx);
    if (isInitialized) return true;

#ifdef USE_MATLAB
    const char* options[] = {
        "-logfile",
        "-nojvm",
        "mcr_error_log.txt"
    };

    if (!mclInitializeApplication(options, std::size(options))) {
        std::cerr << "[MlCore] Error: mclInitializeApplication failed." << std::endl;
        return false;
    }

    if (!Run_DEALibInitializeWithHandlers(MyPrintHandler, MyErrorHandler)) {
        std::cerr << "[MlCore] Error: Run_DEALibInitialize failed." << std::endl;
        const char* msg = mclGetLastErrorMessage();
        std::cerr << msg << std::endl;
        return false;
    }

    isInitialized = true;
    std::cout << "[MlCore] MATLAB Runtime Initialized." << std::endl;
    return true;

#else
    // Dummy implementation when MATLAB is not available
    std::cerr << "[MlCore] WARNING: MATLAB is disabled. Initialize() bypassed." << std::endl;
	throw std::runtime_error("MATLAB functionality is disabled. Cannot initialize.");
    return false;
#endif
}

void MatlabBridge::Terminate() {
    std::lock_guard<std::mutex> lock(_mtx);
    if (isInitialized) {
#ifdef USE_MATLAB
        Run_DEALibTerminate();
#endif
        isInitialized = false;
        std::cout << "[MlCore] MATLAB Runtime Terminated." << std::endl;
		throw std::runtime_error("MATLAB Runtime terminated. All MATLAB functionality is now disabled.");
    }
}

void MatlabBridge::MakePatches(const char* filePath) {
    std::lock_guard<std::mutex> lock(_mtx);

#ifdef USE_MATLAB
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
#else
    std::cerr << "[MlCore] WARNING: MATLAB is disabled. MakePatches(\"" << filePath << "\") ignored." << std::endl;
	throw std::runtime_error("MATLAB functionality is disabled. Cannot make patches.");
#endif
}

//sample implementation - replace with actual logic as needed
void MatlabBridge::CalculateNormals(const char* filePath) {
    std::lock_guard<std::mutex> lock(_mtx);

#ifdef USE_MATLAB
    // Assuming identical initialize logic...
    if (!isInitialized) {
        if (!Run_DEALibInitializeWithHandlers(NULL, 0) || !Run_DEALibInitialize()) {
            std::cerr << "Failed to auto-init MCR." << std::endl;
            return;
        }
        isInitialized = true;
    }

    try {
        std::cout << "[MlCore] Calling CalculateNormals..." << std::endl;
        mwArray vw = CreateVWStruct(filePath);
        // Do normal calculation here
        std::cout << "[MlCore] CalculateNormals completed." << std::endl;
    }
    catch (const mwException& e) {
        std::cerr << "[MlCore] MATLAB Exception: " << e.what() << std::endl;
    }
#else
    std::cerr << "[MlCore] WARNING: MATLAB is disabled. CalculateNormals(\"" << filePath << "\") ignored." << std::endl;
	throw std::runtime_error("MATLAB functionality is disabled. Cannot calculate normals.");
#endif
}