#include "pao_core.h"
#include "DataManager.h"
#include "../MlCore/MatlabBridge.h" // Link to the Bridge

// Path helpers — avoid <filesystem> to stay compatible with C++14/MSVC configs.
static std::string DirFromPath(const std::string& p) {
    size_t pos = p.find_last_of("/\\");
    return (pos == std::string::npos) ? "." : p.substr(0, pos);
}
static std::string FilenameFromPath(const std::string& p) {
    if (p.empty()) return "";
    size_t pos = p.find_last_of("/\\");
    return (pos == std::string::npos) ? p : p.substr(pos + 1);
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

        // Find named meshes in the session.
        // Names must match MeshRole enum value names from C# (role.ToString()).
        std::string femurPath, femurSbPath, femurCPath;
        std::string pelvisPath, pelvisSbPath, pelvisCPath;

        for (const auto& kv : session->meshes)
        {
            const auto& mesh = kv.second;
            if      (mesh->name == "Femur")           femurPath   = mesh->filePath;
            else if (mesh->name == "FemurSubchon")    femurSbPath = mesh->filePath;
            else if (mesh->name == "FemurCartilage")  femurCPath  = mesh->filePath;
            else if (mesh->name == "Pelvis")          pelvisPath  = mesh->filePath;
            else if (mesh->name == "PelvisSubchon")   pelvisSbPath = mesh->filePath;
            else if (mesh->name == "PelvisCartilage") pelvisCPath = mesh->filePath;
        }

        // Femur and Pelvis surface meshes are required; subchondral/cartilage are optional.
        if (femurPath.empty() || pelvisPath.empty())
            return -2;

        // MATLAB constructs full paths itself as [directoryModels, filesep, FileNameX],
        // so we must pass the directory separately and only the filename (not the full
        // path) for each mesh. All STL files are expected to live in the same folder.
        std::string modelsDir = DirFromPath(femurPath);

        std::string fileF   = FilenameFromPath(femurPath);
        std::string fileFSB = FilenameFromPath(femurSbPath);
        std::string fileFC  = FilenameFromPath(femurCPath);
        std::string fileP   = FilenameFromPath(pelvisPath);
        std::string filePSB = FilenameFromPath(pelvisSbPath);
        std::string filePC  = FilenameFromPath(pelvisCPath);

        if (!MatlabBridge::Instance().Initialize())
            return -3;

        MatlabBridge::Instance().ComputeDEA(
            modelsDir.c_str(),
            fileF.c_str(),
            fileFSB.c_str(),
            fileFC.c_str(),
            fileP.c_str(),
            filePSB.c_str(),
            filePC.c_str(),
            bodyWeight,
            gaitProfile,
            apSpring,
            mlSpring,
            maxStep,
            maxIterations,
            tol,
            epsilon
        );
=======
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
>>>>>>> main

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

void Native_SetSessionPropertyString(int sessionId, const char* name, const char* value) {
    MatlabBridge::Instance().SetSessionProperty(sessionId, name, value);
}

void Native_SetSessionPropertyDouble(int sessionId, const char* name, double value) {
    MatlabBridge::Instance().SetSessionProperty(sessionId, name, value);
}
