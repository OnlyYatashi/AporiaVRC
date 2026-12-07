// VRTool.Api — ported from VRTool ButtonAPI.Controls.Base_Classes.Toggle, retargeted:
//  * on/off art is Icons/Icon_On // Icons/Icon_Off on 1921 (the dumped Button_HideDrone layout);
//  * the toggle tooltip type (UiToggleTooltip) still exists, but its strings are set through
//    _localizableString / _alternateLocalizableString (the 1921 members the working port uses),
//    NOT the old field_Public_String_0/1;
//  * the tile has no UnityEngine.UI.Toggle of its own, so state is tracked here and the click is
//    routed through the patch — but a real Toggle is PREFERRED when the donor carries one.

using System;
using UnityEngine;
using UnityEngine.UI;
using UIToggle = UnityEngine.UI.Toggle;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class Toggle : ControlWithText
    {
        public bool ToolTipOne;
        public bool AllowUserInvoke = true;
        public bool NextState;
        public bool NextIsInvoke;
        public Action<bool> TglAction;
        protected bool _state;

        /// <summary>Extra glyphs (beyond Icon_Off/Icon_On) that follow the ON slot's fade — e.g. Fly's figure.</summary>
        protected readonly System.Collections.Generic.List<Image> Extras = new();

        public UIToggle toggle => gameObject == null ? null : gameObject.GetComponentInChildren<UIToggle>(true);
        public UiToggleTooltip tooltip => gameObject == null ? null : gameObject.GetComponentInChildren<UiToggleTooltip>(true);

        public Image OnImage
            => transform?.Find("Icons/Icon_On")?.GetComponentInChildren<Image>(true)
            ?? transform?.Find("Icon_On")?.GetComponentInChildren<Image>(true);

        public Image OffImage
            => transform?.Find("Icons/Icon_Off")?.GetComponentInChildren<Image>(true)
            ?? transform?.Find("Icon_Off")?.GetComponentInChildren<Image>(true);

        public bool ToggleState => _state;

        /// <summary>Dims an icon via a CanvasGroup alpha multiplier (StyleElement can't stomp this, unlike Image.color).</summary>
        private static void DimTo(GameObject go, float alpha)
        {
            if (go == null) return;
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) { cg = go.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; }
            cg.alpha = alpha;
        }

        public void SetInteractable(bool val)
        {
            var t = toggle; if (t != null) t.interactable = val;
            var v = gameObject?.GetComponent<VRCButtonHandle>(); if (v != null) v.interactable = val;
        }

        public void SetToggleState(bool newState, bool invoke = false)
        {
            NextState = newState;
            NextIsInvoke = invoke;
            _state = newState;

            // Aporia shows BOTH icons; the active one bright, the other dimmed. These VRChat tiles carry a
            // StyleElement that re-applies the icon COLOUR every frame and stomps an alpha fade, so the dim
            // goes on a CanvasGroup (a separate alpha multiplier StyleElement doesn't touch) instead.
            var on = OnImage;
            if (on != null) { on.gameObject.SetActive(true); DimTo(on.gameObject, newState ? 1f : 0.22f); }
            var off = OffImage;
            if (off != null) { off.gameObject.SetActive(true); DimTo(off.gameObject, newState ? 0.22f : 1f); }
            foreach (var e in Extras)
            {
                if (e == null) continue;
                var c = e.color;
                e.color = new Color(c.r, c.g, c.b, newState ? 1f : 0.1f);
            }

            var t = toggle;
            if (t != null)
            {
                AllowUserInvoke = false;
                t.isOn = newState;
                AllowUserInvoke = true;
            }

            if (invoke)
            {
                try { TglAction?.Invoke(newState); } catch { }
            }
        }

        public void SetTooltip(string newOffTooltip, string newOnTooltip)
        {
            var tt = tooltip;
            if (tt == null) return;
            var onLs = ApiUtils.LocalizeString(newOnTooltip ?? string.Empty);
            var offLs = ApiUtils.LocalizeString(newOffTooltip ?? newOnTooltip ?? string.Empty);
            try { tt._localizableString = onLs; tt._alternateLocalizableString = offLs; } catch { }
        }

        public void SetOnIcon(Sprite newIcon)
        {
            var img = OnImage; if (img == null) return;
            if (newIcon == null) { img.gameObject.SetActive(false); return; }
            img.sprite = newIcon; img.overrideSprite = newIcon; img.gameObject.SetActive(true);
        }

        public void SetOffIcon(Sprite newIcon)
        {
            var img = OffImage; if (img == null) return;
            if (newIcon == null) { img.gameObject.SetActive(false); return; }
            img.sprite = newIcon; img.overrideSprite = newIcon; img.gameObject.SetActive(true);
        }
    }
}
