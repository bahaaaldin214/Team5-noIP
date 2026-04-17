cmake_minimum_required(VERSION 3.14)
project(Team5Project)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

message(STATUS "System architecture: ${CMAKE_SYSTEM_PROCESSOR}")

if(WIN32 AND CMAKE_SYSTEM_PROCESSOR MATCHES "ARM64")
    message(WARNING "Windows ARM64 Architecture detected. Forcing USE_MATLAB=OFF")
    set(USE_MATLAB OFF CACHE BOOL "MATLAB disabled on Windows ARM" FORCE)
else()
    option(USE_MATLAB "Enable MATLAB integration" ON)
endif()

set(MATLAB_ROOT_DIR "" CACHE PATH "Path to MATLAB Runtime root")
set(MATLAB_INCLUDE_DIR "" CACHE PATH "Path to MATLAB Runtime headers")
set(MATLAB_LIB_DIR "" CACHE PATH "Path to MATLAB Runtime libraries")

set(MATLAB_COMPILATIONS_DIR
    "${CMAKE_SOURCE_DIR}/MatlabCompilations"
    CACHE PATH "Folder containing MATLAB compilation aliases and packages"
)

set(MATLAB_CURRENT_DIR
    "${MATLAB_COMPILATIONS_DIR}/current"
    CACHE PATH "Folder containing the active MATLAB generated package"
)

file(GLOB MATLAB_GENERATED_LIBS
    "${MATLAB_CURRENT_DIR}/*.lib"
)

file(GLOB MATLAB_GENERATED_DLLS
    "${MATLAB_CURRENT_DIR}/*.dll"
)

add_library(MatlabBridge SHARED
    MlCore/MatlabBridge.cpp
    MlCore/DataModel.cpp
 "MatlabCompilations/current.h")

target_include_directories(MatlabBridge PRIVATE
    "${CMAKE_SOURCE_DIR}/MlCore"
)

if(WIN32)
    target_compile_definitions(MatlabBridge PRIVATE MLCORE_EXPORTS)
endif()

if(USE_MATLAB)
    target_compile_definitions(MatlabBridge PRIVATE USE_MATLAB)

    target_include_directories(MatlabBridge PRIVATE
        "${MATLAB_INCLUDE_DIR}"
        "${MATLAB_COMPILATIONS_DIR}"
        "${MATLAB_CURRENT_DIR}"
    )

    file(GLOB MATLAB_GENERATED_SOURCES
        "${MATLAB_CURRENT_DIR}/*.c"
        "${MATLAB_CURRENT_DIR}/*.cpp"
    )

    target_sources(MatlabBridge PRIVATE
        ${MATLAB_GENERATED_SOURCES}
    )

    target_link_directories(MatlabBridge PRIVATE
        "${MATLAB_LIB_DIR}"
    )

    if(WIN32)
        list(LENGTH MATLAB_GENERATED_LIBS MATLAB_LIB_COUNT)
        if(MATLAB_LIB_COUNT EQUAL 0)
            message(FATAL_ERROR
                "USE_MATLAB=ON but no .lib file was found in ${MATLAB_CURRENT_DIR}"
            )
        endif()

        if(MATLAB_LIB_COUNT GREATER 1)
            message(WARNING
                "Multiple .lib files found in ${MATLAB_CURRENT_DIR}; using the first one."
            )
        endif()

        list(GET MATLAB_GENERATED_LIBS 0 MATLAB_GENERATED_IMPORT_LIB)

        target_link_libraries(MatlabBridge PRIVATE
            mclmcrrt
            "${MATLAB_GENERATED_IMPORT_LIB}"
        )

        if(MATLAB_GENERATED_DLLS)
            add_custom_command(TARGET MatlabBridge POST_BUILD
                COMMAND ${CMAKE_COMMAND} -E copy_if_different
                    ${MATLAB_GENERATED_DLLS}
                    "$<TARGET_FILE_DIR:MatlabBridge>"
            )
        else()
            message(WARNING
                "No MATLAB generated .dll found in ${MATLAB_CURRENT_DIR}; runtime initialization may fail."
            )
        endif()
    elseif(APPLE)
        target_link_libraries(MatlabBridge PRIVATE mwmclmcrrt)
    endif()
else()
    message(STATUS "Building without MATLAB support")
endif()

set_target_properties(MatlabBridge PROPERTIES
    PREFIX ""
    IMPORT_PREFIX ""
    RUNTIME_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    RUNTIME_OUTPUT_DIRECTORY_DEBUG "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY_DEBUG "${CMAKE_SOURCE_DIR}/bin/Release"
    ARCHIVE_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    ARCHIVE_OUTPUT_DIRECTORY_DEBUG "${CMAKE_SOURCE_DIR}/bin/Release"
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
    ARCHIVE_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
)

option(BUILD_TESTS "Build tests as executable" OFF)

if(BUILD_TESTS)
    add_executable(CpCore
        CpCore/CpCore.cpp
        CpCore/DataManager.cpp
        CpCore/pao_core.cpp
     "MatlabCompilations/current.h")
    # Test mode is a standalone executable, so no dllimport/dllexport on its own API.
    target_compile_definitions(CpCore PRIVATE BUILD_TESTS CPCORE_TEST_EXE)
    if(CMAKE_CONFIGURATION_TYPES)
        set(CMAKE_CONFIGURATION_TYPES "Debug" CACHE STRING "Build configurations" FORCE)
    elseif(NOT CMAKE_BUILD_TYPE)
        set(CMAKE_BUILD_TYPE Debug CACHE STRING "Build type" FORCE)
    endif()
else()
    add_library(CpCore SHARED
        CpCore/CpCore.cpp
        CpCore/DataManager.cpp
        CpCore/pao_core.cpp
     "MatlabCompilations/current.h")
    target_compile_definitions(CpCore PRIVATE CPCORE_EXPORTS)
endif()

target_include_directories(CpCore PRIVATE
    "${CMAKE_SOURCE_DIR}/CpCore"
    "${CMAKE_SOURCE_DIR}/MlCore"
)

target_link_libraries(CpCore PRIVATE MatlabBridge)

set_target_properties(CpCore PROPERTIES
    PREFIX ""
    IMPORT_PREFIX ""
    RUNTIME_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    RUNTIME_OUTPUT_DIRECTORY_DEBUG "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY_DEBUG "${CMAKE_SOURCE_DIR}/bin/Release"
    ARCHIVE_OUTPUT_DIRECTORY_RELEASE "${CMAKE_SOURCE_DIR}/bin/Release"
    ARCHIVE_OUTPUT_DIRECTORY_DEBUG "${CMAKE_SOURCE_DIR}/bin/Release"
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
    LIBRARY_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
    ARCHIVE_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/bin/Release"
)
