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


int Native_RunPipeline_ComputeDEA(
    int sessionId,
    double bodyWeight,
    int gaitProfile,
    double apSpring,
    double mlSpring,
    double maxStep,
    int maxIterations,
    double tol,
    double epsilon)
{
    try
    {
        auto session = DataManager::Instance().GetSession(sessionId);
        if (!session)
            return -1;

        // Example: find named meshes in the session
        std::string femurPath, femurSbPath, femurCPath;
        std::string pelvisPath, pelvisSbPath, pelvisCPath;

        for (const auto& kv : session->meshes)
        {
            const auto& mesh = kv.second;
            if (mesh->name == "Femur") femurPath = mesh->filePath;
            else if (mesh->name == "FemurSB") femurSbPath = mesh->filePath;
            else if (mesh->name == "FemurC") femurCPath = mesh->filePath;
            else if (mesh->name == "Pelvis") pelvisPath = mesh->filePath;
            else if (mesh->name == "PelvisSB") pelvisSbPath = mesh->filePath;
            else if (mesh->name == "PelvisC") pelvisCPath = mesh->filePath;
        }

        if (femurPath.empty() || pelvisPath.empty())
            return -2;

        if (!MatlabBridge::Instance().Initialize())
            return -3;

        MatlabBridge::Instance().ComputeDEA(
            "C:/models",   // or derive from paths
            femurPath.c_str(),
            femurSbPath.c_str(),
            femurCPath.c_str(),
            pelvisPath.c_str(),
            pelvisSbPath.c_str(),
            pelvisCPath.c_str(),
            bodyWeight,
            gaitProfile,
            apSpring,
            mlSpring,
            maxStep,
            maxIterations,
            tol,
            epsilon
        );

        return 0;
    }
    catch (...)
    {
        return -100;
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
