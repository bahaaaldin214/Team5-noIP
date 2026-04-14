#include "pao_core.h"
#include "DataManager.h"
#include "../MlCore/MatlabBridge.h" // Link to the Bridge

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

int Native_InitializeSession(int sessionId, const char* workingFolder, const char* caseName, int laterality, int preOpPostOp) {
    try {
        auto session = DataManager::Instance().GetSession(sessionId);
        if (session) {
            session->workingFolder = workingFolder;
            session->caseName = caseName;
            session->laterality = laterality;
            session->preOpOrPostOp = preOpPostOp;
        }

        MatlabBridge::Instance().InitializeSession(sessionId, workingFolder, caseName, laterality, preOpPostOp);
        return 0;
    } catch (...) {
        return -1;
    }
}

int Native_RunHipProcessAction(int sessionId, const char* action) {
    try {
        MatlabBridge::Instance().RunHipProcessAction(action, sessionId);
        return 0;
    } catch (...) {
        return -1;
    }
}

void Native_SetSessionPropertyString(int sessionId, const char* name, const char* value) {
    MatlabBridge::Instance().SetSessionProperty(sessionId, name, value);
}

void Native_SetSessionPropertyDouble(int sessionId, const char* name, double value) {
    MatlabBridge::Instance().SetSessionProperty(sessionId, name, value);
}
