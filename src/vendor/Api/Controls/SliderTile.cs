// VRTool.Api — VRTool's −/reset/+ slider TILE (not the audio-row slider): a cloned square tile,
// two cells wide, carrying three icon slots (minus dim, reset bright, plus dim) over a live
// caption "Label: value". The tile has a single VRCButtonHandle, so the click is registered ZONED
// (VRToolClickPatch.RegisterZoned) and the hit's x picks the part: left third −, middle reset,
// right third +.

using System;
using System.Globalization;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class SliderTile : ControlWithText
    {
        // Same y-seat as the toggle icons (Lens-measured 2026-10-15); x as a fraction of the tile width.
        private const float IconY = 7.194f;
        private const float IconSize = 72f;
        private const float SideX = 0.28f;
        private const float DimAlpha = 0.45f;

        private readonly string _label;
        private readonly float _min, _max, _default, _step;
        private readonly Action<float> _onChange;
        private float _value;

        public float Value => _value;

        /// <param name="width">The tile's laid-out width (two cells + spacing) — needed to seat the side icons before layout runs.</param>
        public SliderTile(Transform parent, string label, string tooltip, Action<float> onChange,
                          float min, float max, float defaultValue, float step, float width)
        {
            var baseTile = VRToolApi.singleButtonBase;
            if (baseTile == null)
            {
                MelonLoader.MelonLogger.Warning("[VRTool] SliderTile '" + label + "': no single tile donor; skipped.");
                return;
            }

            _label = label; _min = min; _max = max; _default = defaultValue; _step = step; _onChange = onChange;
            _value = Mathf.Clamp(defaultValue, min, max);

            gameObject = Object.Instantiate(baseTile, parent);
            gameObject.name = "VRToolSlider_" + label;

            // Drops the donor's job and VRChat's onClick; the real routing is the zoned registration.
            WUtils.WireClick(gameObject, () => { });
            VRTool.VRToolClickPatch.RegisterZoned(gameObject, x =>
            {
                if (x < 1f / 3f) Step(-1);
                else if (x > 2f / 3f) Step(+1);
                else Reset();
            });

            // The donor's Icons/Icon is the template for the three slots.
            var icons = transform.Find("Icons");
            var tpl = icons?.Find("Icon");
            if (tpl != null)
            {
                tpl.gameObject.SetActive(false);
                Slot(tpl, icons, "Icon_Minus", VRTool.Sprites.Get("mark_minus"), new Vector2(-SideX * width, IconY), DimAlpha);
                Slot(tpl, icons, "Icon_Reset", VRTool.Sprites.Get("mark_reset"), new Vector2(0f, IconY), 1f);
                Slot(tpl, icons, "Icon_Plus",  VRTool.Sprites.Get("mark_plus"),  new Vector2(SideX * width, IconY), DimAlpha);
            }

            var tx = text;
            if (tx != null) tx.alignment = TextAlignmentOptions.Center;
            GlyphTileBase.StretchCaption(gameObject, width);
            Caption();

            foreach (var t in gameObject.GetComponents<ToolTip>())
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

        public SliderTile(CollapsibleButtonGroup group, string label, string tooltip, Action<float> onChange, float min, float max, float defaultValue, float step, float width)
            : this(group.buttonGroup.gameObject.transform, label, tooltip, onChange, min, max, defaultValue, step, width) { }

        public void SetValue(float value, bool invoke = false)
        {
            _value = Mathf.Clamp(value, _min, _max);
            Caption();
            if (invoke) try { _onChange?.Invoke(_value); } catch { }
        }

        public void Step(int direction) => SetValue(_value + direction * _step, true);
        public void Reset() => SetValue(_default, true);

        private void Caption()
        {
            string v = Mathf.Approximately(_step, Mathf.Round(_step))
                ? Mathf.Round(_value).ToString(CultureInfo.InvariantCulture)
                : _value.ToString("0.0", CultureInfo.InvariantCulture);
            SetText(_label + ": " + v);
        }

        // One icon slot cloned from the donor's icon: keeps its tinted colour (the menu theme drives it),
        // only the alpha changes so −/+ read dimmer than reset, like VRTool.
        private static void Slot(Transform template, Transform icons, string name, Sprite sprite, Vector2 pos, float alpha)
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
                var c = img.color;
                img.color = new Color(c.r, c.g, c.b, alpha);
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
        }
    }
}
