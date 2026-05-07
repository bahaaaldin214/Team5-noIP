//
// MATLAB Compiler: 23.2 (R2023b)
// Date: Tue Apr 14 12:36:11 2026
// Arguments:
// "-B""macro_default""-W""cpplib:CreateDataModel""-T""link:lib""CreateDataModel
// .m"
//

#ifndef CreateDataModel_h
#define CreateDataModel_h 1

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
#ifndef LIB_CreateDataModel_C_API 
#define LIB_CreateDataModel_C_API /* No special import/export declaration */
#endif

/* GENERAL LIBRARY FUNCTIONS -- START */

extern LIB_CreateDataModel_C_API 
bool MW_CALL_CONV CreateDataModelInitializeWithHandlers(
       mclOutputHandlerFcn error_handler, 
       mclOutputHandlerFcn print_handler);

extern LIB_CreateDataModel_C_API 
bool MW_CALL_CONV CreateDataModelInitialize(void);
extern LIB_CreateDataModel_C_API 
void MW_CALL_CONV CreateDataModelTerminate(void);

extern LIB_CreateDataModel_C_API 
void MW_CALL_CONV CreateDataModelPrintStackTrace(void);

/* GENERAL LIBRARY FUNCTIONS -- END */

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

extern LIB_CreateDataModel_C_API 
bool MW_CALL_CONV mlxCreateDataModel(int nlhs, mxArray *plhs[], int nrhs, mxArray 
                                     *prhs[]);

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */

#ifdef __cplusplus
}
#endif


/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

#ifdef __cplusplus

/* On Windows, use __declspec to control the exported API */
#if defined(_MSC_VER) || defined(__MINGW64__)

#ifdef EXPORTING_CreateDataModel
#define PUBLIC_CreateDataModel_CPP_API __declspec(dllexport)
#else
#define PUBLIC_CreateDataModel_CPP_API __declspec(dllimport)
#endif

#define LIB_CreateDataModel_CPP_API PUBLIC_CreateDataModel_CPP_API

#else

#if !defined(LIB_CreateDataModel_CPP_API)
#if defined(LIB_CreateDataModel_C_API)
#define LIB_CreateDataModel_CPP_API LIB_CreateDataModel_C_API
#else
#define LIB_CreateDataModel_CPP_API /* empty! */ 
#endif
#endif

#endif

extern LIB_CreateDataModel_CPP_API void MW_CALL_CONV CreateDataModel(int nargout, mwArray& DataModel, const mwArray& workingFolder, const mwArray& caseName, const mwArray& lateralityValue, const mwArray& preOpPostOpValue);

/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */
#endif

#endif
