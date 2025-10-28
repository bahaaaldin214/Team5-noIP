// pao_core.h
#pragma once
#include <stdint.h>

#ifdef _WIN32
#ifdef PAOCORE_BUILD
#define PAO_API __declspec(dllexport)
#else
#define PAO_API __declspec(dllimport)
#endif
#define PAO_CALL __cdecl
#else
#define PAO_API __attribute__((visibility("default")))
#define PAO_CALL
#endif

#ifdef __cplusplus
extern "C" {
#endif

    // Opaque native handle types
    typedef void* pao_handle_t;

    // Mirrors your C# blittable structs (sequential)
    typedef struct PaoParams {
        double CutThicknessMm;
        double ToolRadiusMm;
        int32_t EnableSmoothing;
        double SmoothLambda;
    } PaoParams;

    typedef struct DeaParams {
        int32_t MaxIters;
        double  Tolerance;
        double  StepSize;
        int32_t Threads;                // 0 = auto
        int32_t EnableCollisionChecks;  // 0/1
    } DeaParams;

    typedef struct AlignParams {
        int32_t Method;      // 0=ICP,1=Landmarks,...
        double  MaxDistance;
        int32_t MaxIters;
    } AlignParams;

    // ---------- Lifecycle ----------
    PAO_API bool   PAO_CALL pao_init(void);
    PAO_API void   PAO_CALL pao_shutdown(void);
    PAO_API const char* PAO_CALL pao_get_last_error(void);
    typedef void (PAO_CALL* pao_log_cb)(int level, const char* utf8);
    typedef void (PAO_CALL* pao_progress_cb)(double fraction, const char* utf8 /*nullable*/);
    PAO_API void   PAO_CALL pao_set_logger(pao_log_cb logger /*nullable*/);
    PAO_API void   PAO_CALL pao_set_progress_callback(pao_progress_cb cb /*nullable*/);

    // ---------- Mesh I/O ----------
    // Strategy: a "mesh" handle owns a working file path on disk (e.g., STL/PLY).
    PAO_API pao_handle_t PAO_CALL pao_load_mesh(const char* pathUtf8);
    PAO_API pao_handle_t PAO_CALL pao_create_mesh_from_arrays(const double* verticesXYZ, int32_t vertexCount,
        const int32_t* triIndices, int32_t triCount);
    PAO_API bool         PAO_CALL pao_save_mesh(pao_handle_t mesh, const char* pathUtf8);
    PAO_API void         PAO_CALL pao_free_handle(pao_handle_t h);

    // ---------- Pipeline ----------
    PAO_API bool         PAO_CALL pao_preprocess(pao_handle_t mesh);
    PAO_API bool         PAO_CALL pao_align(pao_handle_t src, pao_handle_t dst, const AlignParams* p);
    PAO_API pao_handle_t PAO_CALL pao_pao_cut(pao_handle_t input, const PaoParams* p);
    PAO_API pao_handle_t PAO_CALL pao_dea_solve(pao_handle_t mesh, const DeaParams* p, const int32_t* cancelFlag /*0/1 or null*/);

    // ---------- Results ----------
    PAO_API bool         PAO_CALL pao_get_scalar_field_info(pao_handle_t result, int32_t* outCount);
    PAO_API bool         PAO_CALL pao_copy_scalar_field(pao_handle_t result, double* outBuffer, int32_t count);

    // ---------- Rendering (optional no-op placeholders) ----------
    PAO_API bool         PAO_CALL pao_attach_render_target(void* nativeSurface);
    PAO_API void         PAO_CALL pao_render_frame(void);

#ifdef __cplusplus
}
#endif
