cmake_minimum_required(VERSION 3.10)
project(EvergineViewportNative)

set(CMAKE_CXX_STANDARD 17)

# --- Configuration ---
# Update this to your actual MATLAB Runtime path on Mac
set(MATLAB_RUNTIME_PATH "/Applications/MATLAB/MATLAB_Runtime/v913")
include_directories(${MATLAB_RUNTIME_PATH}/extern/include)

# Output directory for libraries
set(CMAKE_LIBRARY_OUTPUT_DIRECTORY ${CMAKE_SOURCE_DIR}/Libs)

# --- MlCore (MATLAB Bridge) ---
# This library wraps the MATLAB Runtime
add_library(MlCore SHARED
    MlCore/MatlabBridge.cpp
    MlCore/Run_DEALib.cpp
)

# Find necessary MATLAB libraries (mclmcrrt)
find_library(LIB_MCLMCRRT mclmcrrt PATHS ${MATLAB_RUNTIME_PATH}/runtime/maci64 NO_DEFAULT_PATH)

target_link_libraries(MlCore ${LIB_MCLMCRRT})

# Define Preprocessor macros
if(APPLE)
    target_compile_definitions(MlCore PRIVATE MACOS)
endif()

# --- CpCore (Patient Data Manager) ---
# This library is the main logic called by C#
add_library(CpCore SHARED
    CpCore/CpCore.cpp
    CpCore/DataManager.cpp
    CpCore/pao_core.cpp
)

target_include_directories(CpCore PRIVATE MlCore)
target_link_libraries(CpCore MlCore)

if(APPLE)
    target_compile_definitions(CpCore PRIVATE MACOS)
endif()