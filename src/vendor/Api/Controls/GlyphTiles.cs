// VRTool.Api — VRTool's multi-glyph wide tiles: a cloned square tile carrying N icon slots spread
// evenly across its width over the caption. Two flavours:
//   ModeTile        — one tile click cycles the mode; glyph[mode] bright, the rest dim (Jump mode:
//                     X / arrow / infinity / figure).
//   ActionStripTile — each glyph is its own action; the click is ZONED (VRToolClickPatch
//                     .RegisterZoned) and the hit's x picks the glyph (Teleportation: save /
//                     teleport / back).

using System;
using System.Collections.Generic;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public abstract class GlyphTileBase : ControlWithText
    {
        // Same y-seat/size as the toggle icons (Lens-measured 2026-10-15). Slots are spread over
        // Spread of the tile width: slot i of n sits at ((i + .5) / n - .5) * width * Spread.
        protected const float IconY = 7.194f;
        protected const float IconSize = 72f;
        protected const float Spread = 0.86f;
        protected const float BrightAlpha = 1f, DimAlpha = 0.1f;

        protected readonly List<Image> Slots = new();
        protected readonly int Count;

        public static float SlotX(int i, int n, float width) => ((i + 0.5f) / n - 0.5f) * width * Spread;

        protected GlyphTileBase(Transform parent, string label, string tooltip, string[] sprites, float width, string namePrefix)
        {
            Count = sprites?.Length ?? 0;
            var baseTile = VRToolApi.singleButtonBase;
            if (baseTile == null || Count == 0)
            {
                MelonLoader.MelonLogger.Warning("[VRTool] " + namePrefix + label + ": no single tile donor or no glyphs; skipped.");
                return;
            }

            gameObject = Object.Instantiate(baseTile, parent);
            gameObject.name = namePrefix + label;

            SetText(label);
            var tx = text;
            if (tx != null) tx.alignment = TextAlignmentOptions.Center;
            StretchCaption(gameObject, width);
            ApplyTooltip(gameObject, tooltip);

            // The donor's Icons/Icon is the template for every slot.
            var icons = transform.Find("Icons");
            var tpl = icons?.Find("Icon");
            if (tpl == null) return;
            tpl.gameObject.SetActive(false);
            for (int i = 0; i < Count; i++)
                Slots.Add(MakeSlot(tpl, icons, "Icon_" + i, VRTool.Sprites.Get(sprites[i]), new Vector2(SlotX(i, Count, width), IconY)));
        }

        protected void SetAlpha(int i, float alpha)
        {
            if (i < 0 || i >= Slots.Count) return;
            var img = Slots[i];
            if (img == null) return;
            var c = img.color;
            img.color = new Color(c.r, c.g, c.b, alpha);
        }

        // The tile ROOT carries a VerticalLayoutGroup that places the caption holder (TextLayoutParent)
        // every frame — writing the holder's anchors/position is undone on the next layout pass (Lens
        // dump Button_AddToFavorites: root components include VerticalLayoutGroup; the holder has a
        // LayoutElement; the TMP inside stretches to the holder). So centre the caption THROUGH the
        // layout: centre the group's child alignment and give the holder the tile's width.
        private const float CaptionInset = 8f;

        internal static void StretchCaption(GameObject tile, float width)
        {
            if (tile == null) return;
            var tmp = tile.GetComponentInChildren<TextMeshProUGUIEx>(true);
            if (tmp == null) return;

            var group = tile.GetComponent<VerticalLayoutGroup>();
            if (group != null)
            {
                // Keep the vertical third of the anchor (Upper/Middle/Lower), force the horizontal to Center.
                int a = (int)group.childAlignment;
                group.childAlignment = (TextAnchor)(a / 3 * 3 + 1);
                group.childControlWidth = true;
                group.childForceExpandWidth = true;
                int side = Mathf.RoundToInt(CaptionInset);
                var p = group.padding;
                group.padding = new RectOffset(side, side, p.top, p.bottom);
            }

            var holderT = tmp.transform.parent != null && tmp.transform.parent != tile.transform ? tmp.transform.parent : tmp.transform;
            var le = holderT.GetComponent<LayoutElement>() ?? holderT.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width - 2f * CaptionInset;
            le.minWidth = 0f;
            le.flexibleWidth = 1f;

            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = true;
        }

        /// <summary>Seat a single tile's lone icon like the toggle icons (same y, 72px) so all tiles match.</summary>
        internal static void SeatSingleIcon(Image img)
        {
            var rect = img?.GetComponent<RectTransform>();
            if (rect == null) return;
            img.preserveAspect = true;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, IconY);
            rect.sizeDelta = new Vector2(IconSize, IconSize);
        }

        internal static void ApplyTooltip(GameObject go, string tooltip)
        {
            foreach (var t in go.GetComponents<ToolTip>())
            {
                if (t == null) continue;
                if (!string.IsNullOrEmpty(tooltip))
                {
                    var ls = ApiUtils.LocalizeString(tooltip);
                    t._localizableString = ls;
                    t._alternateLocalizableString = ls;
                }
                else t.enabled = false;
            }
        }

        // One slot cloned from the donor's icon: keeps its themed colour, alpha is the state.
        internal static Image MakeSlot(Transform template, Transform icons, string name, Sprite sprite, Vector2 pos)
        {
            var go = Object.Instantiate(template.gameObject, icons);
            go.name = name;
            go.SetActive(true);
            go.transform.localScale = Vector3.one;

            var img = go.GetComponent<Image>();
            if (img != null)
            {
                if (sprite != null) { img.sprite = sprite; img.overrideSprite = sprite; }
                img.preserveAspect = true;
            }

            var rect = go.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = pos;
                rect.sizeDelta = new Vector2(IconSize, IconSize);
            }
            return img;
        }
    }

    /// <summary>Each glyph is a mode: clicking a glyph selects it (bright), the others go dim.</summary>
    public class ModeTile : GlyphTileBase
    {
        private int _mode;
        private readonly Action<int> _onChange;

        public int Mode => _mode;

        public ModeTile(Transform parent, string label, string tooltip, string[] sprites, int defaultMode, Action<int> onChange, float width)
            : base(parent, label, tooltip, sprites, width, "VRToolMode_")
        {
            if (gameObject == null) return;
            _onChange = onChange;
            _mode = Count == 0 ? 0 : Mathf.Clamp(defaultMode, 0, Count - 1);
            WUtils.WireClick(gameObject, () => { }); // drops the donor's job; routing is the zoned handler
            int n = Count;
            VRTool.VRToolClickPatch.RegisterZoned(gameObject, x => Set(Mathf.Clamp((int)(x * n), 0, n - 1), true));
            Apply();
        }

        public void Set(int mode, bool invoke = false)
        {
            if (Count == 0) return;
            _mode = Mathf.Clamp(mode, 0, Count - 1);
            Apply();
            if (invoke) try { _onChange?.Invoke(_mode); } catch { }
        }

        private void Apply()
        {
            for (int i = 0; i < Slots.Count; i++)
                SetAlpha(i, i == _mode ? BrightAlpha : DimAlpha);
        }
    }

    /// <summary>Each glyph is its own button: the zoned click maps the hit's x to a glyph index.</summary>
    public class ActionStripTile : GlyphTileBase
    {
        public ActionStripTile(Transform parent, string label, string tooltip, string[] sprites, Action[] actions, float width)
            : base(parent, label, tooltip, sprites, width, "VRToolStrip_")
        {
            if (gameObject == null) return;
            WUtils.WireClick(gameObject, () => { }); // drops the donor's job; routing is the zoned handler
            int n = Count;
            VRTool.VRToolClickPatch.RegisterZoned(gameObject, x =>
            {
                int i = Mathf.Clamp((int)(x * n), 0, n - 1);
                if (actions != null && i < actions.Length)
                    try { actions[i]?.Invoke(); } catch { }
            });
        }
    }
}
