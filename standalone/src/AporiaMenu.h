#pragma once

namespace AporiaMenu
{
    // Toggled with Insert.
    inline bool Visible = true;

    // Watermark + statistics bar (always available).
    void DrawHud();

    // Tabbed main window (Players / Visuals / Safety / Misc / Utilities / Config).
    void DrawMain();
}
