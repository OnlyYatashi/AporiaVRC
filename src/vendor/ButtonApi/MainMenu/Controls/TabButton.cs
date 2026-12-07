using Il2Cpp;
using VRTool.ButtonApi.Patches;
using UnityEngine;
using MenuTab = VRC.UI.Elements.Controls.MenuTab;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class TabButton : UiElement
    {
        internal static TabButton Current;
        protected Menu Menu;
        protected MenuTab MenuTabComp;
        protected TabButtonOptions _options;

        internal TabButton(Menu menu, TabButtonOptions options)
        {
            Menu = menu;
            Initialize(options);
        }

        private void Initialize(TabButtonOptions options)
        {
            var template = ApiUtils.GetMMTabButton();
            _obj = UnityEngine.Object.Instantiate(template, template.transform.parent);
            _obj.name = $"{ApiUtils.Identifier}-Tab-Button-{ApiUtils.RandomNumbers()}";
            Current = this;

            // 1903: this "extra" component's obfuscated index shifted (51->58). Two types share
            // its member shape, so this is the best-guess match. If MM tab buttons misbehave,
            // try MonoBehaviourPublicBuVoStVoVoVoVoVoVoVoUnique here. (Miss => GetComponent null => no-op.)
            var extra = _obj.GetComponent<MonoBehaviourPublic58VoStVoVoVoVoVoVoVoUnique>();
            if (extra != null)
                UnityEngine.Object.DestroyImmediate(extra);

            MenuTabComp = UiTab.Bind(
                _obj,
                Menu.GetControlName(),
                ApiUtils.MSC_MM,
                () => Menu.OpenRootMenu(),
                Menu.GetControlName().Replace("MainMenu", string.Empty));

            MenuTabClickPatch.Register(_obj, OpenMenu);

            _toolTips = _obj.GetComponents<ToolTip>();
            UpdateOptions(options);
        }

        internal void OpenMenu() => Menu?.OpenRootMenu();

        internal bool IsClickable() => ApiUtils.MSC_MM?.field_Private_IUIPage_0 != Menu.GetUIPageExt();

        internal void SetIndex(int newPosition) => _obj.transform.SetSiblingIndex(newPosition);

        internal void UpdateOptions(TabButtonOptions options)
        {
            _options = options;
            UiTab.ApplyIcon(_obj, _options.Icon);
            UiTab.ApplyTooltips(_toolTips, _options.Tooltip);

            var text = _obj.transform.Find("Text_H4")?.GetComponent<TextMeshProUGUIEx>();
            if (text != null)
                text.text = _options.Name;
        }
    }

    internal class TabButtonOptions
    {
        internal Sprite Icon = null;
        internal string Name = "Infinium";
        internal string Tooltip = "Infinium";
    }
}
