using VRTool.ButtonApi.Patches;
using UnityEngine;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class EnumSetting : UiElement
    {
        protected EnumOptions _options;
        protected int _index;
        protected TextMeshProUGUIEx _valueText;

        protected override bool FitsLabelToRow => true;

        internal EnumSetting(Category category, EnumOptions options)
        {
            category?.PrepareForNextControl();
            Initialize(category?.GetPlacementTransform(), options);
        }

        internal EnumSetting(Transform parent, EnumOptions options)
            => Initialize(parent, options);

        internal int GetIndex() => _index;

        internal void SetIndex(int index, bool invoke = false)
        {
            if (_options?.Values == null || _options.Values.Length == 0)
                return;

            _index = ((index % _options.Values.Length) + _options.Values.Length) % _options.Values.Length;
            ApplyValueLabel();
            if (invoke)
                _options.OnValueChanged?.Invoke(_index);
        }

        private void Initialize(Transform parent, EnumOptions options)
        {
            if (!CloneTemplate(ApiUtils.GetMMEnum(), parent, "Enum"))
            {
                Logger.Error("[Enum] Could not clone NameplateVisibility.");
                return;
            }

            ActivateClone();
            SetChildActive("LeftItemContainer/SubElementIndicator", false);

            _text = _obj.transform.Find("LeftItemContainer/Title")?.GetComponent<TextMeshProUGUIEx>();
            _valueText = _obj.transform.Find("RightItemContainer/OptionSelectionBox/Text_MM_H3")?.GetComponent<TextMeshProUGUIEx>();
            _toolTips = _obj.GetComponents<ToolTip>();

            var left = _obj.transform.Find("RightItemContainer/ButtonLeft")?.gameObject;
            var right = _obj.transform.Find("RightItemContainer/ButtonRight")?.gameObject;
            BindSide(left, () => Step(-1));
            BindSide(right, () => Step(1));

            UpdateOptions(options);
        }

        private void BindSide(GameObject side, Action action)
        {
            if (side == null)
                return;

            var button = side.GetComponent<UnityEngine.UI.Button>()
                ?? side.GetComponentInChildren<UnityEngine.UI.Button>(true);
            BindClick(button, action);
            MenuTabClickPatch.Register(side, action);
        }

        private void Step(int delta)
        {
            if (IsDisabled) return; // greyed out (coexistence)
            if (_options?.Values == null || _options.Values.Length == 0)
                return;

            SetIndex(_index + delta, invoke: true);
        }

        internal void UpdateOptions(EnumOptions options)
        {
            _options = options ?? new EnumOptions();
            if (_options.Values == null || _options.Values.Length == 0)
                _options.Values = new[] { "None" };

            _index = Mathf.Clamp(_options.CurrentIndex, 0, _options.Values.Length - 1);
            ApplyLabel(_options.Label);
            ApplyTooltips(_options.Tooltip);
            ApplyValueLabel();
        }

        private void ApplyValueLabel()
        {
            if (_valueText == null || _options?.Values == null || _options.Values.Length == 0)
                return;

            string value = _options.Values[_index];
            _valueText.richText = true;
            _valueText._localizableString = ApiUtils.LocalizeString(value);
            _valueText.text = value;
        }
    }

    internal class EnumOptions
    {
        internal string Label = "Infinium Option";
        internal string Tooltip = "Infinium Tooltip";
        internal string[] Values = { "A", "B" };
        internal int CurrentIndex = 0;
        internal Action<int> OnValueChanged;
    }
}
