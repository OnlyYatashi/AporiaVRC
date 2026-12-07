#pragma once

#include "imgui.h"

// Port of src/AporiaTheme.cs — near-black panels, violet accent (#a75cf6).
namespace AporiaTheme
{
    inline const ImVec4 Accent = ImVec4(0.655f, 0.361f, 0.965f, 1.0f); // #a75cf6

    void Apply();

    // Keeps accent-driven widgets in sync with the live Config accent.
    void SyncAccent(const ImVec4& color);
}
