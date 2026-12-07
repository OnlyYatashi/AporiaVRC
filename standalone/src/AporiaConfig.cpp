#include "AporiaConfig.h"

#include <windows.h>

#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <iterator>
#include <string>
#include <vector>

#include "Log.h"

namespace
{
    struct BoolField
    {
        const char* key;
        bool* value;
    };

    std::vector<BoolField> BoolFields()
    {
        return {
            { "Watermark",          &AporiaConfig::Watermark },
            { "Statistics",         &AporiaConfig::Statistics },
            { "RgbElements",        &AporiaConfig::RgbElements },
            { "StreamerMode",       &AporiaConfig::StreamerMode },
            { "ThirdPerson",        &AporiaConfig::ThirdPerson },
            { "Nameplates",         &AporiaConfig::Nameplates },
            { "Esp",                &AporiaConfig::Esp },
            { "Chams",              &AporiaConfig::Chams },
            { "Tracers",            &AporiaConfig::Tracers },
            { "AntiPortal",         &AporiaConfig::AntiPortal },
            { "AntiWorldTriggers",  &AporiaConfig::AntiWorldTriggers },
            { "AntiUdonEvents",     &AporiaConfig::AntiUdonEvents },
            { "AntiNodeOverflow",   &AporiaConfig::AntiNodeOverflow },
            { "AntiVideoUrl",       &AporiaConfig::AntiVideoUrl },
            { "AntiMasterDc",       &AporiaConfig::AntiMasterDc },
            { "ReduceBadActivity",  &AporiaConfig::ReduceBadActivity },
            { "AntiObjectSpam",     &AporiaConfig::AntiObjectSpam },
            { "AvatarBlacklist",    &AporiaConfig::AvatarBlacklist },
            { "AntiAudioCrash",     &AporiaConfig::AntiAudioCrash },
            { "AntiAvatarCrash",    &AporiaConfig::AntiAvatarCrash },
            { "DetectInvisibles",   &AporiaConfig::DetectInvisibles },
            { "PreventPortals",     &AporiaConfig::PreventPortals },
            { "AntiBlock",          &AporiaConfig::AntiBlock },
            { "AntiInstanceLock",   &AporiaConfig::AntiInstanceLock },
            { "AntiShaderCrash",    &AporiaConfig::AntiShaderCrash },
            { "DiscordRpc",         &AporiaConfig::DiscordRpc },
        };
    }

    std::wstring ConfigPath()
    {
        wchar_t buffer[MAX_PATH * 2] = {};
        DWORD length = GetModuleFileNameW(nullptr, buffer, static_cast<DWORD>(std::size(buffer)));
        std::wstring path(buffer, length);

        const std::wstring::size_type slash = path.find_last_of(L"\\/");
        if (slash != std::wstring::npos)
            path.erase(slash);
        else
            path = L".";

        return path + L"\\aporia.cfg";
    }

    std::string Trim(const std::string& text)
    {
        const std::string::size_type first = text.find_first_not_of(" \t\r\n");
        if (first == std::string::npos)
            return {};

        const std::string::size_type last = text.find_last_not_of(" \t\r\n");
        return text.substr(first, last - first + 1);
    }
}

namespace AporiaConfig
{
    void Reset()
    {
        Watermark = true;
        Statistics = true;
        RgbElements = false;
        Accent = AporiaTheme::Accent;

        StreamerMode = false;
        ThirdPerson = false;
        Nameplates = false;

        Esp = false;
        Chams = false;
        Tracers = false;

        AntiPortal = true;
        AntiWorldTriggers = false;
        AntiUdonEvents = false;
        AntiNodeOverflow = true;
        AntiVideoUrl = false;
        AntiMasterDc = true;
        ReduceBadActivity = true;
        AntiObjectSpam = true;
        AvatarBlacklist = false;
        AntiAudioCrash = true;
        AntiAvatarCrash = true;
        DetectInvisibles = false;
        PreventPortals = false;
        AntiBlock = false;
        AntiInstanceLock = false;
        AntiShaderCrash = true;

        DiscordRpc = false;
        TargetFps = 0;

        Status = "Reset to defaults.";
    }

    void Save()
    {
        FILE* file = nullptr;
        if (_wfopen_s(&file, ConfigPath().c_str(), L"w") != 0 || file == nullptr)
        {
            Status = "Could not write aporia.cfg.";
            Log::Warn(Status);
            return;
        }

        for (const BoolField& field : BoolFields())
            std::fprintf(file, "%s=%d\n", field.key, *field.value ? 1 : 0);

        std::fprintf(file, "TargetFps=%d\n", TargetFps);
        std::fprintf(file, "AccentR=%.6f\n", Accent.x);
        std::fprintf(file, "AccentG=%.6f\n", Accent.y);
        std::fprintf(file, "AccentB=%.6f\n", Accent.z);
        std::fprintf(file, "AccentA=%.6f\n", Accent.w);

        std::fclose(file);

        Status = "Saved to aporia.cfg.";
        Log::Msg(Status);
    }

    void Load()
    {
        FILE* file = nullptr;
        if (_wfopen_s(&file, ConfigPath().c_str(), L"r") != 0 || file == nullptr)
        {
            Status = "No aporia.cfg yet - using defaults.";
            Log::Msg(Status);
            return;
        }

        std::vector<BoolField> fields = BoolFields();

        char line[512] = {};
        int applied = 0;

        while (std::fgets(line, sizeof(line), file) != nullptr)
        {
            char* equals = std::strchr(line, '=');
            if (equals == nullptr)
                continue;

            *equals = '\0';
            const std::string key = Trim(line);
            const std::string value = Trim(equals + 1);

            bool handled = false;

            for (const BoolField& field : fields)
            {
                if (key == field.key)
                {
                    *field.value = std::atoi(value.c_str()) != 0;
                    handled = true;
                    ++applied;
                    break;
                }
            }

            if (handled)
                continue;

            if (key == "TargetFps")
            {
                TargetFps = std::atoi(value.c_str());
                ++applied;
            }
            else if (key == "AccentR")
            {
                Accent.x = static_cast<float>(std::atof(value.c_str()));
                ++applied;
            }
            else if (key == "AccentG")
            {
                Accent.y = static_cast<float>(std::atof(value.c_str()));
                ++applied;
            }
            else if (key == "AccentB")
            {
                Accent.z = static_cast<float>(std::atof(value.c_str()));
                ++applied;
            }
            else if (key == "AccentA")
            {
                Accent.w = static_cast<float>(std::atof(value.c_str()));
                ++applied;
            }
        }

        std::fclose(file);

        Status = "Loaded aporia.cfg (" + std::to_string(applied) + " values).";
        Log::Msg(Status);
    }
}
