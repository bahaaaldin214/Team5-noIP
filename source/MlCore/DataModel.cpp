#include "DataModel.h"
#include <iostream>

#ifdef USE_MATLAB
// Include MATLAB C API headers for mxSetProperty if needed, 
// but mwArray is safer if we have a compiled function.
#endif

DataModel::DataModel() {
#ifdef USE_MATLAB
    // Initialize with empty mwArray
#endif
}

#ifdef USE_MATLAB
DataModel::DataModel(const mwArray& instance) : m_instance(instance) {}
#endif

DataModel::DataModel(const char* workingFolder, const char* caseName, int laterality, int preOpPostOp) {
#ifdef USE_MATLAB
    try {
        mwArray mwWF(workingFolder);
        mwArray mwCN(caseName);
        mwArray mwLat(static_cast<double>(laterality));
        mwArray mwPre(static_cast<double>(preOpPostOp));

        // Note: CreateDataModel must be part of the compiled library
        // Since we don't have a direct C++ function for it in the header 
        // (unless it was explicitly exported), we might need to use ML_Call 
        // with an action if HipProcessBridge handles initialization.
        
        mwArray mwAction("InitializeDataModel");
        mwArray mwEmptyDataModel; // Pass empty array for initialization
        mwArray mwArgs(1, 4, mxCELL_CLASS);
        mwArgs(1, 1) = mwWF;
        mwArgs(1, 2) = mwCN;
        mwArgs(1, 3) = mwLat;
        mwArgs(1, 4) = mwPre;

        ML_Call(1, m_instance, mwAction, mwEmptyDataModel, mwArgs);
    }
    catch (const mwException& e) {
        std::cerr << "[DataModel] Error during initialization: " << e.what() << std::endl;
    }
#endif
}

void DataModel::SetProperty(const char* propertyName, const char* value) {
#ifdef USE_MATLAB
    try {
        mwArray mwName(propertyName);
        mwArray mwValue(value);
        
        // Use the dispatcher with a "SetProperty" action.
        mwArray mwAction("SetProperty");
        
        // We create a cell array for Varargin: {propertyName, value}
        mwArray mwArgs(1, 2, mxCELL_CLASS);
        mwArgs(1, 1) = mwName;
        mwArgs(1, 2) = mwValue;

        mwArray out;
        ML_Call(1, out, mwAction, m_instance, mwArgs);
    }
    catch (const mwException& e) {
        std::cerr << "[DataModel] Error setting property '" << propertyName << "': " << e.what() << std::endl;
    }
#endif
}

void DataModel::SetProperty(const char* propertyName, double value) {
#ifdef USE_MATLAB
    try {
        mwArray mwName(propertyName);
        mwArray mwValue(value);
        
        mwArray mwAction("SetProperty");
        mwArray mwArgs(1, 2, mxCELL_CLASS);
        mwArgs(1, 1) = mwName;
        mwArgs(1, 2) = mwValue;

        mwArray out;
        ML_Call(1, out, mwAction, m_instance, mwArgs);
    }
    catch (const mwException& e) {
        std::cerr << "[DataModel] Error setting property '" << propertyName << "': " << e.what() << std::endl;
    }
#endif
}

void DataModel::SetProperty(const char* propertyName, bool value) {
    SetProperty(propertyName, static_cast<double>(value ? 1.0 : 0.0));
}

void DataModel::SetProperties(const std::map<std::string, std::string>& stringProps, 
                             const std::map<std::string, double>& doubleProps) {
    // Avoid structured bindings if C++17 is not fully enabled or for older compilers,
    // although we will try to enable C++17 in CMake.
    for (auto const& [name, val] : stringProps) {
        SetProperty(name.c_str(), val.c_str());
    }
    for (auto const& [name, val] : doubleProps) {
        SetProperty(name.c_str(), val);
    }
}
