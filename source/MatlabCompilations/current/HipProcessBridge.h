//
// MATLAB Compiler: 23.2 (R2023b)
// Date: Mon Apr 20 16:35:09 2026
// Arguments:
// "-B""macro_default""-W""cpplib:HipProcessBridge""-T""link:lib""HipProcessBrid
// ge.m"
//

#ifndef HipProcessBridge_h
#define HipProcessBridge_h 1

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
#ifndef LIB_HipProcessBridge_C_API 
#define LIB_HipProcessBridge_C_API /* No special import/export declaration */
#endif

/* GENERAL LIBRARY FUNCTIONS -- START */

extern LIB_HipProcessBridge_C_API 
bool MW_CALL_CONV HipProcessBridgeInitializeWithHandlers(
       mclOutputHandlerFcn error_handler, 
       mclOutputHandlerFcn print_handler);

extern LIB_HipProcessBridge_C_API 
bool MW_CALL_CONV HipProcessBridgeInitialize(void);
extern LIB_HipProcessBridge_C_API 
void MW_CALL_CONV HipProcessBridgeTerminate(void);

extern LIB_HipProcessBridge_C_API 
void MW_CALL_CONV HipProcessBridgePrintStackTrace(void);

/* GENERAL LIBRARY FUNCTIONS -- END */

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

extern LIB_HipProcessBridge_C_API 
bool MW_CALL_CONV mlxHipProcessBridge(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                      *prhs[]);

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */

#ifdef __cplusplus
}
#endif


/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

#ifdef __cplusplus

/* On Windows, use __declspec to control the exported API */
#if defined(_MSC_VER) || defined(__MINGW64__)

#ifdef EXPORTING_HipProcessBridge
#define PUBLIC_HipProcessBridge_CPP_API __declspec(dllexport)
#else
#define PUBLIC_HipProcessBridge_CPP_API __declspec(dllimport)
#endif

#define LIB_HipProcessBridge_CPP_API PUBLIC_HipProcessBridge_CPP_API

#else

#if !defined(LIB_HipProcessBridge_CPP_API)
#if defined(LIB_HipProcessBridge_C_API)
#define LIB_HipProcessBridge_CPP_API LIB_HipProcessBridge_C_API
#else
#define LIB_HipProcessBridge_CPP_API /* empty! */ 
#endif
#endif

#endif

extern LIB_HipProcessBridge_CPP_API void MW_CALL_CONV HipProcessBridge(int nargout, mwArray& out, const mwArray& action, const mwArray& dataModel, const mwArray& varargin);

/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */
#endif

#endif
