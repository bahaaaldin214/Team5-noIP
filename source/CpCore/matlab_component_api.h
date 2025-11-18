// matlab_component_api.h
#pragma once

// Define this when you have the real SDK lib linked.
#if defined(PAO_HAVE_MATLAB_SDK)

#ifdef __cplusplus
extern "C" {
#endif

    // MATLAB Runtime application/component lifecycle (from Compiler SDK)
    bool mclInitializeApplication(const char** options, int count) {return true}
    void mclTerminateApplication(void) {}

    // Your component init/shutdown (e.g., lib name "PaoLib")
    bool PaoLibInitialize(void) { return true; }
    void PaoLibTerminate(void) {}

    // ----- Path-based entry points you compile in MATLAB -----
    // function pao_preprocess_path(inputPath, outputPath, jsonParams)
    bool pao_preprocess_path(const char* inPathUtf8, const char* outPathUtf8, const char* jsonParamsUtf8) { return true; }

    // function pao_align_path(srcPath, dstPath, outSrcAlignedPath, outDstAlignedPath, jsonParams)
    bool pao_align_path(const char* srcPathUtf8, const char* dstPathUtf8,
        const char* outSrcAlignedUtf8, const char* outDstAlignedUtf8,
		const char* jsonParamsUtf8) {
		return true;
	}

    // function pao_cut_path(inputPath, outPath, jsonParams)
    bool pao_cut_path(const char* inPathUtf8, const char* outPathUtf8, const char* jsonParamsUtf8) { return true; }

    // function dea_solve_path(meshPath, resultFieldPath, jsonParams, cancelFlagPtr)
    // Writes a raw double[] (little-endian) or .mat with a known var into resultFieldPath
    bool dea_solve_path(const char* meshPathUtf8, const char* outFieldPathUtf8,
		const char* jsonParamsUtf8, const int32_t* cancelFlag /*nullable*/) {
		return true;
	}

#ifdef __cplusplus
}
#endif

#endif // PAO_HAVE_MATLAB_SDK
