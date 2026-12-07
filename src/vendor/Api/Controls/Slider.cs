// VRTool.Api — ported from VRTool ButtonAPI.Controls.Slider, retargeted to the 1921 audio
// Master row (GetQMSlider). The row's pieces moved: title is LeftItemContainer/Title, the value
// readout is RightItemContainer/Text_MM_H3, and the track is RightItemContainer/Slider, a
// SnapSliderExtendedCallbacks (VRChat's SnapSlider : UnityEngine.UI.Slider). A sibling
// Cell_MM_ToggleButton is switched off. Whole-number snapping is disabled so small ranges work.

using System;
using System.Globalization;
using UnityEngine;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class Slider : GenericControl
    {
        public readonly TextMeshProUGUIEx sliderText;
        public readonly TextMeshProUGUIEx sliderPercentText;
        public readonly SnapSliderExtendedCallbacks sliderSlider;

        private readonly bool _floor;
        private readonly bool _percent;

        public Slider(
            Transform parent,
            string text,
            string tooltip,
            Action<float> onSliderAdjust,
            float minValue = 0f,
            float maxValue = 100f,
            float defaultValue = 50f,
            bool floor = false,
            bool percent = true,
            bool isGroup = false)
        {
            _floor = floor;
            _percent = percent;

            gameObject = Object.Instantiate(VRToolApi.sliderBase, parent);
            gameObject.name = "WorldSlider_" + text;

            sliderText = gameObject.transform.Find("LeftItemContainer/Title")?.GetComponent<TextMeshProUGUIEx>()
                      ?? gameObject.GetComponentInChildren<TextMeshProUGUIEx>(true);
            if (sliderText != null)
            {
                sliderText.richText = true;
                sliderText.text = text;
                try { sliderText._localizableString = ApiUtils.LocalizeString(text); } catch { }
            }

            var pct = gameObject.transform.Find("RightItemContainer/Text_MM_H3");
            pct?.gameObject.SetActive(true);
            sliderPercentText = pct?.GetComponent<TextMeshProUGUIEx>();

            gameObject.transform.Find("RightItemContainer/Cell_MM_ToggleButton")?.gameObject.SetActive(false);

            sliderSlider = gameObject.transform.Find("RightItemContainer/Slider")?.GetComponent<SnapSliderExtendedCallbacks>();
            if (sliderSlider != null)
            {
                sliderSlider.wholeNumbers = false;
                sliderSlider.minValue = minValue;
                sliderSlider.maxValue = maxValue;
                sliderSlider.onValueChanged = new UnityEngine.UI.Slider.SliderEvent();
                sliderSlider.onValueChanged.AddListener(new Action<float>(val =>
                {
                    WritePercent(val);
                    try { onSliderAdjust?.Invoke(val); } catch { }
                }));
                sliderSlider.Set(defaultValue, false);
            }

            WritePercent(defaultValue);

            // Tooltip(s).
            foreach (var t in gameObject.GetComponents<ToolTip>())
            {
                if (t == null) continue;
                if (!string.IsNullOrEmpty(tooltip))
                {
                    var ls = ApiUtils.LocalizeString(tooltip);
                    t._localizableString = ls;
                    t._alternateLocalizableString = ls;
                }
                else
                {
                    t.enabled = false;
                }
            }
        }

        public Slider(MenuPage page, string text, string tooltip, Action<float> onSliderAdjust, float minValue = 0f, float maxValue = 100f, float defaultValue = 50f, bool floor = false, bool percent = true, bool isGroup = false)
            : this(page.menuContents, text, tooltip, onSliderAdjust, minValue, maxValue, defaultValue, floor, percent, isGroup) { }

        public Slider(ButtonGroup group, string text, string tooltip, Action<float> onSliderAdjust, float minValue = 0f, float maxValue = 100f, float defaultValue = 50f, bool floor = false, bool percent = true, bool isGroup = false)
            : this(group.gameObject.transform, text, tooltip, onSliderAdjust, minValue, maxValue, defaultValue, floor, percent, isGroup) { }

        public Slider(CollapsibleButtonGroup group, string text, string tooltip, Action<float> onSliderAdjust, float minValue = 0f, float maxValue = 100f, float defaultValue = 50f, bool floor = false, bool percent = true, bool isGroup = false)
            : this(group.buttonGroup.gameObject.transform, text, tooltip, onSliderAdjust, minValue, maxValue, defaultValue, floor, percent, isGroup) { }

        public void SetText(string newText)
        {
            if (sliderText == null) return;
            sliderText.text = newText;
            try { sliderText._localizableString = ApiUtils.LocalizeString(newText); } catch { }
        }

        public void SetTooltip(string newTooltip)
        {
            var ls = ApiUtils.LocalizeString(newTooltip);
            foreach (var t in gameObject.GetComponents<ToolTip>())
                if (t != null) { t._localizableString = ls; t._alternateLocalizableString = ls; }
        }

        public void SetInteractable(bool val)
        {
            if (sliderSlider != null) sliderSlider.interactable = val;
        }

        public void SetValue(float newValue, bool invoke = false)
        {
            WritePercent(newValue);
            if (sliderSlider != null)
                sliderSlider.Set(newValue, invoke);
        }

        private void WritePercent(float val)
        {
            if (sliderPercentText == null) return;
            string s = (_floor ? Mathf.Floor(val).ToString(CultureInfo.InvariantCulture) : val.ToString("0.00", CultureInfo.InvariantCulture))
                     + (_percent ? "%" : string.Empty);
            sliderPercentText.text = s;
            try { sliderPercentText._localizableString = ApiUtils.LocalizeString(s); } catch { }
        }
    }
}
