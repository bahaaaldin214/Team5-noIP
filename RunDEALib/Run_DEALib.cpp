//
// MATLAB Compiler: 23.2 (R2023b)
// Date: Mon Nov 24 21:06:22 2025
// Arguments:
// "-B""macro_default""-v""-W""cpplib:Run_DEALib""-T""link:lib""C:\Users\nick\Do
// wnloads\Dependancy\Run_DEA_HollyCode.m""C:\Users\nick\Downloads\Dependancy\Br
// uteForce_Optimization.m""C:\Users\nick\Downloads\Dependancy\Calc_Over_Exposur
// e.m""C:\Users\nick\Downloads\Dependancy\ConvertGrayVals2Isosurfaces.m""C:\Use
// rs\nick\Downloads\Dependancy\Cut_PAO_Python.m""C:\Users\nick\Downloads\Depend
// ancy\Pelvis_Alignment.m""C:\Users\nick\Downloads\Dependancy\Perform_OCP.m""C:
// \Users\nick\Downloads\Dependancy\Prox_Dist_Femur_Alignment.m""C:\Users\nick\D
// ownloads\Dependancy\Proximal_Femur_Only_automaticFemoralCS.m""C:\Users\nick\D
// ownloads\Dependancy\RegionalSubchondralBoneGeneration.m""C:\Users\nick\Downlo
// ads\Dependancy\Regional_Contact_Stresses.m""C:\Users\nick\Downloads\Dependanc
// y\Run_DEA_PostOpModel1_New.m""C:\Users\nick\Downloads\Dependancy\Run_DEA_Post
// OpModel2_New.m""C:\Users\nick\Downloads\Dependancy\SmoothCartilage_No_Min_JSW
// _Un_Overlap.m""C:\Users\nick\Downloads\Dependancy\SubdivideAcetabularCartilag
// e.m""C:\Users\nick\Downloads\Dependancy\UniformCartilageProjection.m""C:\User
// s\nick\Downloads\Dependancy\integrated.m""C:\Users\nick\Downloads\Dependancy\
// loadSurfaces_Willey.m""C:\Users\nick\Downloads\Dependancy\makeHGTFobjects.m""
// C:\Users\nick\Downloads\Dependancy\makePatches_Willey.m""C:\Users\nick\Downlo
// ads\Dependancy\meshFaceNormals.m""C:\Users\nick\Downloads\Dependancy\patchfac
// efcn.m""C:\Users\nick\Downloads\Dependancy\transformPoint3d.m"
//

#define EXPORTING_Run_DEALib 1
#include "Run_DEALib.h"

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
#ifndef LIB_Run_DEALib_C_API
#define LIB_Run_DEALib_C_API /* No special import/export declaration */
#endif

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV Run_DEALibInitializeWithHandlers(
    mclOutputHandlerFcn error_handler,
    mclOutputHandlerFcn print_handler)
{
    int bResult = 0;
    if (_mcr_inst)
        return true;
    if (!mclmcrInitialize())
        return false;
    if (!GetModuleFileName(GetModuleHandle("Run_DEALib"), path_to_dll, _MAX_PATH))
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

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV Run_DEALibInitialize(void)
{
    return Run_DEALibInitializeWithHandlers(mclDefaultErrorHandler, 
                                          mclDefaultPrintHandler);
}

LIB_Run_DEALib_C_API 
void MW_CALL_CONV Run_DEALibTerminate(void)
{
    if (_mcr_inst)
        mclTerminateInstance(&_mcr_inst);
}

LIB_Run_DEALib_C_API 
void MW_CALL_CONV Run_DEALibPrintStackTrace(void) 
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


LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRun_DEA_HollyCode(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                       *prhs[])
{
    return mclFeval(_mcr_inst, "Run_DEA_HollyCode", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxBruteForce_Optimization(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                             *prhs[])
{
    return mclFeval(_mcr_inst, "BruteForce_Optimization", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxCalc_Over_Exposure(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                        *prhs[])
{
    return mclFeval(_mcr_inst, "Calc_Over_Exposure", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxConvertGrayVals2Isosurfaces(int nlhs, mxArray *plhs[], int nrhs, 
                                                 mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "ConvertGrayVals2Isosurfaces", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxCut_PAO_Python(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "Cut_PAO_Python", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxPelvis_Alignment(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                      *prhs[])
{
    return mclFeval(_mcr_inst, "Pelvis_Alignment", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxPerform_OCP(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "Perform_OCP", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxProx_Dist_Femur_Alignment(int nlhs, mxArray *plhs[], int nrhs, 
                                               mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "Prox_Dist_Femur_Alignment", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxProximal_Femur_Only_automaticFemoralCS(int nlhs, mxArray *plhs[], 
                                                            int nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "Proximal_Femur_Only_automaticFemoralCS", nlhs, plhs, 
                  nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRegionalSubchondralBoneGeneration(int nlhs, mxArray *plhs[], int 
                                                       nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "RegionalSubchondralBoneGeneration", nlhs, plhs, nrhs, 
                  prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRegional_Contact_Stresses(int nlhs, mxArray *plhs[], int nrhs, 
                                               mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "Regional_Contact_Stresses", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRun_DEA_PostOpModel1_New(int nlhs, mxArray *plhs[], int nrhs, 
                                              mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "Run_DEA_PostOpModel1_New", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRun_DEA_PostOpModel2_New(int nlhs, mxArray *plhs[], int nrhs, 
                                              mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "Run_DEA_PostOpModel2_New", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxSmoothCartilage_No_Min_JSW_Un_Overlap(int nlhs, mxArray *plhs[], int 
                                                           nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "SmoothCartilage_No_Min_JSW_Un_Overlap", nlhs, plhs, nrhs, 
                  prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxSubdivideAcetabularCartilage(int nlhs, mxArray *plhs[], int nrhs, 
                                                  mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "SubdivideAcetabularCartilage", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxUniformCartilageProjection(int nlhs, mxArray *plhs[], int nrhs, 
                                                mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "UniformCartilageProjection", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxIntegrated(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "integrated", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxLoadSurfaces_Willey(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                         *prhs[])
{
    return mclFeval(_mcr_inst, "loadSurfaces_Willey", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxMakeHGTFobjects(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "makeHGTFobjects", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxMakePatches_Willey(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                        *prhs[])
{
    return mclFeval(_mcr_inst, "makePatches_Willey", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxMeshFaceNormals(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "meshFaceNormals", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxPatchfacefcn(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[])
{
    return mclFeval(_mcr_inst, "patchfacefcn", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxTransformPoint3d(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                      *prhs[])
{
    return mclFeval(_mcr_inst, "transformPoint3d", nlhs, plhs, nrhs, prhs);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Run_DEA_HollyCode(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Run_DEA_HollyCode", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV BruteForce_Optimization(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "BruteForce_Optimization", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Calc_Over_Exposure(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Calc_Over_Exposure", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV ConvertGrayVals2Isosurfaces(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "ConvertGrayVals2Isosurfaces", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Cut_PAO_Python(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Cut_PAO_Python", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Pelvis_Alignment(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Pelvis_Alignment", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Perform_OCP(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Perform_OCP", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Prox_Dist_Femur_Alignment(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Prox_Dist_Femur_Alignment", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Proximal_Femur_Only_automaticFemoralCS(int nargout, mwArray& NeckAxis, 
                                                         const mwArray& vertices, const 
                                                         mwArray& faces, const mwArray& 
                                                         side, const mwArray& FHC)
{
    mclcppMlfFeval(_mcr_inst, "Proximal_Femur_Only_automaticFemoralCS", nargout, 1, 4, &NeckAxis, &vertices, &faces, &side, &FHC);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV RegionalSubchondralBoneGeneration(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "RegionalSubchondralBoneGeneration", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Regional_Contact_Stresses(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Regional_Contact_Stresses", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Run_DEA_PostOpModel1_New(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Run_DEA_PostOpModel1_New", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV Run_DEA_PostOpModel2_New(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "Run_DEA_PostOpModel2_New", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV SmoothCartilage_No_Min_JSW_Un_Overlap(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "SmoothCartilage_No_Min_JSW_Un_Overlap", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV SubdivideAcetabularCartilage(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "SubdivideAcetabularCartilage", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV UniformCartilageProjection(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "UniformCartilageProjection", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV integrated(const mwArray& obj, const mwArray& hif)
{
    mclcppMlfFeval(_mcr_inst, "integrated", 0, 0, 2, &obj, &hif);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV loadSurfaces_Willey(const mwArray& VW, const mwArray& Laterality)
{
    mclcppMlfFeval(_mcr_inst, "loadSurfaces_Willey", 0, 0, 2, &VW, &Laterality);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV makeHGTFobjects(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "makeHGTFobjects", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV makePatches_Willey(const mwArray& VW)
{
    mclcppMlfFeval(_mcr_inst, "makePatches_Willey", 0, 0, 1, &VW);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV meshFaceNormals(int nargout, mwArray& normals, const mwArray& varargin)
{
    mclcppMlfFeval(_mcr_inst, "meshFaceNormals", nargout, 1, -1, &normals, &varargin);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV meshFaceNormals(int nargout, mwArray& normals)
{
    mclcppMlfFeval(_mcr_inst, "meshFaceNormals", nargout, 1, 0, &normals);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV patchfacefcn(const mwArray& obj, const mwArray& hit, const mwArray& 
                               fun, const mwArray& selection, const mwArray& dLim)
{
    mclcppMlfFeval(_mcr_inst, "patchfacefcn", 0, 0, 5, &obj, &hit, &fun, &selection, &dLim);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV transformPoint3d(int nargout, mwArray& varargout, const mwArray& 
                                   varargin)
{
    mclcppMlfFeval(_mcr_inst, "transformPoint3d", nargout, -1, -1, &varargout, &varargin);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV transformPoint3d(int nargout, mwArray& varargout)
{
    mclcppMlfFeval(_mcr_inst, "transformPoint3d", nargout, -1, 0, &varargout);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV transformPoint3d(const mwArray& varargin)
{
    mclcppMlfFeval(_mcr_inst, "transformPoint3d", 0, 0, -1, &varargin);
}

LIB_Run_DEALib_CPP_API 
void MW_CALL_CONV transformPoint3d()
{
    mclcppMlfFeval(_mcr_inst, "transformPoint3d", 0, 0, 0);
}

