#include "CpCore.h"
#include "pao_core.h"
#include "../MlCore/MatlabBridge.h"
//#include "../MlCore/Run_DEALib.h"

//int main () {
//
//	std::cout << "CpCore library loaded successfully." << std::endl;
//
//	int newId = Native_CreatePatient("Test Patient", "MRN12345");
//
//	std::cout << "Created Patient with ID: " << newId << std::endl;
//
//	try {
//		MatlabBridge::Instance().Initialize();
//
//		MatlabBridge::Instance().Terminate();
//
//	} catch (const std::exception& e) {
//		std::cerr << "Error initializing MATLAB Bridge: " << e.what() << std::endl;
//		return -1;
//	}
//
//
//	std::cout << "Press Entaner to exit..." << std::endl;
//
//	std::cin.get();
//
//	return 1;
//}