#pragma once

#include "stdafx.h"

#if defined(_WIN32) || defined(__CYGWIN__)
    // Windows
    #if defined(CPCORE_TEST_EXE)
        #define CP_API
    #elif defined(CPCORE_EXPORTS)
        #define CP_API __declspec(dllexport)
    #else
        #define CP_API __declspec(dllimport)
    #endif
#else
    // Mac / Linux (GCC & Clang)
    #if defined(CPCORE_TEST_EXE)
        #define CP_API
    #elif defined(CPCORE_EXPORTS)
        #define CP_API __attribute__((visibility("default")))
    #else
        #define CP_API
    #endif
#endif

extern "C" {

// Data Transfer Struct for Sessions
#pragma pack(push, 1)
struct SessionData {
    int sessionId;
    const char* workingFolder;
    const char* caseName;
    int laterality;
    int preOpOrPostOp;

    // DEA Parameters
    double bodyWeight;
    double apSpring;
    double mlSpring;
    double tolerance;
    int iterations;
    const char* gaitParams;
};
#pragma pack(pop)

// Data Management API
CP_API int Native_CreatePatient(const char* name, const char* mrn);
CP_API int Native_CreateSession(int patientId, const char* name);
CP_API int Native_AddMesh(int sessionId, const char* name, const char* path);

// Transform API (Syncs Gizmo with C++)
CP_API void Native_UpdateTransform(int meshId, float* matrixArray);

// Pipeline API
<<<<<<< HEAD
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
=======
CP_API int Native_InitializeSession(SessionData data);
CP_API int Native_UpdateSession(SessionData data);
CP_API int Native_RunHipProcessAction(int sessionId, const char* action);

// Generic Property API
CP_API void Native_SetSessionPropertyString(int sessionId, const char* name, const char* value);
CP_API void Native_SetSessionPropertyDouble(int sessionId, const char* name, double value);

} // extern "C"
>>>>>>> main
