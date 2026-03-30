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

    if (!ComputeDEA2024bInitializeWithHandlers(MyPrintHandler, MyErrorHandler)) {
        std::cerr << "[MlCore] Error: ComputeDEA2024bInitialize failed." << std::endl;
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
        ComputeDEA2024bTerminate();
#endif
        isInitialized = false;
        std::cout << "[MlCore] MATLAB Runtime Terminated." << std::endl;
		throw std::runtime_error("MATLAB Runtime terminated. All MATLAB functionality is now disabled.");
    }
}
void MatlabBridge::ComputeDEA(
    const char* directoryModels,
    const char* fileNameF,
    const char* fileNameFSB,
    const char* fileNameFC,
    const char* fileNameP,
    const char* fileNamePSB,
    const char* fileNamePC,
    double bodyWeight,
    int gaitProfile,
    double apSpring,
    double mlSpring,
    double maxStep,
    int maxIterations,
    double tol,
    double epsilon)
{
    std::lock_guard<std::mutex> lock(_mtx);

#ifndef USE_MATLAB
    throw std::runtime_error("MATLAB functionality is disabled.");
#else
    if (!isInitialized && !Initialize())
        throw std::runtime_error("Failed to initialize MATLAB runtime.");

    try
    {
        mwArray mwDirectoryModels(directoryModels);
        mwArray mwFileNameF(fileNameF);
        mwArray mwFileNameFSB(fileNameFSB);
        mwArray mwFileNameFC(fileNameFC);
        mwArray mwFileNameP(fileNameP);
        mwArray mwFileNamePSB(fileNamePSB);
        mwArray mwFileNamePC(fileNamePC);
        mwArray mwBodyWeight(bodyWeight);
        mwArray mwGaitProfile(static_cast<double>(gaitProfile));
        mwArray mwAPspring(apSpring);
        mwArray mwMLspring(mlSpring);
        mwArray mwMaxStep(maxStep);
        mwArray mwMaxIterations(static_cast<double>(maxIterations));
        mwArray mwTol(tol);
        mwArray mwEpsilon(epsilon);

        ComputeDEAUpdated_R2024b(
            mwDirectoryModels,
            mwFileNameF,
            mwFileNameFSB,
            mwFileNameFC,
            mwFileNameP,
            mwFileNamePSB,
            mwFileNamePC,
            mwBodyWeight,
            mwGaitProfile,
            mwAPspring,
            mwMLspring,
            mwMaxStep,
            mwMaxIterations,
            mwTol,
            mwEpsilon
        );
    }
    catch (const mwException& e)
    {
        throw std::runtime_error(e.what());
    }
#endif
}