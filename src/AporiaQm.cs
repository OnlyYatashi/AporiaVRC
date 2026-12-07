using System;
using MelonLoader;
using VRTool.Api;

namespace Aporia
{
    /// <summary>
    /// Aporia's tab inside VRChat's native Quick Menu, built on VRToolX's ported button API
    /// (VRTool.Api). Every tile shows the OG Aporia pair: ✓ (on) + X (off), the active one bright.
    /// Toggles bind to AporiaConfig (same state the ImGui overlay shows).
    /// </summary>
    internal static class AporiaQm
    {
        private static bool _built;

        private static void Tgl(CollapsibleButtonGroup g, string label, string tip, Action<bool> set, bool state)
            => new ToggleButton(g, label, tip, tip, set, null, null, state);

        public static bool Build(MelonLogger.Instance log)
        {
            if (_built) return true;
            if (!VRToolApi.Init()) return false; // QM templates not resolved yet — keep polling

            var icon = AporiaAssets.MarkSprite;
            var page = new MenuPage("Aporia", "APORIA", root: true, backButton: false,
                                    expandButton: true, expandButtonSprite: icon, preserveColor: true);
            var _ = new Tab(page, "Aporia", icon);
            _built = true; // tab exists — never retry (no duplicate tabs)

            var visuals = new CollapsibleButtonGroup(page, "Visuals", openByDefault: true);
            Tgl(visuals, "Box ESP", "Local box ESP", on => AporiaConfig.Esp = on, AporiaConfig.Esp);
            Tgl(visuals, "Chams", "See-through chams", on => AporiaConfig.Chams = on, AporiaConfig.Chams);
            Tgl(visuals, "Tracers", "Lines to players", on => AporiaConfig.Tracers = on, AporiaConfig.Tracers);
            Tgl(visuals, "Nameplates", "Custom nameplates", on => AporiaConfig.Nameplates = on, AporiaConfig.Nameplates);

            var safety = new CollapsibleButtonGroup(page, "Safety", openByDefault: true);
            Tgl(safety, "Anti-Portal", "Block malicious portals", on => AporiaConfig.AntiPortal = on, AporiaConfig.AntiPortal);
            Tgl(safety, "Anti-World Triggers", "Block world trigger abuse", on => AporiaConfig.AntiWorldTriggers = on, AporiaConfig.AntiWorldTriggers);
            Tgl(safety, "Anti-Udon Events", "Block malicious Udon events", on => AporiaConfig.AntiUdonEvents = on, AporiaConfig.AntiUdonEvents);
            Tgl(safety, "Anti-Node Overflow", "Block node-graph overflow", on => AporiaConfig.AntiNodeOverflow = on, AporiaConfig.AntiNodeOverflow);
            Tgl(safety, "Anti-Video URL", "Block malicious video URLs", on => AporiaConfig.AntiVideoUrl = on, AporiaConfig.AntiVideoUrl);
            Tgl(safety, "Anti-Master DC", "Block master-disconnect crashes", on => AporiaConfig.AntiMasterDc = on, AporiaConfig.AntiMasterDc);
            Tgl(safety, "Reduce Bad Activity", "Rate-limit bad network activity", on => AporiaConfig.ReduceBadActivity = on, AporiaConfig.ReduceBadActivity);
            Tgl(safety, "Anti-Object Spam", "Block object-instantiation spam", on => AporiaConfig.AntiObjectSpam = on, AporiaConfig.AntiObjectSpam);
            Tgl(safety, "Avatar Blacklist", "Block blacklisted avatars", on => AporiaConfig.AvatarBlacklist = on, AporiaConfig.AvatarBlacklist);
            Tgl(safety, "Anti-Audio Crash", "Block audio crashers", on => AporiaConfig.AntiAudioCrash = on, AporiaConfig.AntiAudioCrash);
            Tgl(safety, "Anti-Avatar Crash", "Block crasher avatars", on => AporiaConfig.AntiAvatarCrash = on, AporiaConfig.AntiAvatarCrash);
            Tgl(safety, "Detect Invisibles", "Reveal invisible players", on => AporiaConfig.DetectInvisibles = on, AporiaConfig.DetectInvisibles);
            Tgl(safety, "Prevent Portals", "Stop portals dropping on you", on => AporiaConfig.PreventPortals = on, AporiaConfig.PreventPortals);
            Tgl(safety, "Anti-Block", "Ignore block-based crashers", on => AporiaConfig.AntiBlock = on, AporiaConfig.AntiBlock);
            Tgl(safety, "Anti-Instance Lock", "Block instance-lock exploits", on => AporiaConfig.AntiInstanceLock = on, AporiaConfig.AntiInstanceLock);

            var misc = new CollapsibleButtonGroup(page, "Misc");
            Tgl(misc, "Third person", "Third-person camera", on => AporiaConfig.ThirdPerson = on, AporiaConfig.ThirdPerson);
            Tgl(misc, "Watermark", "Aporia watermark + logo", on => AporiaConfig.Watermark = on, AporiaConfig.Watermark);
            Tgl(misc, "Statistics", "ms / fps readout", on => AporiaConfig.Statistics = on, AporiaConfig.Statistics);
            new SingleButton(misc, "Open overlay", "Toggle the Aporia desktop overlay (Insert)", () => AporiaImGui.SetVisible(true));

            log.Msg("[Aporia] Quick Menu tab built.");
            return true;
        }
    }
}
