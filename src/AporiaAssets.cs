using System;
using System.Reflection;
using UnityEngine;

namespace Aporia
{
    /// <summary>The embedded Aporia logo (portal-O PNG), decoded into a texture for the ImGui HUD + QM tab.</summary>
    internal static class AporiaAssets
    {
        public static IntPtr LogoId { get; private set; }
        public static bool HasLogo => LogoId != IntPtr.Zero;
        public static int LogoW { get; private set; }
        public static int LogoH { get; private set; }

        /// <summary>The square portal-ring mark, for the Quick-Menu tab + expand icons.</summary>
        public static Sprite MarkSprite { get; private set; }

        public static void Load()
        {
            LogoId = IntPtr.Zero; LogoW = LogoH = 0;
            var logo = Decode("Aporia.aporia_logo.png");
            if (logo != null) { LogoW = logo.width; LogoH = logo.height; LogoId = AporiaImGui.Register(logo); }

            var mark = Decode("Aporia.aporia_mark.png");
            if (mark != null)
            {
                try { MarkSprite = Sprite.Create(mark, new Rect(0, 0, mark.width, mark.height), new Vector2(0.5f, 0.5f), 100f); MarkSprite.hideFlags = HideFlags.DontUnloadUnusedAsset; }
                catch { }
            }
            Log.Msg($"Aporia assets loaded (logo {LogoW}x{LogoH}, mark {(MarkSprite != null ? "ok" : "missing")}).");
        }

        private static Texture2D Decode(string name)
        {
            try
            {
                byte[] png = ReadEmbedded(name);
                if (png == null) { Log.Warn("Aporia: asset missing: " + name); return null; }
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                };
                if (!ImageConversion.LoadImage(tex, png)) { Log.Warn("Aporia: PNG decode failed: " + name); return null; }
                return tex;
            }
            catch (Exception ex) { Log.Error("Aporia asset decode failed: " + name, ex); return null; }
        }

        private static byte[] ReadEmbedded(string name)
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) return null;
            var buf = new byte[s.Length];
            int off = 0, n;
            while (off < buf.Length && (n = s.Read(buf, off, buf.Length - off)) > 0) off += n;
            return buf;
        }
    }
}
