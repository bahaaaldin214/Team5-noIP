#pragma once

#if defined(_WIN32)
#define CP_API __declspec(dllexport)
#elif defined(__APPLE__) || defined(__linux__)
#define CP_API __attribute__((visibility("default")))
#else
#define CP_API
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