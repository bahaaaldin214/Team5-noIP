//
// MATLAB Compiler: 23.2 (R2023b)
// Date: Mon Nov 24 20:38:17 2025
// Arguments:
// "-B""macro_default""-W""cpplib:BuildViewerWindowLib""-T""link:lib""BuildViewe
// rWindow3.m"
//

#ifndef BuildViewerWindowLib_h
#define BuildViewerWindowLib_h 1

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
#ifndef LIB_BuildViewerWindowLib_C_API 
#define LIB_BuildViewerWindowLib_C_API /* No special import/export declaration */
#endif

/* GENERAL LIBRARY FUNCTIONS -- START */

extern LIB_BuildViewerWindowLib_C_API 
bool MW_CALL_CONV BuildViewerWindowLibInitializeWithHandlers(
       mclOutputHandlerFcn error_handler, 
       mclOutputHandlerFcn print_handler);

extern LIB_BuildViewerWindowLib_C_API 
bool MW_CALL_CONV BuildViewerWindowLibInitialize(void);
extern LIB_BuildViewerWindowLib_C_API 
void MW_CALL_CONV BuildViewerWindowLibTerminate(void);

extern LIB_BuildViewerWindowLib_C_API 
void MW_CALL_CONV BuildViewerWindowLibPrintStackTrace(void);

/* GENERAL LIBRARY FUNCTIONS -- END */

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

extern LIB_BuildViewerWindowLib_C_API 
bool MW_CALL_CONV mlxBuildViewerWindow3(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                        *prhs[]);

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */

#ifdef __cplusplus
}
#endif


/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

#ifdef __cplusplus

/* On Windows, use __declspec to control the exported API */
#if defined(_MSC_VER) || defined(__MINGW64__)

#ifdef EXPORTING_BuildViewerWindowLib
#define PUBLIC_BuildViewerWindowLib_CPP_API __declspec(dllexport)
#else
#define PUBLIC_BuildViewerWindowLib_CPP_API __declspec(dllimport)
#endif

#define LIB_BuildViewerWindowLib_CPP_API PUBLIC_BuildViewerWindowLib_CPP_API

#else

#if !defined(LIB_BuildViewerWindowLib_CPP_API)
#if defined(LIB_BuildViewerWindowLib_C_API)
#define LIB_BuildViewerWindowLib_CPP_API LIB_BuildViewerWindowLib_C_API
#else
#define LIB_BuildViewerWindowLib_CPP_API /* empty! */ 
#endif
#endif

#endif

extern LIB_BuildViewerWindowLib_CPP_API void MW_CALL_CONV BuildViewerWindow3(int nargout, mwArray& VW);

/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */
#endif

#endif
