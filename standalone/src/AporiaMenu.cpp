#include "AporiaMenu.h"

#include <windows.h>

#include <algorithm>
#include <cstdint>
#include <cstdio>

#include "imgui.h"

#include "AporiaAssets.h"
#include "AporiaConfig.h"
#include "AporiaTheme.h"
#include "IGameBridge.h"
#include "Log.h"

namespace
{
    bool g_MainOpen = true;

    void Acc(const ImVec4& color, const char* text)
    {
        ImGui::SameLine(0, 4);
        ImGui::TextColored(color, "%s", text);
    }

    void Sep(const ImVec4& color)
    {
        ImGui::SameLine(0, 9);
        ImGui::TextColored(color, "\xC2\xB7");
        ImGui::SameLine(0, 9);
    }

    void ClockText(char* buffer, std::size_t size)
    {
        SYSTEMTIME time = {};
        GetLocalTime(&time);

        int hour = time.wHour % 12;
        if (hour == 0)
            hour = 12;

        std::snprintf(buffer, size, "%d:%02d %s", hour, time.wMinute, time.wHour < 12 ? "AM" : "PM");
    }

    void DrawPlayers()
    {
        ImGui::BeginChild("players", ImVec2(0, 0));
        ImGui::SeparatorText("Players in instance");

        const AporiaGame::IGameBridge* bridge = AporiaGame::Bridge;
        if (bridge == nullptr)
        {
            ImGui::TextDisabled("No game bridge attached.");
        }
        else
        {
            ImGui::Text("Bridge: %s", bridge->Name());

            if (!bridge->IsConnected())
            {
                ImGui::TextDisabled("Not connected. The player list binds once a game bridge is implemented.");
            }
            else
            {
                ImGui::Text("%d player(s)", bridge->PlayerCount());
                for (const AporiaGame::PlayerInfo& player : bridge->Players())
                {
                    ImGui::BulletText("%s%s  (%d ms)",
                                      player.Name.c_str(),
                                      player.IsMaster ? "  [master]" : "",
                                      player.PingMs);
                }
            }
        }

        ImGui::EndChild();
    }

    void DrawVisuals()
    {
        ImGui::BeginChild("visuals", ImVec2(0, 0));
        ImGui::SeparatorText("ESP");
        ImGui::Checkbox("Box ESP", &AporiaConfig::Esp);
        ImGui::Checkbox("Chams", &AporiaConfig::Chams);
        ImGui::Checkbox("Tracers", &AporiaConfig::Tracers);
        ImGui::SeparatorText("Nameplates");
        ImGui::Checkbox("Custom nameplates", &AporiaConfig::Nameplates);
        ImGui::TextDisabled("Rendering lands with the Unity ESP port.");
        ImGui::EndChild();
    }

    void DrawSafety()
    {
        ImGui::BeginChild("safety", ImVec2(0, 0));
        ImGui::SeparatorText("Anti-crash");
        ImGui::Checkbox("Anti avatar crash", &AporiaConfig::AntiAvatarCrash);
        ImGui::Checkbox("Anti shader crash", &AporiaConfig::AntiShaderCrash);
        ImGui::Checkbox("Anti audio crash", &AporiaConfig::AntiAudioCrash);
        ImGui::Checkbox("Anti portal", &AporiaConfig::AntiPortal);
        ImGui::EndChild();
    }

    void DrawMisc()
    {
        ImGui::BeginChild("misc", ImVec2(0, 0));
        ImGui::SeparatorText("Movement");
        ImGui::Checkbox("Third person", &AporiaConfig::ThirdPerson);
        ImGui::SeparatorText("Watermark");
        ImGui::Checkbox("Watermark", &AporiaConfig::Watermark);
        ImGui::Checkbox("Statistics", &AporiaConfig::Statistics);
        ImGui::Checkbox("RGB elements", &AporiaConfig::RgbElements);
        ImGui::Checkbox("Streamer mode", &AporiaConfig::StreamerMode);
        ImGui::EndChild();
    }

    void DrawUtilities()
    {
        ImGui::BeginChild("utilities", ImVec2(0, 0));
        ImGui::SeparatorText("Performance");
        ImGui::SliderInt("Target FPS (0 = off)", &AporiaConfig::TargetFps, 0, 240);
        ImGui::SeparatorText("Integrations");
        ImGui::Checkbox("Discord RPC", &AporiaConfig::DiscordRpc);
        ImGui::EndChild();
    }

    void DrawConfig()
    {
        ImGui::BeginChild("config", ImVec2(0, 0));
        ImGui::SeparatorText("Theme");
        ImGui::ColorEdit4("Accent",
                          &AporiaConfig::Accent.x,
                          ImGuiColorEditFlags_NoInputs | ImGuiColorEditFlags_AlphaBar);

        ImGui::SeparatorText("Config");
        if (ImGui::Button("Save"))
            AporiaConfig::Save();
        ImGui::SameLine();
        if (ImGui::Button("Load"))
            AporiaConfig::Load();
        ImGui::SameLine();
        if (ImGui::Button("Reset"))
            AporiaConfig::Reset();

        if (!AporiaConfig::Status.empty())
            ImGui::TextDisabled("%s", AporiaConfig::Status.c_str());

        ImGui::EndChild();
    }

    void Tab(const char* name, void (*body)())
    {
        if (ImGui::BeginTabItem(name))
        {
            ImGui::Dummy(ImVec2(0, 2));
            body();
            ImGui::EndTabItem();
        }
    }
}

namespace AporiaMenu
{
    void DrawHud()
    {
        if (!AporiaConfig::Watermark && !AporiaConfig::Statistics)
            return;

        const ImVec4 accent = AporiaConfig::Accent;

        ImGui::SetNextWindowPos(ImVec2(14, 12), ImGuiCond_Always);
        ImGui::SetNextWindowBgAlpha(0.66f);

        const ImGuiWindowFlags flags =
            ImGuiWindowFlags_NoDecoration |
            ImGuiWindowFlags_NoMove |
            ImGuiWindowFlags_NoInputs |
            ImGuiWindowFlags_AlwaysAutoResize |
            ImGuiWindowFlags_NoSavedSettings |
            ImGuiWindowFlags_NoFocusOnAppearing;

        if (!ImGui::Begin("##aporia_hud", nullptr, flags))
        {
            ImGui::End();
            return;
        }

        constexpr float logoHeight = 30.0f;
        const float rowTop = ImGui::GetCursorPosY();

        const AporiaAssets::Texture& logo = AporiaAssets::Logo();
        const bool hasLogo = AporiaConfig::Watermark && logo.ok();

        if (hasLogo)
        {
            const float width = logoHeight * static_cast<float>(logo.width) / static_cast<float>(std::max(1, logo.height));
            ImGui::Image((ImTextureID)(intptr_t)logo.srv, ImVec2(width, logoHeight));
            ImGui::SameLine(0, 14);
        }

        if (AporiaConfig::Statistics)
        {
            const ImGuiIO& io = ImGui::GetIO();
            const float ms = 1000.0f / std::max(io.Framerate, 1.0f);

            if (hasLogo)
                ImGui::SetCursorPosY(rowTop + (logoHeight - ImGui::GetTextLineHeight()) * 0.5f);

            ImGui::Text("%d", static_cast<int>(io.Framerate));
            Acc(accent, "FPS");

            Sep(accent);
            ImGui::Text("%.1f", ms);
            Acc(accent, "ms");

            Sep(accent);
            char clock[32] = {};
            ClockText(clock, sizeof(clock));
            ImGui::TextUnformatted(clock);
        }

        ImGui::End();
    }

    void DrawMain()
    {
        ImGui::SetNextWindowSize(ImVec2(540, 360), ImGuiCond_FirstUseEver);
        ImGui::SetNextWindowPos(ImVec2(80, 80), ImGuiCond_FirstUseEver);

        if (!ImGui::Begin("APORIA##main", &g_MainOpen, ImGuiWindowFlags_NoCollapse))
        {
            ImGui::End();
            if (!g_MainOpen)
            {
                g_MainOpen = true;
                Visible = false;
            }
            return;
        }

        ImGui::TextColored(AporiaConfig::Accent, "APORIA");
        ImGui::SameLine();
        ImGui::TextDisabled("%s build %s", AporiaConfig::Stage, AporiaConfig::Build);
        ImGui::Separator();

        if (ImGui::BeginTabBar("main_tabs", ImGuiTabBarFlags_FittingPolicyScroll))
        {
            Tab("Players", DrawPlayers);
            Tab("Visuals", DrawVisuals);
            Tab("Safety", DrawSafety);
            Tab("Misc", DrawMisc);
            Tab("Utilities", DrawUtilities);
            Tab("Config", DrawConfig);
            ImGui::EndTabBar();
        }

        ImGui::End();

        if (!g_MainOpen)
        {
            g_MainOpen = true;
            Visible = false;
        }
    }
}
