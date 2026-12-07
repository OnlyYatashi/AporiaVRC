// VRTool.Api — ported from VRTool ButtonAPI.Controls.HalfButton.
//
// VRTool reshaped a single tile into a wide, short "half" button and referenced its own console
// (CLog) and UIInvisibleGraphic. Here the wide tile comes from the real 1921 half tile (GetQMHalfButton
// -> Button_LiveNow), art at Icons/Icon, caption via the TMP child, clicked through VRTool's single
// click patch. The console calls are replaced with the compat Logger; the paths are the 1921 ones
// (Icons/Icon, Icons/Icon_On // Icons/Icon_Off, Background), resolved defensively.

using System;
using UnityEngine;
using UnityEngine.UI;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public static class HalfButton
    {
        public enum HalfType { Top, Normal, Bottom }

        private static TextMeshProUGUIEx CaptionOf(GameObject go) => go.GetComponentInChildren<TextMeshProUGUIEx>(true);
        private static Image IconOf(GameObject go)
            => go.transform.Find("Icons/Icon")?.GetComponent<Image>() ?? go.transform.Find("Icon")?.GetComponent<Image>();
        private static Image OnIconOf(GameObject go)
            => go.transform.Find("Icons/Icon_On")?.GetComponent<Image>() ?? go.transform.Find("Icon_On")?.GetComponent<Image>();
        private static Image OffIconOf(GameObject go)
            => go.transform.Find("Icons/Icon_Off")?.GetComponent<Image>() ?? go.transform.Find("Icon_Off")?.GetComponent<Image>();

        private static void ApplyTooltip(GameObject go, string tooltip)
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

        public static GameObject SingleHalfButton(GameObject menu, string text, string tooltip, Action action, Vector3 pos, Sprite icon = null, HalfType type = HalfType.Normal, bool isGroup = false)
        {
            var go = Object.Instantiate(VRToolApi.halfButtonBase, menu.transform);
            go.name = "Button_" + text;

            WUtils.WireClick(go, () =>
            {
                try { action?.Invoke(); }
                catch (Exception ex) { Logger.Error($"[VRTool] HalfButton '{text}' click threw: {ex.Message}"); }
            });

            var caption = CaptionOf(go);
            if (caption != null) { caption.text = text; caption.fontSize = 22f; try { caption._localizableString = ApiUtils.LocalizeString(text); } catch { } }

            ApplyTooltip(go, tooltip);

            var iconImg = IconOf(go);
            if (iconImg != null)
            {
                if (icon != null) { iconImg.sprite = icon; iconImg.overrideSprite = icon; iconImg.gameObject.SetActive(true); }
                else iconImg.gameObject.SetActive(false);
            }

            go.transform.localRotation = Quaternion.identity;
            go.transform.localPosition = pos;
            return go;
        }

        public static GameObject SingleHalfToggle(GameObject menu, string text, string onTooltip, string offTooltip, Action<bool> stateChange, Vector3 pos, Sprite onSprite = null, Sprite offSprite = null, float fontSize = 24f, bool baseState = false)
        {
            var go = Object.Instantiate(VRToolApi.toggleButtonBase, menu.transform);
            go.name = "Toggle_" + text;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localPosition = pos;

            var on = OnIconOf(go);
            if (on != null) { on.sprite = onSprite ?? VRToolApi.onIconSprite; on.overrideSprite = on.sprite; on.gameObject.SetActive(baseState); }
            var off = OffIconOf(go);
            if (off != null) { if (offSprite != null) { off.sprite = offSprite; off.overrideSprite = offSprite; } off.gameObject.SetActive(!baseState); }

            bool state = baseState;
            WUtils.WireClick(go, () =>
            {
                try
                {
                    state = !state;
                    if (on != null) on.gameObject.SetActive(state);
                    if (off != null) off.gameObject.SetActive(!state);
                    stateChange?.Invoke(state);
                }
                catch (Exception ex) { Logger.Error($"[VRTool] HalfToggle '{text}' threw: {ex.Message}"); }
            });

            var tt = go.GetComponentInChildren<UiToggleTooltip>(true);
            if (tt != null)
            {
                if (!string.IsNullOrEmpty(onTooltip) || !string.IsNullOrEmpty(offTooltip))
                {
                    try { tt._localizableString = ApiUtils.LocalizeString(onTooltip ?? string.Empty); tt._alternateLocalizableString = ApiUtils.LocalizeString(offTooltip ?? onTooltip ?? string.Empty); } catch { }
                }
                else tt.enabled = false;
            }

            var caption = CaptionOf(go);
            if (caption != null) { caption.text = text; caption.fontSize = fontSize; try { caption._localizableString = ApiUtils.LocalizeString(text); } catch { } }

            return go;
        }

        public static GameObject GroupOfHalfButtons(GameObject menu, string firstName, string firstTooltip, Action action, Vector3 pos, string secondName = null, string secondTooltip = null, Action secondAction = null, string thirdName = null, string thirdTooltip = null, Action thirdAction = null)
        {
            var root = new GameObject("GroupOfHalfButtons");
            root.transform.SetParent(menu.transform, false);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            root.transform.localPosition = pos;
            root.AddComponent<LayoutElement>();

            var holder = new GameObject("Buttons_[VRTool]");
            holder.transform.SetParent(root.transform, false);

            SingleHalfButton(holder, firstName, firstTooltip, action, new Vector3(0f, 10.7f, 0f), null, HalfType.Top, true);
            if (secondAction != null)
                SingleHalfButton(holder, secondName, secondTooltip, secondAction, new Vector3(0f, -1.36f, 0f), null, HalfType.Normal, true);
            if (!string.IsNullOrEmpty(thirdName))
                SingleHalfButton(holder, thirdName, thirdTooltip, thirdAction, new Vector3(0f, -13.88f, 0f), null, HalfType.Bottom, true);

            return root;
        }
    }
}
