cmake_minimum_required(VERSION 3.14)
project(Team5Project)

message(STATUS "System architecture: ${CMAKE_SYSTEM_PROCESSOR}")


if(WIN32 AND CMAKE_SYSTEM_PROCESSOR MATCHES "ARM64")
    message(WARNING "Windows ARM64 Architecture detected. Forcing USE_MATLAB=OFF")
    set(USE_MATLAB OFF CACHE BOOL "MATLAB disabled on Windows ARM" FORCE)
else()
    # Accept the value passed from the batch/sh script, defaulting to ON
    option(USE_MATLAB "Enable MATLAB integration" ON)
endif()

# Define the path variable 
set(MATLAB_RUNTIME_PATH "" CACHE PATH "Path to MATLAB Runtime")

add_library(MatlabBridge SHARED
    MlCore/MatlabBridge.cpp
    MlCore/Run_DEALib.cpp
)

# Conditional Compilation based on Architecture/Option
if(USE_MATLAB)
    target_compile_definitions(MatlabBridge PRIVATE USE_MATLAB)
    target_include_directories(MatlabBridge PRIVATE 
        "${CMAKE_SOURCE_DIR}/MlCore" 
        "${MATLAB_INC}"
    )
    target_link_directories(MatlabBridge PRIVATE "${MATLAB_LIB_DIR}")
    
    if(WIN32)
        target_compile_definitions(MatlabBridge PRIVATE MLCORE_EXPORTS)
        target_link_libraries(MatlabBridge PRIVATE mclmcrrt "${CMAKE_SOURCE_DIR}/RunDEALib/Run_DEALib.lib")
    elseif(APPLE)
        target_link_libraries(MatlabBridge PRIVATE mwmclmcrrt)
    endif()
else()
    message(STATUS "Building without MATLAB support")
    # Even if MATLAB is off, we still need to include our local directories
    target_include_directories(MatlabBridge PRIVATE "${CMAKE_SOURCE_DIR}/MlCore")
endif()

set_target_properties(MatlabBridge PROPERTIES
    RUNTIME_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
)

add_library(CpCore SHARED
    CpCore/CpCore.cpp
    CpCore/DataManager.cpp
    CpCore/pao_core.cpp
)

target_include_directories(CpCore PRIVATE 
    "${CMAKE_SOURCE_DIR}/CpCore"
    "${CMAKE_SOURCE_DIR}/MlCore"
)

target_link_libraries(CpCore PRIVATE MatlabBridge)

set_target_properties(CpCore PROPERTIES
    RUNTIME_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
)