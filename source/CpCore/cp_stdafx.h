#pragma once


#include <map>
#include <memory>
#include <array>
#include <iterator>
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