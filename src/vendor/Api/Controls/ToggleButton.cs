// VRTool.Api — ported from VRTool ButtonAPI.Controls.ToggleButton.
//
// Clones the square toggle tile (GetQMToggleButton -> Button_Mute family; Icons/Icon_On,
// Icons/Icon_Off, TextLayoutParent). VRTool drove a UnityEngine.UI.Toggle.onValueChanged; that
// real Toggle is PREFERRED here when the donor carries one (requirement #3 — no extra patch). On
// 1921 these tiles click through VRCButtonHandle instead, so when there is no real Toggle the click
// is routed through VRTool's single click patch (WUtils.WireClick) and the state is tracked here.

using System;
using UnityEngine;
using UnityEngine.UI;

namespace VRTool.Api
{
    public class ToggleButton : Toggle
    {
        // Aporia shows BOTH icons as a centred pair: X on the left, check on the right, the active
        // one bright and the other dimmed (Toggle.SetToggleState). Kept tight so the pair sits centred.
        private static readonly Vector2 IconOffSeat = new Vector2(-21f, 8f);
        private static readonly Vector2 IconOnSeat  = new Vector2(21f, 8f);
        private static readonly Vector2 IconSize    = new Vector2(52f, 52f);

        /// <summary>Re-seat the two icons (e.g. spread them out on a two-cell-wide tile).</summary>
        public void SeatIcons(Vector2 offPos, Vector2 onPos)
        {
            Seat(OffImage, offPos);
            Seat(OnImage, onPos);
        }

        /// <summary>Add a glyph that fades with the ON slot (a wide toggle's 3rd/4th icon), cloned from Icon_On.</summary>
        public void AddGlyph(Sprite sprite, Vector2 pos)
        {
            var on = OnImage;
            if (on == null || sprite == null) return;
            var go = Object.Instantiate(on.gameObject, on.transform.parent);
            go.name = "Icon_Extra" + Extras.Count;
            go.SetActive(true);
            go.transform.localScale = Vector3.one;
            var img = go.GetComponent<Image>();
            if (img == null) { Object.Destroy(go); return; }
            img.sprite = sprite;
            img.overrideSprite = sprite;
            img.preserveAspect = true;
            var c = img.color;
            img.color = new Color(c.r, c.g, c.b, _state ? 1f : 0.1f);
            Seat(img, pos);
            Extras.Add(img);
        }

        private static void Seat(Image img, Vector2 pos)
        {
            var rect = img?.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = IconSize;
        }

        public ToggleButton(
            Transform parent,
            string text,
            string tooltipWhileDisabled,
            string tooltipWhileEnabled,
            Action<bool> stateChanged,
            Sprite onImage = null,
            Sprite offImage = null,
            bool defaultState = false,
            bool bgImage = false)
        {
            // The toggle donor (Button_Mute / Button_HideDrone) lives under the selected-user menu, which
            // may not be instantiated yet on a fresh Quick Menu. Never Instantiate(null) — that throws an
            // opaque Il2CppException. Prefer the real toggle tile; fall back to the always-present single
            // tile (it lacks Icon_On/Off, so the art swap simply no-ops but the control still works); if
            // even that is missing, leave gameObject null and bail so the rest of the menu still builds.
            var baseTile = VRToolApi.toggleButtonBase ?? VRToolApi.singleButtonBase;
            if (baseTile == null)
            {
                MelonLoader.MelonLogger.Warning("[VRTool] ToggleButton '" + text + "': no donor tile resolved (toggle+single both null); skipped.");
                return;
            }
            gameObject = Object.Instantiate(baseTile, parent);
            gameObject.name = "VRToolToggle_" + text;

            // The real toggle donor (Button_HideDrone) has Icons/Icon_Off + Icons/Icon_On
            // at (-48,36) and (48,36) respectively, with alpha fade for state (1.0 active,
            // 0.1 inactive). When the singleButtonBase fallback is used (only Icons/Icon),
            // replicate that layout from the Lens dump values.
            if (gameObject.transform.Find("Icons/Icon_On") == null)
            {
                var icons = gameObject.transform.Find("Icons");
                var icon = icons?.Find("Icon");
                if (icons != null && icon != null)
                {
                    icon.gameObject.SetActive(false);

                    var offObj = Object.Instantiate(icon.gameObject, icons);
                    offObj.name = "Icon_Off";
                    offObj.SetActive(true);
                    offObj.transform.localPosition = new Vector3(-48f, 36f, 0f);
                    offObj.transform.localScale = Vector3.one;
                    var offImg = offObj.GetComponent<UnityEngine.UI.Image>();
                    if (offImg != null) offImg.preserveAspect = true;

                    var onObj = Object.Instantiate(icon.gameObject, icons);
                    onObj.name = "Icon_On";
                    onObj.SetActive(true);
                    onObj.transform.localPosition = new Vector3(48f, 36f, 0f);
                    onObj.transform.localScale = Vector3.one;
                    var onImg = onObj.GetComponent<UnityEngine.UI.Image>();
                    if (onImg != null) onImg.preserveAspect = true;
                }
            }

            SetText(text);
            TglAction = stateChanged;
            _state = defaultState;

            // Tooltip (UiToggleTooltip on 1921, set via the localizable members).
            var tt = tooltip;
            if (tt != null)
            {
                if (!string.IsNullOrEmpty(tooltipWhileDisabled) || !string.IsNullOrEmpty(tooltipWhileEnabled))
                    SetTooltip(tooltipWhileDisabled, tooltipWhileEnabled);
                else
                    tt.enabled = false;
            }

            // On/off art (default to the generated check when none supplied).
            var on = OnImage;
            if (on != null)
            {
                on.sprite = onImage ?? VRToolApi.onIconSprite;
                on.overrideSprite = on.sprite;
            }
            var off = OffImage;
            if (off != null)
            {
                off.sprite = offImage ?? VRToolApi.offIconSprite;
                off.overrideSprite = off.sprite;
            }
            Seat(off, IconOffSeat);
            Seat(on, IconOnSeat);

            // Prefer the donor's own Toggle; otherwise go through the patch.
            var realToggle = toggle;
            if (realToggle != null)
            {
                realToggle.onValueChanged = new UnityEngine.UI.Toggle.ToggleEvent();
                realToggle.onValueChanged.AddListener(new Action<bool>(val =>
                {
                    if (!AllowUserInvoke) return;
                    _state = val;
                    SetToggleState(val, false);
                    try { TglAction?.Invoke(val); } catch { }
                }));
            }
            else
            {
                WUtils.WireClick(gameObject, () =>
                {
                    _state = !_state;
                    SetToggleState(_state, false);
                    try { TglAction?.Invoke(_state); } catch { }
                });
            }

            SetToggleState(defaultState, false);
        }

        // ---- Convenience overloads matching VRTool's call shapes ----

        public ToggleButton(MenuPage page, string text, string tooltip, Action<bool> stateChanged, bool defaultState = false)
            : this(page.menuContents, text, tooltip, tooltip, stateChanged, null, null, defaultState) { }

        public ToggleButton(ButtonGroup group, string text, string tooltip, Action<bool> stateChanged, bool defaultState = false)
            : this(group.gameObject.transform, text, tooltip, tooltip, stateChanged, null, null, defaultState) { }

        public ToggleButton(CollapsibleButtonGroup group, string text, string tooltip, Action<bool> stateChanged, bool defaultState = false)
            : this(group.buttonGroup.gameObject.transform, text, tooltip, tooltip, stateChanged, null, null, defaultState) { }

        public ToggleButton(MenuPage page, string text, string offTooltip, string onTooltip, Action<bool> stateChanged, Sprite onImage = null, Sprite offImage = null, bool defaultState = false)
            : this(page.menuContents, text, offTooltip, onTooltip, stateChanged, onImage, offImage, defaultState) { }

        public ToggleButton(ButtonGroup group, string text, string offTooltip, string onTooltip, Action<bool> stateChanged, Sprite onImage = null, Sprite offImage = null, bool defaultState = false)
            : this(group.gameObject.transform, text, offTooltip, onTooltip, stateChanged, onImage, offImage, defaultState) { }

        public ToggleButton(CollapsibleButtonGroup group, string text, string offTooltip, string onTooltip, Action<bool> stateChanged, Sprite onImage = null, Sprite offImage = null, bool defaultState = false)
            : this(group.buttonGroup.gameObject.transform, text, offTooltip, onTooltip, stateChanged, onImage, offImage, defaultState) { }
    }
}
