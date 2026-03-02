cmake_minimum_required(VERSION 3.14)
project(Team5Project)



add_library(MatlabBridge SHARED
    MlCore/MatlabBridge.cpp
    MlCore/Run_DEALib.cpp
)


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