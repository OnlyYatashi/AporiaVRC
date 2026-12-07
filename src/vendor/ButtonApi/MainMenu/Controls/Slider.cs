using UnityEngine;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class Slider : UiElement
    {
        protected TextMeshProUGUI PercentageLabel;
        protected Il2Cpp.SnapSlider _slider;
        protected SliderOptions _options;

        protected override bool FitsLabelToRow => true;

        internal Slider(Category category, SliderOptions options)
        {
            if (category?.GetPlacementTransform() == null)
            {
                Logger.Error("[Slider] Category is not ready.");
                return;
            }

            category.PrepareForNextControl();
            Initialize(category.GetPlacementTransform(), options);
        }

        internal Slider(Transform parent, SliderOptions options)
            => Initialize(parent, options);

        /// <summary>Moves the handle without firing the change callback. See the QM slider.</summary>
        internal void SetValue(float value, bool invoke = false)
        {
            if (_slider == null) return;

            _slider.Set(value, invoke);
            ShowValue(value);
        }

        private void Initialize(Transform parent, SliderOptions options)
        {
            if (!CloneTemplate(ApiUtils.GetMMSlider(), parent, "Slider"))
            {
                Logger.Error("[Slider] Could not clone MasterVolume.");
                return;
            }

            ActivateClone();
            SetChildActive("RightItemContainer/Cell_MM_ToggleButton", false);
            SetChildActive("RightItemContainer/Cell_MM_ToggleSwitch", false);
            SetChildActive("RightItemContainer/Button", false);
            SetChildActive("RightItemContainer/InfiniteSymbol", false);
            SetChildActive("LeftItemContainer/SubElementIndicator", false);
            SetChildActive("RightItemContainer/Text_MM_H3", true);

            var percent = _obj.transform.Find("RightItemContainer/Text_MM_H3");
            if (percent != null)
            {
                percent.gameObject.SetActive(true);
                PercentageLabel = percent.GetComponent<TextMeshProUGUIEx>()
                    ?? percent.GetComponent<TextMeshProUGUI>();
            }

            _text = _obj.transform.Find("LeftItemContainer/Title")?.GetComponent<TextMeshProUGUIEx>();
            _toolTips = _obj.GetComponents<ToolTip>();

            _slider = _obj.transform.Find("RightItemContainer/Slider")?.GetComponent<SnapSliderExtendedCallbacks>();
            if (_slider == null)
            {
                Logger.Error("[Slider] SnapSlider was not found on RightItemContainer/Slider.");
                return;
            }

            _slider.onValueChanged = new UnityEngine.UI.Slider.SliderEvent();
            UpdateOptions(options);
        }

        internal void UpdateOptions(SliderOptions options)
        {
            _options = options ?? new SliderOptions();
            ApplyLabel(_options.Label);
            ApplyTooltips(_options.Tooltip);

            _slider.wholeNumbers = _options.WholeNumbers;
            _slider.minValue = _options.MinValue;
            _slider.maxValue = _options.MaxValue;
            _slider.Set(_options.CurrentValue, false);
            ShowValue(_options.CurrentValue);

            _slider.onValueChanged.RemoveAllListeners();
            _slider.onValueChanged.AddListener(new Action<float>(value =>
            {
                if (IsDisabled) return; // greyed out (coexistence)
                ShowValue(value);
                _options.OnValueChanged?.Invoke(value);
            }));
        }

        /// <summary>
        /// Writes the slider's value beside it - the value itself, not a percentage of the range.
        /// </summary>
        /// <remarks>
        /// It used to print how far along the track the handle sat, so a particle cap of 2,000 on a
        /// 100-100,000 range read "2%", which tells you nothing about what the limit actually is.
        /// </remarks>
        private void ShowValue(float value)
        {
            if (PercentageLabel == null || _options == null)
                return;

            string text = FormatValue(value, _options.WholeNumbers) + (_options.Suffix ?? string.Empty);
            PercentageLabel.text = text;
            if (PercentageLabel is TextMeshProUGUIEx ex)
                ex._localizableString = ApiUtils.LocalizeString(text);
        }

        /// <summary>Whole numbers with thousands separators; otherwise as many decimals as the size warrants.</summary>
        private static string FormatValue(float value, bool whole)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            float size = Mathf.Abs(value);

            if (whole || size >= 100f) return Mathf.RoundToInt(value).ToString("N0", culture);
            if (size >= 10f) return value.ToString("0.#", culture);
            return value.ToString("0.##", culture);
        }
    }

    internal class SliderOptions
    {
        internal string Label = "Infinium Slider";
        internal string Tooltip = "Infinium Tooltip";
        internal float MinValue = 0;
        internal float MaxValue = 10;
        internal float CurrentValue = 5;
        internal bool WholeNumbers = false;
        /// <summary>Printed after the value - "%" for a percentage slider, like Cre's "11.5%".</summary>
        internal string Suffix;
        internal Action<float> OnValueChanged;
    }
}
