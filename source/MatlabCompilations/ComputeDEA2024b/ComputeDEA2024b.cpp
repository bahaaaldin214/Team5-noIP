//
// MATLAB Compiler: 23.2 (R2023b)
// Date: Mon Mar 16 17:04:10 2026
// Arguments:
// "-B""macro_default""-W""cpplib:ComputeDEA2024b""-T""link:lib""ComputeDEAUpdat
// ed_R2024b.m"
//

#define EXPORTING_ComputeDEA2024b 1
#include "ComputeDEA2024b.h"

static HMCRINSTANCE _mcr_inst = NULL; /* don't use nullptr; this may be either C or C++ */

#if defined( _MSC_VER) || defined(__LCC__) || defined(__MINGW64__)
#ifdef __LCC__
#undef EXTERN_C
#endif
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#define NOMINMAX
#include <windows.h>
#undef interface

static char path_to_dll[_MAX_PATH];

BOOL WINAPI DllMain(HINSTANCE hInstance, DWORD dwReason, void *pv)
{
    if (dwReason == DLL_PROCESS_ATTACH)
    {
        if (GetModuleFileName(hInstance, path_to_dll, _MAX_PATH) == 0)
            return FALSE;
    }
    else if (dwReason == DLL_PROCESS_DETACH)
    {
    }
    return TRUE;
}
#endif
#ifdef __cplusplus
extern "C" { // sbcheck:ok:extern_c
#endif

static int mclDefaultPrintHandler(const char *s)
{
    return mclWrite(1 /* stdout */, s, sizeof(char)*strlen(s));
}

#ifdef __cplusplus
} /* End extern C block */
#endif

#ifdef __cplusplus
extern "C" { // sbcheck:ok:extern_c
#endif

static int mclDefaultErrorHandler(const char *s)
{
    int written = 0;
    size_t len = 0;
    len = strlen(s);
    written = mclWrite(2 /* stderr */, s, sizeof(char)*len);
    if (len > 0 && s[ len-1 ] != '\n')
        written += mclWrite(2 /* stderr */, "\n", sizeof(char));
    return written;
}

#ifdef __cplusplus
} /* End extern C block */
#endif

/* This symbol is defined in shared libraries. Define it here
 * (to nothing) in case this isn't a shared library. 
 */
#ifndef LIB_ComputeDEA2024b_C_API
#define LIB_ComputeDEA2024b_C_API /* No special import/export declaration */
#endif

LIB_ComputeDEA2024b_C_API 
bool MW_CALL_CONV ComputeDEA2024bInitializeWithHandlers(
    mclOutputHandlerFcn error_handler,
    mclOutputHandlerFcn print_handler)
{
    int bResult = 0;
    if (_mcr_inst)
        return true;
    if (!mclmcrInitialize())
        return false;
    if (!GetModuleFileName(GetModuleHandle("ComputeDEA2024b"), path_to_dll, _MAX_PATH))
        return false;
    {
        mclCtfStream ctfStream = 
            mclGetEmbeddedCtfStream(path_to_dll);
        if (ctfStream) {
            bResult = mclInitializeComponentInstanceEmbedded(&_mcr_inst,
                                                             error_handler, 
                                                             print_handler,
                                                             ctfStream,
                                                             NULL);
            mclDestroyStream(ctfStream);
        } else {
            bResult = 0;
        }
    }  
    if (!bResult)
    return false;
    return true;
}

LIB_ComputeDEA2024b_C_API 
bool MW_CALL_CONV ComputeDEA2024bInitialize(void)
{
    return ComputeDEA2024bInitializeWithHandlers(mclDefaultErrorHandler, 
                                               mclDefaultPrintHandler);
}

LIB_ComputeDEA2024b_C_API 
void MW_CALL_CONV ComputeDEA2024bTerminate(void)
{
    if (_mcr_inst)
        mclTerminateInstance(&_mcr_inst);
}

LIB_ComputeDEA2024b_C_API 
void MW_CALL_CONV ComputeDEA2024bPrintStackTrace(void) 
{
    char** stackTrace;
    int stackDepth = mclGetStackTrace(&stackTrace);
    int i;
    for(i=0; i<stackDepth; i++)
    {
        mclWrite(2 /* stderr */, stackTrace[i], sizeof(char)*strlen(stackTrace[i]));
        mclWrite(2 /* stderr */, "\n", sizeof(char)*strlen("\n"));
    }
    mclFreeStackTrace(&stackTrace, stackDepth);
}


LIB_ComputeDEA2024b_C_API 
bool MW_CALL_CONV mlxComputeDEAUpdated_R2024b(int nlhs, mxArray *plhs[], int nrhs, 
                                              mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "ComputeDEAUpdated_R2024b", nlhs, plhs, nrhs, prhs);
}

LIB_ComputeDEA2024b_CPP_API 
void MW_CALL_CONV ComputeDEAUpdated_R2024b(const mwArray& directoryModels, const mwArray& 
                                           FileNameF, const mwArray& FileNameFSB, const 
                                           mwArray& FileNameFC, const mwArray& FileNameP, 
                                           const mwArray& FileNamePSB, const mwArray& 
                                           FileNamePC, const mwArray& bodyWeight, const 
                                           mwArray& gaitProfile, const mwArray& APspring, 
                                           const mwArray& MLspring, const mwArray& 
                                           maxStep, const mwArray& maxIterations, const 
                                           mwArray& tol, const mwArray& epsilon)
{
    mclcppMlfFeval(_mcr_inst, "ComputeDEAUpdated_R2024b", 0, 0, 15, &directoryModels, &FileNameF, &FileNameFSB, &FileNameFC, &FileNameP, &FileNamePSB, &FileNamePC, &bodyWeight, &gaitProfile, &APspring, &MLspring, &maxStep, &maxIterations, &tol, &epsilon);
}

