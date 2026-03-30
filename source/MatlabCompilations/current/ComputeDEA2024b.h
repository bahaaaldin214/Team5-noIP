//
// MATLAB Compiler: 23.2 (R2023b)
// Date: Mon Mar 16 17:04:10 2026
// Arguments:
// "-B""macro_default""-W""cpplib:ComputeDEA2024b""-T""link:lib""ComputeDEAUpdat
// ed_R2024b.m"
//

#ifndef ComputeDEA2024b_h
#define ComputeDEA2024b_h 1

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
#ifndef LIB_ComputeDEA2024b_C_API 
#define LIB_ComputeDEA2024b_C_API /* No special import/export declaration */
#endif

/* GENERAL LIBRARY FUNCTIONS -- START */

extern LIB_ComputeDEA2024b_C_API 
bool MW_CALL_CONV ComputeDEA2024bInitializeWithHandlers(
       mclOutputHandlerFcn error_handler, 
       mclOutputHandlerFcn print_handler);

extern LIB_ComputeDEA2024b_C_API 
bool MW_CALL_CONV ComputeDEA2024bInitialize(void);
extern LIB_ComputeDEA2024b_C_API 
void MW_CALL_CONV ComputeDEA2024bTerminate(void);

extern LIB_ComputeDEA2024b_C_API 
void MW_CALL_CONV ComputeDEA2024bPrintStackTrace(void);

/* GENERAL LIBRARY FUNCTIONS -- END */

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

extern LIB_ComputeDEA2024b_C_API 
bool MW_CALL_CONV mlxComputeDEAUpdated_R2024b(int nlhs, mxArray *plhs[], int nrhs, 
                                              mxArray *prhs[]);

/* C INTERFACE -- MLX WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */

#ifdef __cplusplus
}
#endif


/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- START */

#ifdef __cplusplus

/* On Windows, use __declspec to control the exported API */
#if defined(_MSC_VER) || defined(__MINGW64__)

#ifdef EXPORTING_ComputeDEA2024b
#define PUBLIC_ComputeDEA2024b_CPP_API __declspec(dllexport)
#else
#define PUBLIC_ComputeDEA2024b_CPP_API __declspec(dllimport)
#endif

#define LIB_ComputeDEA2024b_CPP_API PUBLIC_ComputeDEA2024b_CPP_API

#else

#if !defined(LIB_ComputeDEA2024b_CPP_API)
#if defined(LIB_ComputeDEA2024b_C_API)
#define LIB_ComputeDEA2024b_CPP_API LIB_ComputeDEA2024b_C_API
#else
#define LIB_ComputeDEA2024b_CPP_API /* empty! */ 
#endif
#endif

#endif

extern LIB_ComputeDEA2024b_CPP_API void MW_CALL_CONV ComputeDEAUpdated_R2024b(const mwArray& directoryModels, const mwArray& FileNameF, const mwArray& FileNameFSB, const mwArray& FileNameFC, const mwArray& FileNameP, const mwArray& FileNamePSB, const mwArray& FileNamePC, const mwArray& bodyWeight, const mwArray& gaitProfile, const mwArray& APspring, const mwArray& MLspring, const mwArray& maxStep, const mwArray& maxIterations, const mwArray& tol, const mwArray& epsilon);

/* C++ INTERFACE -- WRAPPERS FOR USER-DEFINED MATLAB FUNCTIONS -- END */
#endif

#endif
