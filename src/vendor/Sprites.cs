using System;
using System.Collections.Generic;
using System.IO;
using MelonLoader;
using UnityEngine;

namespace VRTool
{
    /// <summary>
    /// VRTool's shipped menu sprites. The PNGs under Resources/sprites are embedded by the csproj as
    /// VRTool.sprites.&lt;name&gt;.png; <see cref="Get"/> decodes one on first use into a Texture2D +
    /// Sprite and caches it. Art is white on transparent so the tile's own Image colour tints it.
    /// A missing or undecodable name returns null (logged once) so callers can fall back to the
    /// procedural art in Compat.SpriteHelper instead of throwing mid-build.
    /// </summary>
    internal static class Sprites
    {
        private const string Prefix = "VRTool.sprites.";
        private static readonly Dictionary<string, Sprite> _cache = new();

        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_cache.TryGetValue(name, out var cached)) return cached;

            Sprite sprite = null;
            try
            {
                byte[] png = ReadEmbedded(Prefix + name + ".png");
                if (png == null)
                {
                    MelonLogger.Warning("[VRTool] sprite '" + name + "' is not embedded.");
                }
                else
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        // VRChat calls Resources.UnloadUnusedAssets on world load; keep our art alive.
                        hideFlags = HideFlags.DontUnloadUnusedAsset
                    };
                    if (ImageConversion.LoadImage(tex, png))
                    {
                        sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                        sprite.name = "VRTool_" + name;
                        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    }
                    else
                    {
                        MelonLogger.Warning("[VRTool] sprite '" + name + "' failed to decode.");
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[VRTool] sprite '" + name + "' threw: " + ex.GetType().Name + ": " + ex.Message);
            }

            _cache[name] = sprite; // cache the miss too — one warning, not one per tile rebuild
            return sprite;
        }

        private static byte[] ReadEmbedded(string resource)
        {
            using var stream = typeof(Sprites).Assembly.GetManifestResourceStream(resource);
            if (stream == null) return null;
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        }
    }
}
