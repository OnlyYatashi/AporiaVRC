using System;
using UnityEngine;
using Il2CppVRC.UI;
using VRC.UI;
using UnityEngine.UI;
using VRTool.ButtonApi.QuickMenu.Controls;

namespace VRTool.ButtonApi.QuickMenu
{
    internal class HeaderButton : UiElement
    {
        protected HeaderButtonOptions _options;
        protected ImageEx _image;
        protected UnityEngine.UI.Button _btn;

        internal HeaderButton(Menu menu, HeaderButtonOptions options)
            => Initialize(menu.GetGameObject().transform.Find("QMHeader_H1/RightItemContainer"), options);

        internal HeaderButton(Transform parent, HeaderButtonOptions options)
            => Initialize(parent, options);

        private void Initialize(Transform parent, HeaderButtonOptions options)
        {
            _obj = UnityEngine.Object.Instantiate(ApiUtils.GetQMHeaderButton(), parent, false);
            _obj.name = ApiUtils.Identifier + "-Header-Button-" + ApiUtils.RandomNumbers();
            _image = _obj.transform.Find("Icon").GetComponent<ImageEx>();
            _btn = _obj.GetComponent<UnityEngine.UI.Button>();
            _toolTips = _obj.GetComponents<ToolTip>();

            UpdateOptions(options);
        }

        internal void UpdateOptions(HeaderButtonOptions options)
        {
            _options = options;

            _btn.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            _btn.onClick.AddListener(new Action(() =>
            {
                _options.Action?.Invoke();
            }));

            // Registered with the click patch too, like every other cloned control (QuickMenu Button,
            // the Main Menu header button). The clone arrives wired to its donor header button's job on
            // VRCButtonHandle; binding onClick alone left that running as well ("one of ours with no
            // handler bound" in the log) - the same shape that once left QuickMenu.OnEnable throwing.
            VRTool.ButtonApi.Patches.MenuTabClickPatch.Register(_obj, () => _options?.Action?.Invoke());

            if (options.Icon == null)
                return;
            _image.overrideSprite = options.Icon;
            _image.sprite = options.Icon;

            foreach (var t in _toolTips)
            {

                //var ls = _options.Tooltip.Localize();
                var ls = ApiUtils.LocalizeString(_options.Tooltip);
                t._localizableString = ls;
                t._alternateLocalizableString = ls;
            }
        }
    }

    internal class HeaderButtonOptions
    {
        internal Sprite Icon;
        internal Action Action;
        internal string Tooltip = "Infinium Tooltip";
    }
}
