using System.Numerics;
using ImGuiNET;

namespace Aporia
{
    /// <summary>Aporia's look: near-black panels, violet accent (#a75cf6, from the original client's slider colours).</summary>
    internal static class AporiaTheme
    {
        public static readonly Vector4 Accent = new Vector4(0.655f, 0.361f, 0.965f, 1f); // #a75cf6

        public static void Apply()
        {
            ImGuiStylePtr s = ImGui.GetStyle();
            s.WindowRounding = 6f;
            s.FrameRounding = 4f;
            s.GrabRounding = 4f;
            s.WindowBorderSize = 1f;
            s.WindowPadding = new Vector2(12, 12);
            s.ItemSpacing = new Vector2(8, 8);

            void C(ImGuiCol i, float r, float g, float b, float a) => s.Colors[(int)i] = new Vector4(r, g, b, a);
            C(ImGuiCol.WindowBg, 0.05f, 0.05f, 0.07f, 0.96f);
            C(ImGuiCol.ChildBg, 0.07f, 0.07f, 0.10f, 0.60f);
            C(ImGuiCol.PopupBg, 0.06f, 0.06f, 0.09f, 0.98f);
            C(ImGuiCol.Border, 0.16f, 0.14f, 0.22f, 1f);
            C(ImGuiCol.FrameBg, 0.11f, 0.10f, 0.14f, 1f);
            C(ImGuiCol.FrameBgHovered, 0.18f, 0.15f, 0.26f, 1f);
            C(ImGuiCol.FrameBgActive, 0.22f, 0.18f, 0.32f, 1f);
            C(ImGuiCol.TitleBg, 0.07f, 0.06f, 0.10f, 1f);
            C(ImGuiCol.TitleBgActive, 0.10f, 0.08f, 0.15f, 1f);
            C(ImGuiCol.Header, 0.20f, 0.14f, 0.32f, 1f);
            C(ImGuiCol.HeaderHovered, 0.28f, 0.19f, 0.44f, 1f);
            C(ImGuiCol.HeaderActive, 0.33f, 0.22f, 0.52f, 1f);
            C(ImGuiCol.Button, 0.16f, 0.12f, 0.24f, 1f);
            C(ImGuiCol.ButtonHovered, 0.26f, 0.18f, 0.40f, 1f);
            C(ImGuiCol.ButtonActive, 0.33f, 0.22f, 0.52f, 1f);
            C(ImGuiCol.CheckMark, Accent.X, Accent.Y, Accent.Z, 1f);
            C(ImGuiCol.SliderGrab, Accent.X, Accent.Y, Accent.Z, 1f);
            C(ImGuiCol.SliderGrabActive, 0.75f, 0.50f, 1f, 1f);
            C(ImGuiCol.Tab, 0.10f, 0.08f, 0.15f, 1f);
            C(ImGuiCol.TabHovered, 0.28f, 0.19f, 0.44f, 1f);
            C(ImGuiCol.TabSelected, 0.22f, 0.15f, 0.36f, 1f);
            C(ImGuiCol.Text, 0.90f, 0.90f, 0.94f, 1f);
            C(ImGuiCol.TextDisabled, 0.45f, 0.44f, 0.52f, 1f);
        }
    }
}
