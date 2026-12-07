using System.Numerics;

namespace Aporia
{
    /// <summary>Client state. Checkboxes bind straight to these; feature wiring to VRChat lands module by module.</summary>
    internal static class AporiaConfig
    {
        // Watermark / HUD
        public static bool Watermark = true;
        public static bool Statistics = true;
        public static bool RgbElements = false;
        public static Vector4 Accent = AporiaTheme.Accent;

        // Misc
        public static bool StreamerMode = false;
        public static bool ThirdPerson = false;
        public static bool Nameplates = false;

        // Visuals
        public static bool Esp = false;
        public static bool Chams = false;
        public static bool Tracers = false;

        // Safety (anti-crash) — defensive. Names match the original Aporia client's grid.
        public static bool AntiPortal = true;
        public static bool AntiWorldTriggers = false;
        public static bool AntiUdonEvents = false;
        public static bool AntiNodeOverflow = true;
        public static bool AntiVideoUrl = false;
        public static bool AntiMasterDc = true;
        public static bool ReduceBadActivity = true;
        public static bool AntiObjectSpam = true;
        public static bool AvatarBlacklist = false;
        public static bool AntiAudioCrash = true;
        public static bool AntiAvatarCrash = true;
        public static bool DetectInvisibles = false;
        public static bool PreventPortals = false;
        public static bool AntiBlock = false;
        public static bool AntiInstanceLock = false;
        public static bool AntiShaderCrash = true;

        // Utilities
        public static bool DiscordRpc = false;
        public static int TargetFps = 0; // 0 = uncapped

        public const string Stage = "ml";
        public const string Build = "0.1.0";
    }
}
