#pragma once
#include "ml_stdafx.h"
#include <mutex>
#include <map>
#include <memory>
#include "DataModel.h"

#ifdef USE_MATLAB
#include "current.h"
#endif

class LIB_MLCORE_C_API MatlabBridge
{
private:
    bool InitializeUnlocked();
    bool isInitialized = false;
    std::mutex _mtx;
    
#ifdef USE_MATLAB
    // Store C++ wrapper objects for each session
    std::map<int, std::shared_ptr<DataModel>> sessionDataModels;
#endif

public:
    static MatlabBridge& Instance();

    bool Initialize();
    void Terminate();

    // Pipeline Methods
    void RunHipProcessAction(const char* action, int sessionId);
    void InitializeSession(int sessionId, const char* workingFolder, const char* caseName, int laterality, int preOpPostOp);
    void CancelSession(int sessionId);
    
    // Generic property setting for a session
    void SetSessionProperty(int sessionId, const char* name, const char* value);
    void SetSessionProperty(int sessionId, const char* name, double value);
    std::string GetSessionPropertyJson(int sessionId, const char* name);
    std::string GetSessionDEAOutputJson(int sessionId);
};
