#pragma once

#include <string>

namespace Log
{
    void Msg(const std::string& message);
    void Warn(const std::string& message);
    void Error(const std::string& message);
}
