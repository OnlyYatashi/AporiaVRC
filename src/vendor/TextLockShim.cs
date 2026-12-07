namespace VRTool.Features
{
    // Shim for Aporia: VRTool's real TextLock pins a TMP label's style via a Harmony setter patch so
    // VRChat can't restyle it. Aporia doesn't need the lock — just apply the style once.
    internal static class TextLock
    {
        public static void Hold(Il2CppTMPro.TMP_Text text, Il2CppTMPro.FontStyles style)
        {
            try { if (text != null) text.fontStyle = style; } catch { }
        }
    }
}
