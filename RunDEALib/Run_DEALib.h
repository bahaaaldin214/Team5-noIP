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

#ifndef Run_DEALib_h
#define Run_DEALib_h 1

#if defined(__cplusplus) && !defined(mclmcrrt_h) && defined(__linux__)
#  pragma implementation "mclmcrrt.h"
#endif
#include "mclmcrrt.h"
#include "mclcppclass.h"
#ifdef __cplusplus
extern "C" { // sbcheck:ok:extern_c
#endif

/* This symbol is defined in shared libraries. Define it here
 * (to nothing) in case this isn't a shared library. 
 */
#ifndef LIB_Run_DEALib_C_API 
#define LIB_Run_DEALib_C_API /* No special import/export declaration */
#endif

/* GENERAL LIBRARY FUNCTIONS -- START */

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV Run_DEALibInitializeWithHandlers(
       mclOutputHandlerFcn error_handler, 
       mclOutputHandlerFcn print_handler);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV Run_DEALibInitialize(void);
extern LIB_Run_DEALib_C_API 
void MW_CALL_CONV Run_DEALibTerminate(void);

extern LIB_Run_DEALib_C_API 
void MW_CALL_CONV Run_DEALibPrintStackTrace(void);

/* GENERAL LIBRARY FUNCTIONS -- END */

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRun_DEA_HollyCode(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                       *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxBruteForce_Optimization(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                             *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxCalc_Over_Exposure(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                        *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxConvertGrayVals2Isosurfaces(int nlhs, mxArray *plhs[], int nrhs, 
                                                 mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxCut_PAO_Python(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxPelvis_Alignment(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                      *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxPerform_OCP(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxProx_Dist_Femur_Alignment(int nlhs, mxArray *plhs[], int nrhs, 
                                               mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxProximal_Femur_Only_automaticFemoralCS(int nlhs, mxArray *plhs[], 
                                                            int nrhs, mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRegionalSubchondralBoneGeneration(int nlhs, mxArray *plhs[], int 
                                                       nrhs, mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRegional_Contact_Stresses(int nlhs, mxArray *plhs[], int nrhs, 
                                               mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRun_DEA_PostOpModel1_New(int nlhs, mxArray *plhs[], int nrhs, 
                                              mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxRun_DEA_PostOpModel2_New(int nlhs, mxArray *plhs[], int nrhs, 
                                              mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxSmoothCartilage_No_Min_JSW_Un_Overlap(int nlhs, mxArray *plhs[], int 
                                                           nrhs, mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxSubdivideAcetabularCartilage(int nlhs, mxArray *plhs[], int nrhs, 
                                                  mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxUniformCartilageProjection(int nlhs, mxArray *plhs[], int nrhs, 
                                                mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxIntegrated(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxLoadSurfaces_Willey(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                         *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxMakeHGTFobjects(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                     *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxMakePatches_Willey(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                        *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxMeshFaceNormals(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                     *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxPatchfacefcn(int nlhs, mxArray *plhs[], int nrhs, mxArray *prhs[]);

extern LIB_Run_DEALib_C_API 
bool MW_CALL_CONV mlxTransformPoint3d(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                      *prhs[]);

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */

#ifdef __cplusplus
}
#endif


/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

#ifdef __cplusplus

/* On Windows, use __declspec to control the exported API */
#if defined(_MSC_VER) || defined(__MINGW64__)

#ifdef EXPORTING_Run_DEALib
#define PUBLIC_Run_DEALib_CPP_API __declspec(dllexport)
#else
#define PUBLIC_Run_DEALib_CPP_API __declspec(dllimport)
#endif

#define LIB_Run_DEALib_CPP_API PUBLIC_Run_DEALib_CPP_API

#else

#if !defined(LIB_Run_DEALib_CPP_API)
#if defined(LIB_Run_DEALib_C_API)
#define LIB_Run_DEALib_CPP_API LIB_Run_DEALib_C_API
#else
#define LIB_Run_DEALib_CPP_API /* empty! */ 
#endif
#endif

#endif

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Run_DEA_HollyCode(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV BruteForce_Optimization(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Calc_Over_Exposure(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV ConvertGrayVals2Isosurfaces(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Cut_PAO_Python(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Pelvis_Alignment(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Perform_OCP(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Prox_Dist_Femur_Alignment(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Proximal_Femur_Only_automaticFemoralCS(int nargout, mwArray& NeckAxis, const mwArray& vertices, const mwArray& faces, const mwArray& side, const mwArray& FHC);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV RegionalSubchondralBoneGeneration(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Regional_Contact_Stresses(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Run_DEA_PostOpModel1_New(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV Run_DEA_PostOpModel2_New(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV SmoothCartilage_No_Min_JSW_Un_Overlap(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV SubdivideAcetabularCartilage(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV UniformCartilageProjection(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV integrated(const mwArray& obj, const mwArray& hif);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV loadSurfaces_Willey(const mwArray& VW, const mwArray& Laterality);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV makeHGTFobjects(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV makePatches_Willey(const mwArray& VW);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV meshFaceNormals(int nargout, mwArray& normals, const mwArray& varargin);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV meshFaceNormals(int nargout, mwArray& normals);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV patchfacefcn(const mwArray& obj, const mwArray& hit, const mwArray& fun, const mwArray& selection, const mwArray& dLim);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV transformPoint3d(int nargout, mwArray& varargout, const mwArray& varargin);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV transformPoint3d(int nargout, mwArray& varargout);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV transformPoint3d(const mwArray& varargin);

extern LIB_Run_DEALib_CPP_API void MW_CALL_CONV transformPoint3d();

/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */
#endif

#endif
