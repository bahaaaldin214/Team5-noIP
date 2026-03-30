#pragma once
#include "stdafx.h"
#include <mutex>

#ifdef USE_MATLAB
#include "current.h"
#endif

class LIB_MLCORE_C_API MatlabBridge
{
private:
    bool isInitialized = false;
    std::mutex _mtx;


public:
    static MatlabBridge& Instance();

    bool Initialize();
    void Terminate();

    void ComputeDEA(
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
        double epsilon);
};