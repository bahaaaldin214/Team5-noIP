#pragma once
#include "stdafx.h"

#ifdef USE_MATLAB
#include "Run_DEALib.h" 
#endif

class LIB_Run_DEALib_C_API MatlabBridge {
private:
    bool isInitialized = false;
    std::mutex _mtx; // Protects the MCR state

public:
    static MatlabBridge& Instance();

    bool Initialize();
    void Terminate();

    // Pipeline Methods
    void MakePatches(const char* filePath);
    void CalculateNormals(const char* filePath);
};