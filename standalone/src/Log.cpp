#include "Log.h"

#include <windows.h>

#include <cstdio>
#include <ctime>
#include <iterator>
#include <string>

namespace
{
    std::wstring LogPath()
    {
        wchar_t buffer[MAX_PATH * 2] = {};
        DWORD length = GetModuleFileNameW(nullptr, buffer, static_cast<DWORD>(std::size(buffer)));
        std::wstring path(buffer, length);

        const std::wstring::size_type slash = path.find_last_of(L"\\/");
        if (slash != std::wstring::npos)
            path.erase(slash);
        else
            path = L".";

        return path + L"\\aporia.log";
    }

    void Write(const char* level, const std::string& message)
    {
        std::time_t now = std::time(nullptr);
        std::tm local = {};
        localtime_s(&local, &now);

        char stamp[32] = {};
        std::strftime(stamp, sizeof(stamp), "%H:%M:%S", &local);

        const std::string line = std::string("[") + stamp + "] [" + level + "] " + message + "\n";

        OutputDebugStringA(line.c_str());

        FILE* file = nullptr;
        if (_wfopen_s(&file, LogPath().c_str(), L"a") == 0 && file != nullptr)
        {
            std::fwrite(line.data(), 1, line.size(), file);
            std::fclose(file);
        }
    }
}

namespace Log
{
    void Msg(const std::string& message)   { Write("info", message); }
    void Warn(const std::string& message)  { Write("warn", message); }
    void Error(const std::string& message) { Write("error", message); }
}
