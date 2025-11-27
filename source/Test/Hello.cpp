#define TEST_BUILD
#include "Hello.h"
#include <iostream>

bool TEST_CALL pao_init(void)
{
    std::cout << "Hello from PAO Core!" << std::endl;
    return true;
}
