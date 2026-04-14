#pragma once



    #if defined(_WIN32) || defined(__CYGWIN__)
        // Windows
        #ifdef MLCORE_EXPORTS
            #define CP_API __declspec(dllexport)
        #else
            #define CP_API __declspec(dllimport)
        #endif
    #else
        // Mac / Linux (GCC & Clang)
        #ifdef MLCORE_EXPORTS
            #define CP_API __attribute__((visibility("default")))
        #else
            #define CP_API
        #endif
    #endif


// Data Management API
CP_API int Native_CreatePatient(const char* name, const char* mrn);
CP_API int Native_CreateSession(int patientId, const char* name);
CP_API int Native_AddMesh(int sessionId, const char* name, const char* path);

// Transform API (Syncs Gizmo with C++)
// Matrix is 16 floats (4x4)
CP_API void Native_UpdateTransform(int meshId, float* matrixArray);

// Pipeline API
CP_API void Native_RunPipeline_MakePatches(int meshId);

CP_API int Native_RunPipeline_ComputeDEA(
    int sessionId,
    double bodyWeight,
    int gaitProfile,
    double apSpring,
    double mlSpring,
    double maxStep,
    int maxIterations,
    double tol,
    double epsilon);