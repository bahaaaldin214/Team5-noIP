#include "CpCore.h"
#include "pao_core.h"
#include "../MlCore/MatlabBridge.h"
//#include "../MlCore/Run_DEALib.h"

//this only runs if config set to run as .exe, will not run when loaded as a library in C# - but is useful for testing the C++ code and MATLAB bridge independently of the C# UI
int main () {

	std::cout << "CpCore library loaded successfully." << std::endl;

	int newId = Native_CreatePatient("Test Patient", "MRN12345");

	std::cout << "Created Patient with ID: " << newId << std::endl;

	try {
		MatlabBridge::Instance().Initialize();

		MatlabBridge::Instance().Terminate();

	} catch (const std::exception& e) {
		std::cerr << "Error initializing MATLAB Bridge: " << e.what() << std::endl;
		return -1;
	}


	std::cout << "Press Entaner to exit..." << std::endl;

	std::cin.get();

	return 1;
}