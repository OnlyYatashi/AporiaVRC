using Il2Cpp;
using Il2CppVRC.UI;
using VRTool.ButtonApi.Patches;
using UnityEngine;
using VRC.UI;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class Button : UiElement
    {
        protected ButtonOptions _options;
        protected UnityEngine.UI.Button _btn;
        protected VRCButtonHandle VrcBtn;
        protected ImageEx _image;
        protected TextMeshProUGUIEx _buttonText;

        protected override bool FitsLabelToRow => true;

        internal Button(Category category, ButtonOptions options)
        {
            category?.PrepareForNextControl();
            Initialize(category?.GetPlacementTransform(), options);
        }

        internal Button(Transform parent, ButtonOptions options)
            => Initialize(parent, options);

        internal void SetInteractable(bool interactable)
        {
            if (_btn != null)
                _btn.interactable = interactable;
            if (VrcBtn != null)
                VrcBtn.interactable = interactable;
        }

        private void Initialize(Transform parent, ButtonOptions options)
        {
            if (!CloneTemplate(ApiUtils.GetMMButton(), parent, "Button"))
            {
                Logger.Error("[Button] Could not clone PreferredLanguage.");
                return;
            }

            _obj.SetActive(true);
            SetChildActive("LeftItemContainer", true);
            SetChildActive("LeftItemContainer/Title", true);
            SetChildActive("LeftItemContainer/SubElementIndicator", false);
            SetChildActive("RightItemContainer", true);
            SetChildActive("RightItemContainer/Cell_MM_Button", true);

            var cell = _obj.transform.Find("RightItemContainer/Cell_MM_Button")?.gameObject ?? _obj;
            cell.SetActive(true);

            _btn = cell.GetComponent<UnityEngine.UI.Button>()
                ?? cell.GetComponentInChildren<UnityEngine.UI.Button>(true);
            VrcBtn = cell.GetComponent<VRCButtonHandle>()
                ?? cell.GetComponentInChildren<VRCButtonHandle>(true);
            _image = cell.transform.Find("Icon")?.GetComponent<ImageEx>()
                ?? ResolveIcon();
            _text = FindTitle(_obj.transform, cell.transform);
            _buttonText = cell.transform.Find("Text_MM_H3")?.GetComponent<TextMeshProUGUIEx>();
            _toolTips = _obj.GetComponents<ToolTip>();

            BindClick(_btn, () => { if (!IsDisabled) _options?.OnClickAction?.Invoke(); });
            MenuTabClickPatch.Register(cell, () => { if (!IsDisabled) _options?.OnClickAction?.Invoke(); });

            UpdateOptions(options);
        }

        internal void UpdateOptions(ButtonOptions options)
        {
            _options = options ?? new ButtonOptions();
            ApplyLabel(_options.Label);
            ApplyTooltips(_options.Tooltip);
            ApplySprite(_image, _options.Icon);

            if (_buttonText != null)
            {
                string action = string.IsNullOrEmpty(_options.ActionLabel) ? _options.Label : _options.ActionLabel;
                _buttonText.richText = true;
                _buttonText._localizableString = ApiUtils.LocalizeString(action);
                _buttonText.text = action;
            }

            if (_btn != null)
                _btn.interactable = _options.Interactable;
            if (VrcBtn != null)
                VrcBtn.interactable = _options.Interactable;
        }
    }

    internal class ButtonOptions
    {
        internal string Label = "Infinium Button";
        internal string ActionLabel = null;
        internal string Tooltip = "Infinium Tooltip";
        internal Action OnClickAction;
        internal Sprite Icon;
        internal bool Interactable = true;
    }
}
