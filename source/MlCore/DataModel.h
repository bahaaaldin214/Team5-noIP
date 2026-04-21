#pragma once
#include "ml_stdafx.h"
#include <string>

#ifdef USE_MATLAB
#include "current.h"
#endif

/**
 * @brief C++ Wrapper for the MATLAB DataModelHandle class.
 * 
 * Provides a clean interface to interact with the MATLAB data model
 * and handles memory management via mwArray.
 */
class LIB_MLCORE_C_API DataModel {
private:
#ifdef USE_MATLAB
    mwArray m_instance;
#endif

public:
    DataModel();
#ifdef USE_MATLAB
    DataModel(const mwArray& instance);
#endif
    DataModel(const char* workingFolder, const char* caseName, int laterality, int preOpPostOp);
    
    virtual ~DataModel() = default;

#ifdef USE_MATLAB
    const mwArray& GetInstance() const { return m_instance; }
#endif

    // Generic Property Setters
    void SetProperty(const char* propertyName, const char* value);
    void SetProperty(const char* propertyName, double value);
    void SetProperty(const char* propertyName, bool value);
    std::string GetPropertyJson(const char* propertyName) const;
    std::string GetDEAOutputJson() const;

    // Batch setting
    void SetProperties(const std::map<std::string, std::string>& stringProps, 
                       const std::map<std::string, double>& doubleProps);
};
