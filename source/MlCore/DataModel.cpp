#include "DataModel.h"
#include <iostream>
#include <stdexcept>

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

std::string DataModel::GetPropertyJson(const char* propertyName) const {
#ifdef USE_MATLAB
    if (!propertyName || propertyName[0] == '\0') {
        throw std::invalid_argument("[DataModel] propertyName must not be null or empty.");
    }

    try {
        mwArray mwAction("GetPropertyJSON");
        mwArray mwArgs(1, 1, mxCELL_CLASS);
        mwArgs(1, 1) = mwArray(propertyName);

        mwArray out;
        ML_Call(1, out, mwAction, m_instance, mwArgs);

        mwString json = out.ToString();
        return std::string(static_cast<const char*>(json));
    }
    catch (const mwException& e) {
        const std::string error = e.what();
        const bool unknownGetPropertyAction = error.find("Unknown action: GetPropertyJSON") != std::string::npos;

        if (unknownGetPropertyAction && std::string(propertyName) == "DEAOutput") {
            try {
                mwArray legacyAction("GetDEAOutputJSON");
                mwArray out;
                ML_Call(1, out, legacyAction, m_instance, mwArray());

                mwString json = out.ToString();
                return std::string(static_cast<const char*>(json));
            }
            catch (const mwException&) {
                // Fall through to version-guidance error below.
            }
        }

        if (unknownGetPropertyAction) {
            throw std::runtime_error(
                "[DataModel] MATLAB bridge action 'GetPropertyJSON' is unavailable. "
                "Recompile HipProcessBridge.m into source\\MatlabCompilations\\current."
            );
        }

        throw std::runtime_error(std::string("[DataModel] Error reading property JSON for '") +
                                 propertyName + "': " + e.what());
    }
#else
    (void)propertyName;
    throw std::runtime_error("[DataModel] MATLAB support is disabled.");
#endif
}

std::string DataModel::GetDEAOutputJson() const {
    return GetPropertyJson("DEAOutput");
}

void DataModel::SetProperties(const std::map<std::string, std::string>& stringProps, 
                             const std::map<std::string, double>& doubleProps) {
    // Traditional loops for maximum compiler compatibility (avoiding structured bindings)
    for (auto it = stringProps.begin(); it != stringProps.end(); ++it) {
        SetProperty(it->first.c_str(), it->second.c_str());
    }
    for (auto it = doubleProps.begin(); it != doubleProps.end(); ++it) {
        SetProperty(it->first.c_str(), it->second);
    }
}
