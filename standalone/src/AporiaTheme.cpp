#include "AporiaTheme.h"

namespace AporiaTheme
{
    void Apply()
    {
        ImGuiStyle& s = ImGui::GetStyle();

        s.WindowRounding   = 6.0f;
        s.FrameRounding    = 4.0f;
        s.GrabRounding     = 4.0f;
        s.WindowBorderSize = 1.0f;
        s.WindowPadding    = ImVec2(12, 12);
        s.ItemSpacing      = ImVec2(8, 8);

        auto C = [&s](ImGuiCol i, float r, float g, float b, float a)
        {
            s.Colors[i] = ImVec4(r, g, b, a);
        };

        C(ImGuiCol_WindowBg,        0.05f, 0.05f, 0.07f, 0.96f);
        C(ImGuiCol_ChildBg,         0.07f, 0.07f, 0.10f, 0.60f);
        C(ImGuiCol_PopupBg,         0.06f, 0.06f, 0.09f, 0.98f);
        C(ImGuiCol_Border,          0.16f, 0.14f, 0.22f, 1.00f);
        C(ImGuiCol_FrameBg,         0.11f, 0.10f, 0.14f, 1.00f);
        C(ImGuiCol_FrameBgHovered,  0.18f, 0.15f, 0.26f, 1.00f);
        C(ImGuiCol_FrameBgActive,   0.22f, 0.18f, 0.32f, 1.00f);
        C(ImGuiCol_TitleBg,         0.07f, 0.06f, 0.10f, 1.00f);
        C(ImGuiCol_TitleBgActive,   0.10f, 0.08f, 0.15f, 1.00f);
        C(ImGuiCol_Header,          0.20f, 0.14f, 0.32f, 1.00f);
        C(ImGuiCol_HeaderHovered,   0.28f, 0.19f, 0.44f, 1.00f);
        C(ImGuiCol_HeaderActive,    0.33f, 0.22f, 0.52f, 1.00f);
        C(ImGuiCol_Button,          0.16f, 0.12f, 0.24f, 1.00f);
        C(ImGuiCol_ButtonHovered,   0.26f, 0.18f, 0.40f, 1.00f);
        C(ImGuiCol_ButtonActive,    0.33f, 0.22f, 0.52f, 1.00f);
        C(ImGuiCol_CheckMark,       Accent.x, Accent.y, Accent.z, 1.00f);
        C(ImGuiCol_SliderGrab,      Accent.x, Accent.y, Accent.z, 1.00f);
        C(ImGuiCol_SliderGrabActive, 0.75f, 0.50f, 1.00f, 1.00f);
        C(ImGuiCol_Tab,             0.10f, 0.08f, 0.15f, 1.00f);
        C(ImGuiCol_TabHovered,      0.28f, 0.19f, 0.44f, 1.00f);
        C(ImGuiCol_TabSelected,     0.22f, 0.15f, 0.36f, 1.00f);
        C(ImGuiCol_Text,            0.90f, 0.90f, 0.94f, 1.00f);
        C(ImGuiCol_TextDisabled,    0.45f, 0.44f, 0.52f, 1.00f);
    }

    void SyncAccent(const ImVec4& color)
    {
        ImGuiStyle& s = ImGui::GetStyle();
        s.Colors[ImGuiCol_CheckMark]  = ImVec4(color.x, color.y, color.z, 1.0f);
        s.Colors[ImGuiCol_SliderGrab] = ImVec4(color.x, color.y, color.z, 1.0f);
    }
}
