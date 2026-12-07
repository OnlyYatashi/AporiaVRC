using UnityEngine;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    /// <summary>
    /// The menu's own font, borrowed for text we build rather than clone.
    /// </summary>
    /// <remarks>
    /// A TextMeshPro component created from nothing has no font asset and draws NOTHING AT ALL - no
    /// error, no fallback glyphs, just an empty rect. And there is no font of ours to give it:
    /// bundling one is the single thing the asset bundle rules forbid outright, because VRChat then
    /// refuses to open the bundle.
    ///
    /// So it is taken from whatever text is already on screen. That also means anything we draw
    /// matches the menu instead of sitting in it looking imported, and it follows VRChat's font if
    /// they ever change it.
    ///
    /// Cached, because the fallback search walks the whole canvas.
    /// </remarks>
    internal static class MenuFont
    {
        private static TMP_FontAsset _cached;

        /// <summary>
        /// A usable font, searching near first and then the whole canvas. Null if there is none.
        /// </summary>
        /// <remarks>
        /// Near first on purpose: a sweep of the canvas walks every component in the Main Menu, and
        /// the page a control is being built on already has a row of labels sitting on it.
        /// </remarks>
        internal static TMP_FontAsset Of(Transform near)
        {
            if (_cached != null) return _cached;

            if (near != null)
                _cached = In(near) ?? In(near.root);

            return _cached;
        }

        private static TMP_FontAsset In(Transform where)
        {
            if (where == null) return null;

            try
            {
                foreach (var found in where.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (found == null || found.font == null) continue;

                    return found.font;
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// A label built from nothing, stretched to fill its parent. Null if there is no font.
        /// </summary>
        /// <remarks>
        /// Returns null rather than an empty object when the font cannot be found, so a caller can
        /// carry on without one - a missing font should cost a label, never a control.
        /// </remarks>
        internal static TextMeshProUGUI Make(Transform parent, float size, TextAlignmentOptions align,
            float padLeft = 0f, float padRight = 0f)
        {
            TMP_FontAsset font = Of(parent);
            if (font == null || parent == null) return null;

            var obj = new GameObject("Label");
            obj.transform.SetParent(parent, false);

            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(padLeft, 0f);
            rect.offsetMax = new Vector2(-padRight, 0f);

            var text = obj.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = align;
            text.raycastTarget = false;

            return text;
        }
    }
}
