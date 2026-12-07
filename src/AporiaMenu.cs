using System;
using System.Numerics;
using ImGuiNET;

namespace Aporia
{
    /// <summary>
    /// Aporia desktop UI: a top menu-bar watermark with the logo (always on), and the tabbed main
    /// window on Insert. Layout mirrors the original client (minus the game-cheat "Games" tab).
    /// </summary>
    internal static class AporiaMenu
    {
        private static bool _hooked;
        private static bool _mainOpen = true;

        public static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            AporiaImGui.OnLayout += Draw;
        }

        private static void Draw()
        {
            DrawHud();
            if (AporiaImGui.Visible) DrawMain();
        }

        // ---- watermark + stats, drawn in the top menu bar, with the logo behind it ----
        // HUD A: slim top-left bar — portal-O logo + a single stat line.
        private static void DrawHud()
        {
            if (!AporiaConfig.Watermark && !AporiaConfig.Statistics) return;
            Vector4 accent = AporiaConfig.Accent;

            ImGui.SetNextWindowPos(new Vector2(14, 12), ImGuiCond.Always);
            ImGui.SetNextWindowBgAlpha(0.66f);
            ImGuiWindowFlags f = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoInputs
                               | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing;
            if (!ImGui.Begin("##aporia_hud", f)) { ImGui.End(); return; }

            const float logoH = 30f;
            float rowTop = ImGui.GetCursorPosY();
            bool hasLogo = AporiaConfig.Watermark && AporiaAssets.HasLogo;

            if (hasLogo)
            {
                float w = logoH * AporiaAssets.LogoW / Math.Max(1, AporiaAssets.LogoH);
                // Unity decodes PNG bottom-up; flip V so the logo is upright in the GL re-emit path.
                ImGui.Image(AporiaAssets.LogoId, new Vector2(w, logoH), new Vector2(0, 1), new Vector2(1, 0));
                ImGui.SameLine(0, 14);
            }

            if (AporiaConfig.Statistics)
            {
                ImGuiIOPtr io = ImGui.GetIO();
                float ms = 1000f / Math.Max(io.Framerate, 1f);
                if (hasLogo) ImGui.SetCursorPosY(rowTop + (logoH - ImGui.GetTextLineHeight()) * 0.5f);
                ImGui.Text(((int)io.Framerate).ToString()); Acc(accent, "FPS");
                Sep(accent); ImGui.Text($"{ms:0.0}"); Acc(accent, "ms");
                Sep(accent); ImGui.Text($"{DateTime.Now:h:mm tt}");
            }
            ImGui.End();
        }

        private static void Acc(Vector4 c, string s) { ImGui.SameLine(0, 4); ImGui.TextColored(c, s); }
        private static void Sep(Vector4 c) { ImGui.SameLine(0, 9); ImGui.TextColored(c, "·"); ImGui.SameLine(0, 9); }

        // ---- the main window ----
        private static void DrawMain()
        {
            ImGui.SetNextWindowSize(new Vector2(540, 360), ImGuiCond.FirstUseEver);
            ImGui.SetNextWindowPos(new Vector2(80, 80), ImGuiCond.FirstUseEver);
            if (!ImGui.Begin("APORIA##main", ref _mainOpen, ImGuiWindowFlags.NoCollapse))
            {
                ImGui.End();
                if (!_mainOpen) { _mainOpen = true; AporiaImGui.SetVisible(false); }
                return;
            }

            ImGui.TextColored(AporiaConfig.Accent, "APORIA");
            ImGui.SameLine();
            ImGui.TextDisabled($"{AporiaConfig.Stage} build {AporiaConfig.Build}");
            ImGui.Separator();

            if (ImGui.BeginTabBar("main_tabs", ImGuiTabBarFlags.FittingPolicyScroll))
            {
                Tab("Players", Players);
                Tab("Visuals", Visuals);
                Tab("Safety", Safety);
                Tab("Misc", Misc);
                Tab("Utilities", Utilities);
                Tab("Config", Config);
                ImGui.EndTabBar();
            }
            ImGui.End();

            if (!_mainOpen) { _mainOpen = true; AporiaImGui.SetVisible(false); }
        }

        private static void Tab(string name, Action body)
        {
            if (ImGui.BeginTabItem(name)) { ImGui.Dummy(new Vector2(0, 2)); body(); ImGui.EndTabItem(); }
        }

        private static void Players()
        {
            ImGui.BeginChild("players", new Vector2(0, 0));
            ImGui.SeparatorText("Players in instance");
            ImGui.TextDisabled("Player list binds once the VRChat player module is ported.");
            ImGui.EndChild();
        }

        private static void Visuals()
        {
            ImGui.BeginChild("visuals", new Vector2(0, 0));
            ImGui.SeparatorText("ESP");
            ImGui.Checkbox("Box ESP", ref AporiaConfig.Esp);
            ImGui.Checkbox("Chams", ref AporiaConfig.Chams);
            ImGui.Checkbox("Tracers", ref AporiaConfig.Tracers);
            ImGui.SeparatorText("Nameplates");
            ImGui.Checkbox("Custom nameplates", ref AporiaConfig.Nameplates);
            ImGui.TextDisabled("Rendering lands with the Unity ESP port.");
            ImGui.EndChild();
        }

        private static void Safety()
        {
            ImGui.BeginChild("safety", new Vector2(0, 0));
            ImGui.SeparatorText("Anti-crash");
            ImGui.Checkbox("Anti avatar crash", ref AporiaConfig.AntiAvatarCrash);
            ImGui.Checkbox("Anti shader crash", ref AporiaConfig.AntiShaderCrash);
            ImGui.Checkbox("Anti audio crash", ref AporiaConfig.AntiAudioCrash);
            ImGui.Checkbox("Anti portal", ref AporiaConfig.AntiPortal);
            ImGui.EndChild();
        }

        private static void Misc()
        {
            ImGui.BeginChild("misc", new Vector2(0, 0));
            ImGui.SeparatorText("Movement");
            ImGui.Checkbox("Third person", ref AporiaConfig.ThirdPerson);
            ImGui.SeparatorText("Watermark");
            ImGui.Checkbox("Watermark", ref AporiaConfig.Watermark);
            ImGui.Checkbox("Statistics", ref AporiaConfig.Statistics);
            ImGui.Checkbox("RGB elements", ref AporiaConfig.RgbElements);
            ImGui.Checkbox("Streamer mode", ref AporiaConfig.StreamerMode);
            ImGui.EndChild();
        }

        private static void Utilities()
        {
            ImGui.BeginChild("utilities", new Vector2(0, 0));
            ImGui.SeparatorText("Performance");
            ImGui.SliderInt("Target FPS (0 = off)", ref AporiaConfig.TargetFps, 0, 240);
            ImGui.SeparatorText("Integrations");
            ImGui.Checkbox("Discord RPC", ref AporiaConfig.DiscordRpc);
            ImGui.EndChild();
        }

        private static void Config()
        {
            ImGui.BeginChild("config", new Vector2(0, 0));
            ImGui.SeparatorText("Theme");
            ImGui.ColorEdit4("Accent", ref AporiaConfig.Accent, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.AlphaBar);
            ImGui.SeparatorText("Config");
            if (ImGui.Button("Save")) Log.Msg("Aporia: Save config (persistence not wired yet).");
            ImGui.SameLine();
            if (ImGui.Button("Load")) Log.Msg("Aporia: Load config (persistence not wired yet).");
            ImGui.EndChild();
        }
    }
}
