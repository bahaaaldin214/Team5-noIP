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
        std::cerr << "[CpCore] Native_InitializeSession failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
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

        /*
        Real properties are:
           properties
        % 1) Base Properties (untyped, behaves like normal struct fields)
        workingFolder = ''
        CaseName      = ''
        PreOpOrPostOp = 1
        Laterality    = struct('Value', 1)
        ClickedPoints = []

        % 2) Outputs / Transforms
        Pelvis_CT_2_Aligned = eye(4)
        Femur_CT_2_Aligned  = eye(4)
        NeckAxis = []

        % 3) Surfaces
        CTSpace_Surfaces = struct()

        % 4) Other
        IsolatedPAOFragment = struct('vertices', [], 'faces', [])
    end
        
        */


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
        std::cerr << "[CpCore] Native_UpdateSession failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
        std::cerr << "[CpCore] Native_UpdateSession failed: unknown exception" << std::endl;
        return -1;
    }
}

int Native_RunHipProcessAction(int sessionId, const char* action) {
    try {
        MatlabBridge::Instance().RunHipProcessAction(action, sessionId);
        return 0;
    } catch (const std::exception& ex) {
        std::cerr << "[CpCore] Native_RunHipProcessAction failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
        std::cerr << "[CpCore] Native_RunHipProcessAction failed: unknown exception" << std::endl;
        return -1;
    }
}

int Native_CancelSessionAction(int sessionId) {
    try {
        MatlabBridge::Instance().CancelSession(sessionId);
        return 0;
    } catch (const std::exception& ex) {
        std::cerr << "[CpCore] Native_CancelSessionAction failed: " << ex.what() << std::endl;
        return -1;
    } catch (...) {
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
