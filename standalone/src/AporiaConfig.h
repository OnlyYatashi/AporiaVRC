#pragma once

#include <string>

#include "AporiaTheme.h"

// Port of src/AporiaConfig.cs — client state shared by the overlay and the
// Quick Menu preview. Checkboxes bind straight to these values.
namespace AporiaConfig
{
    // Watermark / HUD
    inline bool Watermark  = true;
    inline bool Statistics = true;
    inline bool RgbElements = false;
    inline ImVec4 Accent = AporiaTheme::Accent;

    // Misc
    inline bool StreamerMode = false;
    inline bool ThirdPerson  = false;
    inline bool Nameplates   = false;

    // Visuals
    inline bool Esp    = false;
    inline bool Chams  = false;
    inline bool Tracers = false;

    // Safety (anti-crash) — defensive. Names match the original Aporia grid.
    inline bool AntiPortal        = true;
    inline bool AntiWorldTriggers = false;
    inline bool AntiUdonEvents    = false;
    inline bool AntiNodeOverflow  = true;
    inline bool AntiVideoUrl      = false;
    inline bool AntiMasterDc      = true;
    inline bool ReduceBadActivity = true;
    inline bool AntiObjectSpam    = true;
    inline bool AvatarBlacklist   = false;
    inline bool AntiAudioCrash    = true;
    inline bool AntiAvatarCrash   = true;
    inline bool DetectInvisibles  = false;
    inline bool PreventPortals    = false;
    inline bool AntiBlock         = false;
    inline bool AntiInstanceLock  = false;
    inline bool AntiShaderCrash   = true;

    // Utilities
    inline bool DiscordRpc = false;
    inline int  TargetFps  = 0; // 0 = uncapped

    inline constexpr const char* Stage = "ml";
    inline constexpr const char* Build = "0.1.0";

    // Last persistence action, shown in the Config tab.
    inline std::string Status;

    // aporia.cfg next to the executable.
    void Save();
    void Load();
    void Reset();
}
