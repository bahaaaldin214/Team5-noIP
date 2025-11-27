#pragma once
#include <stdint.h>

#ifdef _WIN32
#ifdef TEST_BUILD
#define TEST_API __declspec(dllexport)
#else
#define TEST_API __declspec(dllimport)
#endif
#define TEST_CALL __cdecl
#else
#define TEST_API __attribute__((visibility("default")))
#define TEST_CALL
#endif

#ifdef __cplusplus
extern "C" {
#endif

    TEST_API bool TEST_CALL pao_init(void);

#ifdef __cplusplus
}
#endif
