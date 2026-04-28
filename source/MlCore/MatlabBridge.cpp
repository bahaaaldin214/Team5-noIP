#include "ml_stdafx.h"
#include "MatlabBridge.h"
#include <iostream>
#include <filesystem>
#include <cstdlib>
#include <vector>
#include <iterator>
#ifdef _WIN32
#include <windows.h>
#endif

// Portable environment variable setter
static int SetEnvVar(const char* name, const char* value) {
#ifdef _WIN32
    return _putenv_s(name, value);
#else
    return setenv(name, value, 1);
#endif
}

MatlabBridge& MatlabBridge::Instance() {
    static MatlabBridge instance;
    return instance;
}

#ifdef USE_MATLAB

static int MyPrintHandler(const char* s) {
#if defined(_WIN32)
    OutputDebugStringA(s);
#endif
    std::cout << s << std::endl;
    return static_cast<int>(strlen(s));
}

static int MyErrorHandler(const char* s) {
#if defined(_WIN32)
    OutputDebugStringA(s);
#endif
    std::cerr << s << std::endl;
    return static_cast<int>(strlen(s));
}

#endif // USE_MATLAB

bool MatlabBridge::Initialize() {
    std::lock_guard<std::mutex> lock(_mtx);
    return InitializeUnlocked();
}

bool MatlabBridge::InitializeUnlocked() {
    if (isInitialized) return true;

#ifdef USE_MATLAB
#ifdef _WIN32
    static HMODULE hipProcessModule = nullptr;
    if (!hipProcessModule) {
        std::vector<std::filesystem::path> candidateDllPaths;
        candidateDllPaths.emplace_back(std::filesystem::current_path() / "HipProcessBridge.dll");

        char modulePath[MAX_PATH] = {};
        if (GetModuleFileNameA(nullptr, modulePath, MAX_PATH) > 0) {
            const std::filesystem::path exeDir = std::filesystem::path(modulePath).parent_path();
            candidateDllPaths.emplace_back(exeDir / "HipProcessBridge.dll");
            candidateDllPaths.emplace_back(exeDir / ".." / ".." / ".." / "MatlabCompilations" / "current" / "HipProcessBridge.dll");
        }

        for (const auto& candidatePath : candidateDllPaths) {
            std::error_code ec;
            if (!std::filesystem::exists(candidatePath, ec) || ec) {
                continue;
            }

            hipProcessModule = LoadLibraryExA(
                candidatePath.string().c_str(),
                nullptr,
                LOAD_WITH_ALTERED_SEARCH_PATH);
            if (hipProcessModule) {
                break;
            }
        }

        if (!hipProcessModule) {
            hipProcessModule = LoadLibraryA("HipProcessBridge.dll");
        }

        if (!hipProcessModule) {
            std::cerr << "[MlCore] Error: Failed to load HipProcessBridge.dll before initialization." << std::endl;
            return false;
        }
    }
#endif

    const char* tempPath = std::getenv("TEMP");
    std::string mcrCacheRoot = tempPath ? std::string(tempPath) + "\\HipProcessBridgeMCRCache" : ".\\mcr_cache";
    std::error_code cacheError;
    std::filesystem::create_directories(mcrCacheRoot, cacheError);
    if (cacheError) {
        std::cerr << "[MlCore] Error: Unable to create MCR cache directory '" << mcrCacheRoot
                  << "': " << cacheError.message() << std::endl;
        return false;
    }

    if (SetEnvVar("MCR_CACHE_ROOT", mcrCacheRoot.c_str()) != 0 ||
        SetEnvVar("MW_MCR_CACHE_ROOT", mcrCacheRoot.c_str()) != 0) {
        std::cerr << "[MlCore] Error: Failed to configure MATLAB Runtime cache environment variables." << std::endl;
        return false;
    }

    const char* options[] = {
        "-logfile",
        "-nojvm",
        "mcr_error_log.txt"
    };

    if (!mclInitializeApplication(options, std::size(options))) {
        std::cerr << "[MlCore] Error: mclInitializeApplication failed." << std::endl;
        return false;
    }

    // Using macros from current.h
    if (!ML_InitializeWithHandlers(MyErrorHandler, MyPrintHandler)) {
        std::cerr << "[MlCore] Error: ML_Initialize failed." << std::endl;
        const char* msg = mclGetLastErrorMessage();
        if (msg) std::cerr << msg << std::endl;
        return false;
    }

    isInitialized = true;
    std::cout << "[MlCore] MATLAB Runtime Initialized using library: " << ML_STRINGIFY(MATLAB_LIB_NAME) << std::endl;
    return true;

#else
    std::cerr << "[MlCore] WARNING: MATLAB is disabled. Initialize() bypassed." << std::endl;
    return false;
#endif
}

void MatlabBridge::Terminate() {
    std::lock_guard<std::mutex> lock(_mtx);
    if (isInitialized) {
#ifdef USE_MATLAB
        ML_Terminate();
        std::cout << "[MlCore] MATLAB Runtime Terminated successfully." << std::endl;

#else
        std::cerr << "[MlCore] WARNING: MATLAB is disabled. Terminate() bypassed." << std::endl;
#endif
        isInitialized = false;
    }
}

void MatlabBridge::InitializeSession(int sessionId, const char* workingFolder, const char* caseName, int laterality, int preOpPostOp)
{
    std::lock_guard<std::mutex> lock(_mtx);
#ifdef USE_MATLAB
    if (!isInitialized && !InitializeUnlocked())
        throw std::runtime_error("Failed to initialize MATLAB runtime.");

    try {
        // Create the C++ wrapper object which will trigger MATLAB side creation
        auto model = std::make_shared<DataModel>(workingFolder, caseName, laterality, preOpPostOp);
        sessionDataModels[sessionId] = model;
        
        std::cout << "[MlCore] Session " << sessionId << " initialized in MATLAB." << std::endl;
    }
    catch (const std::exception& e) {
        throw std::runtime_error(std::string("InitializeSession Failed: ") + e.what());
    }
#endif
}

void MatlabBridge::RunHipProcessAction(const char* action, int sessionId)
{
    std::lock_guard<std::mutex> lock(_mtx);
#ifdef USE_MATLAB
    if (!isInitialized && !InitializeUnlocked())
        throw std::runtime_error("Failed to initialize MATLAB runtime.");

    auto it = sessionDataModels.find(sessionId);
    if (it == sessionDataModels.end()) {
         throw std::runtime_error("Session " + std::to_string(sessionId) + " not initialized.");
    }

    try {
        mwArray mwAction(action);
        const mwArray& dataModel = it->second->GetInstance();

        // Call the main dispatcher function (e.g. HipProcessBridge)
        // ML_Call is defined as a macro for the library name in current.h
        // We pass an empty mwArray for varargin.
        mwArray out; // To catch dummy output
        ML_Call(1, out, mwAction, dataModel, mwArray());

        std::cout << "[MlCore] Action '" << action << "' completed for session " << sessionId << std::endl;
    }
    catch (const mwException& e) {
        throw std::runtime_error(std::string("RunHipProcessAction Failed: ") + e.what());
    }
#else
    (void)action;
    (void)sessionId;
    throw std::runtime_error("MATLAB is disabled in this build (ARM64 or explicit OFF). Action ignored.");
#endif
}

void MatlabBridge::SetSessionProperty(int sessionId, const char* name, const char* value) {
    std::lock_guard<std::mutex> lock(_mtx);
#ifdef USE_MATLAB
    auto it = sessionDataModels.find(sessionId);
    if (it != sessionDataModels.end()) {
        it->second->SetProperty(name, value);
    }
#endif
}

void MatlabBridge::SetSessionProperty(int sessionId, const char* name, double value) {
    std::lock_guard<std::mutex> lock(_mtx);
#ifdef USE_MATLAB
    auto it = sessionDataModels.find(sessionId);
    if (it != sessionDataModels.end()) {
        it->second->SetProperty(name, value);
    }
#endif
}

void MatlabBridge::CancelSession(int sessionId)
{
    std::lock_guard<std::mutex> lock(_mtx);
#ifdef USE_MATLAB
    sessionDataModels.erase(sessionId);
    std::cout << "[MlCore] Cancellation requested for session " << sessionId << std::endl;
#endif
}

std::string MatlabBridge::GetSessionPropertyJson(int sessionId, const char* name) {
    std::lock_guard<std::mutex> lock(_mtx);
#ifdef USE_MATLAB
    if (!isInitialized && !InitializeUnlocked()) {
        throw std::runtime_error("Failed to initialize MATLAB runtime.");
    }

    auto it = sessionDataModels.find(sessionId);
    if (it == sessionDataModels.end()) {
        throw std::runtime_error("Session not initialized in MATLAB bridge.");
    }

    return it->second->GetPropertyJson(name);
#else
    (void)sessionId;
    (void)name;
    throw std::runtime_error("MATLAB support is disabled.");
#endif
}

std::string MatlabBridge::GetSessionDEAOutputJson(int sessionId) {
    std::lock_guard<std::mutex> lock(_mtx);
#ifdef USE_MATLAB
    if (!isInitialized && !InitializeUnlocked()) {
        throw std::runtime_error("Failed to initialize MATLAB runtime.");
    }

    auto it = sessionDataModels.find(sessionId);
    if (it == sessionDataModels.end()) {
        throw std::runtime_error("Session not initialized in MATLAB bridge.");
    }

    return it->second->GetDEAOutputJson();
#else
    (void)sessionId;
    throw std::runtime_error("MATLAB support is disabled.");
#endif
}
