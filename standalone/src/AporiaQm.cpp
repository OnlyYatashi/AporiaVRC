#include "AporiaQm.h"

#include <cstdint>

#include "imgui.h"

#include "AporiaAssets.h"
#include "AporiaConfig.h"
#include "AporiaMenu.h"

namespace
{
    // Mirrors the QM toggle tile: label + tooltip bound to shared state.
    void Tgl(const char* label, const char* tooltip, bool* value)
    {
        ImGui::Checkbox(label, value);
        if (ImGui::IsItemHovered())
            ImGui::SetTooltip("%s", tooltip);
    }
}

namespace AporiaQm
{
    void Draw()
    {
        if (!PreviewOpen)
            return;

        ImGui::SetNextWindowSize(ImVec2(360, 540), ImGuiCond_FirstUseEver);
        ImGui::SetNextWindowPos(ImVec2(670, 80), ImGuiCond_FirstUseEver);

        if (!ImGui::Begin("QUICK MENU PREVIEW##qm", &PreviewOpen))
        {
            ImGui::End();
            return;
        }

        const AporiaAssets::Texture& mark = AporiaAssets::Mark();
        if (mark.ok())
        {
            ImGui::Image((ImTextureID)(intptr_t)mark.srv, ImVec2(22, 22));
            ImGui::SameLine();
        }

        ImGui::TextColored(AporiaConfig::Accent, "APORIA");
        ImGui::SameLine();
        ImGui::TextDisabled("quick menu");
        ImGui::Separator();
        ImGui::TextDisabled("Mirrors the in-game Quick Menu tab.");
        ImGui::Spacing();

        if (ImGui::CollapsingHeader("Visuals", ImGuiTreeNodeFlags_DefaultOpen))
        {
            Tgl("Box ESP",   "Local box ESP",         &AporiaConfig::Esp);
            Tgl("Chams",     "See-through chams",     &AporiaConfig::Chams);
            Tgl("Tracers",   "Lines to players",      &AporiaConfig::Tracers);
            Tgl("Nameplates","Custom nameplates",     &AporiaConfig::Nameplates);
        }

        if (ImGui::CollapsingHeader("Safety", ImGuiTreeNodeFlags_DefaultOpen))
        {
            Tgl("Anti-Portal",          "Block malicious portals",            &AporiaConfig::AntiPortal);
            Tgl("Anti-World Triggers",  "Block world trigger abuse",          &AporiaConfig::AntiWorldTriggers);
            Tgl("Anti-Udon Events",     "Block malicious Udon events",        &AporiaConfig::AntiUdonEvents);
            Tgl("Anti-Node Overflow",   "Block node-graph overflow",          &AporiaConfig::AntiNodeOverflow);
            Tgl("Anti-Video URL",       "Block malicious video URLs",         &AporiaConfig::AntiVideoUrl);
            Tgl("Anti-Master DC",       "Block master-disconnect crashes",    &AporiaConfig::AntiMasterDc);
            Tgl("Reduce Bad Activity",  "Rate-limit bad network activity",    &AporiaConfig::ReduceBadActivity);
            Tgl("Anti-Object Spam",     "Block object-instantiation spam",    &AporiaConfig::AntiObjectSpam);
            Tgl("Avatar Blacklist",     "Block blacklisted avatars",          &AporiaConfig::AvatarBlacklist);
            Tgl("Anti-Audio Crash",     "Block audio crashers",               &AporiaConfig::AntiAudioCrash);
            Tgl("Anti-Avatar Crash",    "Block crasher avatars",              &AporiaConfig::AntiAvatarCrash);
            Tgl("Detect Invisibles",    "Reveal invisible players",           &AporiaConfig::DetectInvisibles);
            Tgl("Prevent Portals",      "Stop portals dropping on you",       &AporiaConfig::PreventPortals);
            Tgl("Anti-Block",           "Ignore block-based crashers",        &AporiaConfig::AntiBlock);
            Tgl("Anti-Instance Lock",   "Block instance-lock exploits",       &AporiaConfig::AntiInstanceLock);
        }

        if (ImGui::CollapsingHeader("Misc"))
        {
            Tgl("Third person", "Third-person camera",    &AporiaConfig::ThirdPerson);
            Tgl("Watermark",    "Aporia watermark + logo", &AporiaConfig::Watermark);
            Tgl("Statistics",   "ms / fps readout",        &AporiaConfig::Statistics);

            if (ImGui::Button("Open overlay"))
                AporiaMenu::Visible = true;

            if (ImGui::IsItemHovered())
                ImGui::SetTooltip("Toggle the Aporia desktop overlay (Insert)");
        }

        ImGui::End();
    }
}
