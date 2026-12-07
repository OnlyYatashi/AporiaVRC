using System;
using System.Globalization;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VRTool.ButtonApi.QuickMenu
{
    internal class Slider : UiElement
    {
        protected TextMeshProUGUI PercentageLabel;
        protected Il2Cpp.SnapSlider _slider;
        protected SliderOptions _options;

        internal Slider(Category category, SliderOptions options)
        {
            if (category?.GetPlacementTransform() == null)
            {
                Logger.Error("Slider category is not ready.");
                return;
            }

            if (category.GetOptions().AutoAddSeparators && !category.GetIsEmpty())
                category.AddSeparator();
            Initialize(category.GetPlacementTransform(), options);
            if (category.GetIsEmpty())
                category.SetIsEmpty(false);
        }

        /// <summary>
        /// Moves the handle without firing the change callback.
        /// </summary>
        /// <remarks>
        /// For mirroring a value that was changed on the other menu. Invoking here would run the
        /// setter a second time and, worse, bounce straight back to the control that started it.
        /// </remarks>
        internal void SetValue(float value, bool invoke = false)
        {
            if (_slider == null) return;

            _slider.Set(value, invoke);

            if (_options != null)
                SetPercent(SliderText.ValueAndPercent(value, _options.MinValue, _options.MaxValue, _options.Digits, _options.Suffix));
        }

        /// <summary>Writes the value readout and pins it as the localizable string, so the localisation pass
        /// doesn't overwrite it with an empty/translated value (which left QM sliders looking blank).</summary>
        private void SetPercent(string text)
        {
            if (PercentageLabel == null) return;
            PercentageLabel.text = text;
            if (PercentageLabel is TextMeshProUGUIEx ex)
                ex._localizableString = ApiUtils.LocalizeString(text);
        }

        /// <summary>
        /// Makes the cloned VRChat slider row a bit shorter so a cluttered page fits more rows - used only
        /// where a page opts in (SliderOptions.Compact). Deliberately gentle: it only trims the row's
        /// LayoutElement height, it does NOT re-anchor the track/handle. The earlier version halved the
        /// height and moved the fill/background/handle anchors, which made rows overlap (reading as stray
        /// dividers) and pushed the value label out of view. The value+% still draws through the normal
        /// UpdateOptions path at any height.
        /// </summary>
        private void ApplyCompact()
        {
            try
            {
                var le = _obj.GetComponent<LayoutElement>() ?? _obj.AddComponent<LayoutElement>();
                float baseH = le.preferredHeight > 0f ? le.preferredHeight : 70f;
                le.preferredHeight = baseH * 0.82f;
                le.minHeight = le.preferredHeight;
            }
            catch (Exception ex) { Logger.Warn("[slider] compact layout: " + ex.Message); }
        }

        private void Initialize(Transform parent, SliderOptions options)
        {
            var template = ApiUtils.GetQMSlider();
            if (template == null || parent == null)
            {
                Logger.Error("GetQMSlider() cannot be null. Check the path.");
                return;
            }

            _obj = UnityEngine.Object.Instantiate(template, parent, false);
            _obj.name = ApiUtils.Identifier + "-Slider-" + ApiUtils.RandomNumbers();

            _text = _obj.transform.Find("LeftItemContainer/Title").GetComponent<TextMeshProUGUIEx>();
            _toolTips = _obj.GetComponents<ToolTip>();
            // Keep the value label (Text_MM_H3). The old code DESTROYED its TextMeshProUGUIEx and then
            // read it back - since Destroy is deferred the label worked for a single frame and then
            // vanished, so QM sliders showed no value. We keep the Ex and drive it through SetPercent,
            // which also sets its localizable string so the localisation pass can't blank our text.
            var pct = _obj.transform.Find("RightItemContainer/Text_MM_H3");
            if (pct != null) pct.gameObject.SetActive(true);
            PercentageLabel = pct?.GetComponent<TextMeshProUGUIEx>() ?? pct?.GetComponent<TextMeshProUGUI>();

            _slider = _obj.transform.Find("RightItemContainer/Slider").GetComponent<SnapSliderExtendedCallbacks>();
            _slider.wholeNumbers = false;
            _slider.onValueChanged = new UnityEngine.UI.Slider.SliderEvent();
            _slider.transform.parent.Find("Cell_MM_ToggleButton").gameObject.SetActive(false);

            if (options == null || options.Compact)
                ApplyCompact();

            UpdateOptions(options);
        }

        internal void UpdateOptions(SliderOptions options)
        {
            _options = options;

            // Label Text
            _text.richText = true;
            //_text._localizableString = _options.Label.Localize();
            _text._localizableString = ApiUtils.LocalizeString(_options.Label);
            _text.text = _options.Label;

            ApplyIcon(_options.Icon);

            // Slider Options
            _slider.minValue = options.MinValue;
            _slider.maxValue = options.MaxValue;

            // Snapping switched off, and the reason it matters is the ranges we use.
            //
            // This is VRChat's SnapSlider, which snaps to whole numbers. On a slider whose whole
            // range is smaller than one - a line width of 0.002 to 0.06, say - the only snap point
            // inside the range is zero, so the control had exactly one reachable position and read
            // as a broken toggle. On a range of a few units it is merely steppy.
            //
            // Set through the base Slider property because that is what the snapping is built on.
            _slider.wholeNumbers = false;

            _slider.Set(options.CurrentValue, false);

            // Shown as a share of the range rather than of the maximum. A slider from 0.5 to 6
            // sitting at its minimum was reading "8%", which is true of the maximum and useless
            // as a description of where the handle is.
            SetPercent(SliderText.ValueAndPercent(options.CurrentValue, options.MinValue, options.MaxValue, options.Digits, options.Suffix));
            _slider.onValueChanged.RemoveAllListeners();
            _slider.onValueChanged.AddListener(new Action<float>(value =>
            {
                SetPercent(SliderText.ValueAndPercent(value, options.MinValue, options.MaxValue, options.Digits, options.Suffix));
                options.OnValueChanged?.Invoke(value);
            }));

            // Tooltip
            foreach (var t in _toolTips)
            {

                //var ls = _options.Tooltip.Localize();
                var ls = ApiUtils.LocalizeString(_options.Tooltip);
                t._localizableString = ls;
                t._alternateLocalizableString = ls;
            }
        }
    }

    internal static class SliderText
    {
        /// <summary>Where the handle sits between the two ends, as a percentage.</summary>
        internal static string Percent(float value, float min, float max)
        {
            float span = max - min;
            float share = span <= 0.0001f ? 0f : (value - min) / span;

            return ((int)(UnityEngine.Mathf.Clamp01(share) * 100f)) + "%";
        }

        /// <summary>
        /// The value, with its unit, and the percent-along-the-track after it - "2.5x · 42%". When the
        /// unit is already a percent (suffix "%", so the value IS the percent) the share is dropped, so a
        /// 0-100 opacity reads "35%", not "35% · 35%".
        /// </summary>
        internal static string ValueAndPercent(float value, float min, float max, int digits, string suffix)
        {
            int d = digits >= 0 ? digits : AutoDigits(min, max);
            string num = value.ToString("F" + d, CultureInfo.InvariantCulture);
            bool suffixIsPercent = !string.IsNullOrEmpty(suffix) && suffix.Trim() == "%";
            if (!string.IsNullOrEmpty(suffix)) num += suffix;
            return suffixIsPercent ? num : num + " · " + Percent(value, min, max);
        }

        /// <summary>Decimals that read usefully for the range: tiny ranges need more, big ones none.</summary>
        internal static int AutoDigits(float min, float max)
        {
            float span = UnityEngine.Mathf.Abs(max - min);
            if (span <= 1f) return 3;
            if (span <= 10f) return 2;
            if (span <= 100f) return 1;
            return 0;
        }
    }

    internal class SliderOptions
    {
        internal string Label = "Infinium Slider";
        internal string Tooltip = "Infinium Tooltip";
        internal float MinValue = 0;
        internal float MaxValue = 10;
        internal float CurrentValue = 5;
        internal Action<float> OnValueChanged;

        /// <summary>Compact (shorter) row for cluttered pages. OFF by default - normal sliders everywhere
        /// unless a page opts in; the value + % shows either way.</summary>
        internal bool Compact = false;

        /// <summary>Decimals for the value readout; -1 = auto from the range (see SliderText.AutoDigits).</summary>
        internal int Digits = -1;

        /// <summary>Appended to the value, e.g. "x", "m", "px". Empty for none.</summary>
        internal string Suffix = "";

        /// <summary>Null means no icon, which switches the donor's off. See UiElement.ApplyIcon.</summary>
        internal Sprite Icon;
    }
}
