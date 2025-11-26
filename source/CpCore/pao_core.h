#pragma once

#define CP_API extern "C" __declspec(dllexport)

// Data Management API
CP_API int Native_CreatePatient(const char* name, const char* mrn);
CP_API int Native_CreateSession(int patientId, const char* name);
CP_API int Native_AddMesh(int sessionId, const char* name, const char* path);

// Transform API (Syncs Gizmo with C++)
// Matrix is 16 floats (4x4)
CP_API void Native_UpdateTransform(int meshId, float* matrixArray);

// Pipeline API
CP_API void Native_RunPipeline_MakePatches(int meshId);