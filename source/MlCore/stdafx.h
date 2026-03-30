#pragma once

#pragma once


#include <map>
#include <memory>
#include <array>
#include <stdint.h>

#include <string>
#include <vector>
#include <atomic>
#include <mutex>
#include <fstream>
#include <sstream>
#include <cstring>
#include <cstdio>
#include <cstdlib>


#if defined(_WIN32)
#include <windows.h>
#include <iostream>

#include <direct.h>
#define PATH_SEP "\\"
#else
#include <unistd.h>
#include <sys/stat.h>
#define PATH_SEP "/"
#endif

#ifndef LIB_MLCORE_C_API
#ifdef _WIN32
#ifdef MLCORE_EXPORTS
#define LIB_MLCORE_C_API __declspec(dllexport)
#else
#define LIB_MLCORE_C_API __declspec(dllimport)
#endif
#else
#define LIB_MLCORE_C_API
#endif
#endif
