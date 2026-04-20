#include "CpCore.h"
#include "pao_core.h"
#include "DataManager.h"
#include <iostream>
#include <chrono>
#include <string>
#include <atomic>
#include <thread>
#include <cstdlib>
#include "../MlCore/MatlabBridge.h" // Link to the Bridge

#ifdef BUILD_TESTS
namespace
{
    bool ExpectTrue(bool condition, const std::string& message, int& failures)
    {
        if (!condition)
        {
            std::cerr << "[TEST] FAIL: " << message << std::endl;
            ++failures;
            return false;
        }

        std::cout << "[TEST] PASS: " << message << std::endl;
        return true;
    }

    void TestCreatePatientAndSessionModelConsistency(int& failures)
    {
        std::cout << "[TEST] Running TestCreatePatientAndSessionModelConsistency..." << std::endl;

        int patientId = Native_CreatePatient("Unit Patient", "MRN-UNIT-001");
        ExpectTrue(patientId > 0, "Native_CreatePatient returns a positive id", failures);

        auto patient = DataManager::Instance().GetPatient(patientId);
        ExpectTrue(patient != nullptr, "Patient exists in DataManager after creation", failures);
        if (!patient)
        {
            return;
        }

        ExpectTrue(patient->id == patientId, "Stored patient id matches returned id", failures);
        ExpectTrue(patient->name == "Unit Patient", "Stored patient name matches input", failures);
        ExpectTrue(patient->mrn == "MRN-UNIT-001", "Stored patient MRN matches input", failures);

        int sessionId = Native_CreateSession(patientId, "Unit Session");
        ExpectTrue(sessionId > 0, "Native_CreateSession returns a positive id", failures);

        auto session = DataManager::Instance().GetSession(sessionId);
        ExpectTrue(session != nullptr, "Session exists in DataManager after creation", failures);
        if (!session)
        {
            return;
        }

        ExpectTrue(session->id == sessionId, "Stored session id matches returned id", failures);
        ExpectTrue(session->parentPatientId == patientId, "Session parentPatientId matches patient id", failures);
        ExpectTrue(session->name == "Unit Session", "Stored session name matches input", failures);
        ExpectTrue(patient->sessions.count(sessionId) == 1, "Patient contains the new session", failures);
        ExpectTrue(patient->sessions.at(sessionId) == session, "Session pointer in patient map matches lookup", failures);
    }

    void TestCreateSessionRejectsUnknownPatient(int& failures)
    {
        std::cout << "[TEST] Running TestCreateSessionRejectsUnknownPatient..." << std::endl;
        int badSessionId = Native_CreateSession(-999, "ShouldFail");
        ExpectTrue(badSessionId == -1, "Native_CreateSession rejects unknown patient ids", failures);
    }
}

int main() {
    auto start = std::chrono::high_resolution_clock::now();
    int failures = 0;

    std::cout << "[TEST] CpCore Test Executable Started." << std::endl;

    try {

        bool matlabInitialized = MatlabBridge::Instance().Initialize(); // Ensure MATLAB runtime is initialized before any tests that might use it

        if (matlabInitialized) {
            std::cout << "[TEST] PASS: MatlabBridge initializes MATLAB runtime" << std::endl;
        } else {
            std::cout << "[TEST] SKIP: MATLAB runtime unavailable; skipping MATLAB integration tests." << std::endl;
        }

        TestCreatePatientAndSessionModelConsistency(failures);
        TestCreateSessionRejectsUnknownPatient(failures);
        std::cout << "[TEST] Model consistency tests completed. \n [BEFORE] RunHipProcessAction" << std::endl;
        MatlabBridge::Instance().RunHipProcessAction("TestAction", 1);
        std::cout << "[TEST] RunHipProcessAction executed without crashing. \n [AFTER] RunHipProcessAction" << std::endl;

        if (matlabInitialized) {
            std::cout << "[TEST] Running MATLAB bridge integration tests..." << std::endl;

            int patientId = Native_CreatePatient("Matlab Patient", "MRN-MATLAB-001");
            int sessionId = Native_CreateSession(patientId, "Matlab Session");

            SessionData data;
            data.sessionId = sessionId;
            data.workingFolder = ".";
            data.caseName = "TestCase";
            data.laterality = 1;
            data.preOpOrPostOp = 1;
            data.bodyWeight = 75.5;
            data.apSpring = 5000.0;
            data.mlSpring = 5000.0;
            data.tolerance = 1e-6;
            data.iterations = 100;
            data.gaitParams = "Harris";

            int initRes = Native_InitializeSession(data);
            bool initOk = ExpectTrue(initRes == 0, "Native_InitializeSession reaches MatlabBridge and succeeds", failures);

            int updateRes = Native_UpdateSession(data);
            ExpectTrue(updateRes == 0, "Native_UpdateSession syncs properties through MatlabBridge", failures);

            char caseNameJson[128] = {};
            int caseNameJsonRes = Native_GetSessionPropertyJson(sessionId, "CaseName", caseNameJson, static_cast<int>(sizeof(caseNameJson)));
            if (caseNameJsonRes == -3) {
                std::cout << "[TEST] SKIP: JSON readback actions not found in compiled HipProcessBridge; recompile MATLAB package." << std::endl;
            } else {
                bool caseNameJsonOk = ExpectTrue(caseNameJsonRes > 0, "Native_GetSessionPropertyJson returns CaseName JSON", failures);
                if (caseNameJsonOk) {
                    ExpectTrue(std::string(caseNameJson).find("TestCase") != std::string::npos,
                               "CaseName JSON contains the expected session case name", failures);
                }
            }

            char deaOutputJson[512] = {};
            int deaOutputJsonRes = Native_GetSessionDEAOutputJson(sessionId, deaOutputJson, static_cast<int>(sizeof(deaOutputJson)));
            if (deaOutputJsonRes == -3) {
                std::cout << "[TEST] SKIP: DEAOutput JSON action not found in compiled HipProcessBridge; recompile MATLAB package." << std::endl;
            } else {
                bool deaJsonOk = ExpectTrue(deaOutputJsonRes >= 2, "Native_GetSessionDEAOutputJson returns JSON payload", failures);
                if (deaJsonOk) {
                    ExpectTrue(deaOutputJson[0] == '{', "DEAOutput JSON is object-shaped", failures);
                }
            }

            if (!initOk) {
                std::cerr << "[TEST] NOTE: InitializeSession failed; see [MlCore] stdout/stderr lines above for bridge details." << std::endl;
            }
        }

    } catch (const std::exception& e) {
        std::cerr << "[TEST] CRITICAL ERROR: " << e.what() << std::endl;
        MatlabBridge::Instance().Terminate(); // Clean up MATLAB runtime
        
        return -1;
    }

    auto end = std::chrono::high_resolution_clock::now();
    std::chrono::duration<double> elapsed = end - start;
    
    std::cout << "[TEST] Completed in " << elapsed.count() << " seconds." << std::endl;
    if (failures == 0) {
        std::cout << "[TEST] RESULT: PASS" << std::endl;

        std::atomic<bool> terminateFinished{ false };
        std::thread terminateWatchdog([&terminateFinished]() {
            std::this_thread::sleep_for(std::chrono::seconds(5));
            if (!terminateFinished.load()) {
                std::cerr << "[TEST] WARN: MatlabBridge::Terminate() timeout; forcing process exit." << std::endl;
                std::_Exit(0);
            }
        });
        terminateWatchdog.detach();

        MatlabBridge::Instance().Terminate(); // Clean up MATLAB runtime
        terminateFinished.store(true);
        std::cout << "[TEST] All tests passed successfully." << std::endl;
        return 0;
    }

    std::cout << "[TEST] RESULT: FAIL (" << failures << " failures)" << std::endl;
    MatlabBridge::Instance().Terminate(); // Clean up MATLAB runtime

    return 1;
}
#else
// Placeholder main if not building tests but compiled as EXE by mistake
int main() {
    std::cout << "CpCore built as EXE but BUILD_TESTS not defined." << std::endl;
    return 0;
}
#endif
