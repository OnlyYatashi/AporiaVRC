// VRTool: minimal compat shims standing in for the Infinium-only helpers the ported Button API
// pulls in (Infinium.workspace.* and Infinium.impl.assets). The goal is COMPILATION plus sane
// default behaviour — NOT full parity. Anything that stubs real behaviour is marked `// TODO VRTool:`.
//
// These replace, by namespace, the Infinium symbols the port referenced:
//   Logger, Common, Config, CoroutineHelper, SpriteHelper, PopupHelper, Align  (Infinium.workspace[.utility])
//   MenuTheme                                                                   (Infinium.workspace.core.gui.theme)
//   ClickPlate                                                                  (Infinium.workspace.core.gui.compat)
//   PanelPointer                                                                (Infinium.workspace.core.features.media)
//   VrcIcons, SpriteApi                                                         (Infinium.impl.assets)

using System;
using System.Collections;
using Il2CppInterop.Runtime;
using MelonLoader;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Il2CppTMPro;

namespace VRTool.ButtonApi.Compat
{
    /// <summary>Logging shim — forwards to MelonLoader's logger.</summary>
    internal static class Logger
    {
        public static void Info(string msg) => MelonLogger.Msg(msg);
        public static void Msg(string msg) => MelonLogger.Msg(msg);
        public static void Debug(string msg) => MelonLogger.Msg(msg);
        public static void Warn(string msg) => MelonLogger.Warning(msg);
        public static void Error(string msg) => MelonLogger.Error(msg);
    }

    /// <summary>Brand identity shim. Infinium's Config.PermIdentifier is the stable object/page prefix.</summary>
    internal static class Config
    {
        // TODO VRTool: stable identifier used for GameObject names and UIPage keys.
        public const string PermIdentifier = "VRTool";
    }

    /// <summary>General helpers shim.</summary>
    internal static class Common
    {
        // TODO VRTool: display brand title (Infinium used a themed name).
        public const string BrandTitle = "VRTool";

        /// <summary>
        /// VRChat's Main Menu root - 1:1 with Infinium's lookup. GameObject.Find only returns an
        /// ACTIVE object, so this stays null until VRChat has switched the menu canvas on and laid it
        /// out; the old FindObjectsOfTypeAll version answered while the canvas was still inactive,
        /// and a page cloned that early came out with its sidebar cells never laid out.
        /// </summary>
        internal static GameObject GetMainMenu() => GameObject.Find("UserInterface/Canvas_MainMenu(Clone)");
    }

    /// <summary>Coroutine runner shim — uses MelonLoader's coroutine host.</summary>
    internal static class CoroutineHelper
    {
        public static object Start(IEnumerator routine)
        {
            try { return MelonCoroutines.Start(routine); }
            catch { return null; }
        }

        public static void Stop(object token)
        {
            try { if (token != null) MelonCoroutines.Stop(token); }
            catch { }
        }
    }

    /// <summary>Sprite loading shim.</summary>
    internal static class SpriteHelper
    {
        // VRTool: the toggle X / check and the ring-X mark come from the embedded sprite set
        // (VRTool.Sprites); the procedural generators below are the fallback if a sprite is missing,
        // so the VRTool look still appears with no shipped assets.
        private static Sprite _off, _on, _glow, _mark;

        internal static Sprite LoadSpriteFromAppdata(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            switch (file)
            {
                case "ToggleSwitchOff.png": return _off ??= (VRTool.Sprites.Get("mark_x") ?? Mark(false));
                case "ToggleSwitchOn.png":  return _on ??= (VRTool.Sprites.Get("mark_check") ?? Mark(true));
                case "ButtonGlow.png":      return _glow ??= Glow();
                default: return null;
            }
        }

        internal static Sprite LoadMark()
        {
            if (_mark != null) return _mark;

            _mark = VRTool.Sprites.Get("tab_vrtool"); // the user's 1:1 logo remake
            if (_mark != null) return _mark;

            string path = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(),
                "UserData", "VRTool", "VRToolLogo.png");

            if (System.IO.File.Exists(path))
            {
                try
                {
                    byte[] data = System.IO.File.ReadAllBytes(path);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp
                    };
                    UnityEngine.ImageConversion.LoadImage(tex, data);
                    _mark = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f), 100f);
                    return _mark;
                }
                catch { }
            }

            _mark = MakeMark();
            return _mark;
        }

        private static Sprite MakeMark()
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) tex.SetPixel(x, y, clear);

            var c = Color.white;
            float sc = S / 24f;           // SVG units -> pixels
            float cx = 12f * sc, cy = 12f * sc, r = 8.6f * sc, half = 1.85f * sc * 0.5f;
            Ring(tex, cx, cy, r, half, c);
            Seg(tex, 7f * sc, 7f * sc, 17f * sc, 17f * sc, half, c);
            Seg(tex, 17f * sc, 7f * sc, 7f * sc, 17f * sc, half, c);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        // Anti-aliased annulus: fully opaque within +/- half of radius r, one-pixel feathered edge.
        private static void Ring(Texture2D t, float cx, float cy, float r, float half, Color col)
        {
            int S = t.width;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float edge = Mathf.Abs(d - r);
                    if (edge <= half) t.SetPixel(x, y, col);
                    else if (edge <= half + 1f)
                    {
                        float a = Mathf.Clamp01(half + 1f - edge);
                        var prev = t.GetPixel(x, y);
                        t.SetPixel(x, y, Color.Lerp(prev, col, a * col.a));
                    }
                }
        }

        private static Sprite Mark(bool on)
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) tex.SetPixel(x, y, clear);
            if (on)
            {
                Seg(tex, 15f, 32f, 27f, 20f, 5f, Color.white);
                Seg(tex, 27f, 20f, 50f, 46f, 5f, Color.white);
            }
            else
            {
                Seg(tex, 16f, 16f, 48f, 48f, 5f, Color.white);
                Seg(tex, 48f, 16f, 16f, 48f, 5f, Color.white);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite Glow()
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (S - 1) / 2f, r = c;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / r;
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.8f));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void Seg(Texture2D t, float x0, float y0, float x1, float y1, float th, Color c)
        {
            int S = t.width;
            int minx = (int)Mathf.Max(0, Mathf.Min(x0, x1) - th - 1), maxx = (int)Mathf.Min(S - 1, Mathf.Max(x0, x1) + th + 1);
            int miny = (int)Mathf.Max(0, Mathf.Min(y0, y1) - th - 1), maxy = (int)Mathf.Min(S - 1, Mathf.Max(y0, y1) + th + 1);
            for (int y = miny; y <= maxy; y++)
                for (int x = minx; x <= maxx; x++)
                    if (DistToSeg(x + 0.5f, y + 0.5f, x0, y0, x1, y1) <= th) t.SetPixel(x, y, c);
        }

        private static float DistToSeg(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            if (len2 < 1e-4f) return Mathf.Sqrt((px - ax) * (px - ax) + (py - ay) * (py - ay));
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / len2);
            float cx = ax + t * dx, cy = ay + t * dy;
            return Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
        }
    }

    /// <summary>HUD popup shim.</summary>
    internal static class PopupHelper
    {
        // TODO VRTool: Infinium showed a HUD toast; here it is a no-op (logged for visibility).
        internal static void HudMessage(string title, string body) { /* no-op */ }
    }

    /// <summary>TextMeshPro alignment constants the port references as Align.Center / Align.Left.</summary>
    internal static class Align
    {
        internal static readonly TextAlignmentOptions Center = TextAlignmentOptions.Center;
        internal static readonly TextAlignmentOptions Left = TextAlignmentOptions.Left;
        internal static readonly TextAlignmentOptions Right = TextAlignmentOptions.Right;
    }

    /// <summary>Menu theme shim.</summary>
    internal static class MenuTheme
    {
        // TODO VRTool: fixed accent (Infinium pulled this from the live VRC+ palette).
        internal static Color Vibrant => new Color(0.79f, 0.31f, 0.94f, 1f);

        // TODO VRTool: Infinium re-skinned cloned buttons to the client's own plate art. No-op here.
        internal static void SkinButton(Transform button) { /* no-op */ }
    }

    /// <summary>Icon lookups. Infinium resolved sprites by name from VRChat's own UI art / its asset packs.</summary>
    internal static class VrcIcons
    {
        // TODO VRTool: resolve a VRChat UI sprite by name. Returning null makes IconRow fall back to a letter.
        internal static Sprite Find(string name) => null;
    }

    internal static class SpriteApi
    {
        // TODO VRTool: load an Infinium-packaged sprite by name. Null = no art.
        internal static Sprite Load(string name) => null;
    }

    /// <summary>Binds a plain uGUI Button's click, the way Infinium's ClickPlate did.</summary>
    internal static class ClickPlate
    {
        internal static void Bind(Button button, Action onClick)
        {
            if (button == null || onClick == null) return;
            try
            {
                button.onClick ??= new Button.ButtonClickedEvent();
                button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClick));
            }
            catch { }
        }
    }

    /// <summary>
    /// Pointer state used by IconRow's click/hover poll. Infinium's PanelPointer knew the active
    /// menu camera and whether the pointer was free; here it is a best-effort desktop-mouse stand-in.
    /// </summary>
    internal static class PanelPointer
    {
        // TODO VRTool: Infinium tracked drags/modals. Always-free is fine for a desktop mouse poll.
        internal static bool Free => true;

        // TODO VRTool: the camera the menu is rendered through. Main camera is the usual desktop case.
        internal static Camera Cam() => Camera.main;

        internal static Vector2 Aim() => Input.mousePosition;
    }
}
