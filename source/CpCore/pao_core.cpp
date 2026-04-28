#include "pao_core.h"
#include "DataManager.h"
#include "../MlCore/MatlabBridge.h" // Link to the Bridge
#include <cstring>
#include <mutex>
#include <string>

namespace {
std::string g_lastErrorMessage;
std::mutex g_errorMutex;

void SetLastErrorMessage(const std::string& msg) {
    std::lock_guard<std::mutex> lock(g_errorMutex);
    g_lastErrorMessage = msg;
}

int CopyToUserBuffer(const std::string& value, char* outBuffer, int bufferSize) {
    const int requiredSize = static_cast<int>(value.size()) + 1; // include trailing '\0'

    if (outBuffer == nullptr || bufferSize <= 0) {
        return requiredSize;
    }

    if (bufferSize < requiredSize) {
        outBuffer[0] = '\0';
        return -2;
    }

    std::memcpy(outBuffer, value.c_str(), static_cast<size_t>(requiredSize));
    return requiredSize - 1; // chars written, excluding trailing '\0'
}
}

// --- EXPORTED FUNCTION IMPLEMENTATIONS ---

int Native_CreatePatient(const char* name, const char* mrn) {
    return DataManager::Instance().CreatePatient(name, mrn);
}

int Native_CreateSession(int patientId, const char* name) {
    return DataManager::Instance().CreateSession(patientId, name);
}

int Native_AddMesh(int sessionId, const char* name, const char* path) {
    return DataManager::Instance().AddMesh(sessionId, name, path);
}

void Native_UpdateTransform(int meshId, float* matrixArray) {
    auto mesh = DataManager::Instance().GetMesh(meshId);
    if (mesh) {
        // Copy 16 floats from C# array to C++ array
        for (int i = 0; i < 16; i++) {
            mesh->transform[i] = matrixArray[i];
        }
    }
}

int Native_InitializeSession(SessionData data) {
    try {
        auto session = DataManager::Instance().GetSession(data.sessionId);
        if (session) {
            session->workingFolder = data.workingFolder;
            session->caseName = data.caseName;
            session->laterality = data.laterality;
            session->preOpOrPostOp = data.preOpOrPostOp;
        }

        MatlabBridge::Instance().InitializeSession(data.sessionId, data.workingFolder, data.caseName, data.laterality, data.preOpOrPostOp);
        
        // Push initial DEA parameters too
        Native_UpdateSession(data);
        
        return 0;
    } catch (const std::exception& ex) {
        SetLastErrorMessage(ex.what());
        std::cerr << "[CpCore] Native_InitializeSession failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
        SetLastErrorMessage("Unknown exception");
        std::cerr << "[CpCore] Native_InitializeSession failed: unknown exception" << std::endl;
        return -1;
    }
}

int Native_UpdateSession(SessionData data) {
    try {
        auto session = DataManager::Instance().GetSession(data.sessionId);
        if (session) {
            session->workingFolder = data.workingFolder;
            session->caseName = data.caseName;
            session->laterality = data.laterality;
            session->preOpOrPostOp = data.preOpOrPostOp;
        }

        // Sync with MATLAB DataModel
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "workingFolder", data.workingFolder);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "CaseName", data.caseName);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "LateralityValue", (double)data.laterality);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "PreOpOrPostOp", (double)data.preOpOrPostOp);

        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "bodyWeight", data.bodyWeight);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "apSpring", data.apSpring);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "mlSpring", data.mlSpring);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "tol", data.tolerance);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "maxIterations", (double)data.iterations);
        MatlabBridge::Instance().SetSessionProperty(data.sessionId, "gaitParams", data.gaitParams);

        return 0;
    } catch (const std::exception& ex) {
        SetLastErrorMessage(ex.what());
        std::cerr << "[CpCore] Native_UpdateSession failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
        SetLastErrorMessage("Unknown exception");
        std::cerr << "[CpCore] Native_UpdateSession failed: unknown exception" << std::endl;
        return -1;
    }
}

int Native_RunHipProcessAction(int sessionId, const char* action) {
    try {
        MatlabBridge::Instance().RunHipProcessAction(action, sessionId);
        return 0;
    } catch (const std::exception& ex) {
        SetLastErrorMessage(ex.what());
        std::cerr << "[CpCore] Native_RunHipProcessAction failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
        SetLastErrorMessage("Unknown exception");
        std::cerr << "[CpCore] Native_RunHipProcessAction failed: unknown exception" << std::endl;
        return -1;
    }
}

int Native_CancelSessionAction(int sessionId) {
    try {
        MatlabBridge::Instance().CancelSession(sessionId);
        return 0;
    } catch (const std::exception& ex) {
        SetLastErrorMessage(ex.what());
        std::cerr << "[CpCore] Native_CancelSessionAction failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
        SetLastErrorMessage("Unknown exception");
        std::cerr << "[CpCore] Native_CancelSessionAction failed: unknown exception" << std::endl;
        return -1;
    }
}

void Native_SetSessionPropertyString(int sessionId, const char* name, const char* value) {
    MatlabBridge::Instance().SetSessionProperty(sessionId, name, value);
}

void Native_SetSessionPropertyDouble(int sessionId, const char* name, double value) {
    MatlabBridge::Instance().SetSessionProperty(sessionId, name, value);
}

int Native_GetSessionPropertyJson(int sessionId, const char* name, char* outBuffer, int bufferSize) {
    try {
        if (!name || name[0] == '\0') {
            std::cerr << "[CpCore] Native_GetSessionPropertyJson failed: property name is null or empty." << std::endl;
            return -1;
        }

        const std::string json = MatlabBridge::Instance().GetSessionPropertyJson(sessionId, name);
        return CopyToUserBuffer(json, outBuffer, bufferSize);
    } catch (const std::exception& ex) {
        SetLastErrorMessage(ex.what());
        std::cerr << "[CpCore] Native_GetSessionPropertyJson failed: " << ex.what() << std::endl;
        if (std::string(ex.what()).find("GetPropertyJSON") != std::string::npos) {
            return -3;
        }
        return -1;
    } catch (...) {
        SetLastErrorMessage("Unknown exception");
        std::cerr << "[CpCore] Native_GetSessionPropertyJson failed: unknown exception" << std::endl;
        return -1;
    }
}

int Native_GetSessionDEAOutputJson(int sessionId, char* outBuffer, int bufferSize) {
    try {
        const std::string json = MatlabBridge::Instance().GetSessionDEAOutputJson(sessionId);
        return CopyToUserBuffer(json, outBuffer, bufferSize);
    } catch (const std::exception& ex) {
        SetLastErrorMessage(ex.what());
        std::cerr << "[CpCore] Native_GetSessionDEAOutputJson failed: " << ex.what() << std::endl;
        if (std::string(ex.what()).find("GetPropertyJSON") != std::string::npos) {
            return -3;
        }
        return -1;
    } catch (...) {
        SetLastErrorMessage("Unknown exception");
        std::cerr << "[CpCore] Native_GetSessionDEAOutputJson failed: unknown exception" << std::endl;
        return -1;
    }
}

int Native_GetLastErrorMessage(char* outBuffer, int bufferSize) {
    std::lock_guard<std::mutex> lock(g_errorMutex);
    return CopyToUserBuffer(g_lastErrorMessage, outBuffer, bufferSize);
}

