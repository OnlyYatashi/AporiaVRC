using VRTool.ButtonApi.QuickMenu.Controls;
using UnityEngine;

namespace VRTool.ButtonApi.QuickMenu
{
    internal class SubMenu : UiElement
    {
        internal readonly SubMenuOptions _options;
        internal readonly Menu _topMenu;
        internal readonly Container _container;
        internal Button _button;

        internal SubMenu(Menu topMenu, Container container, SubMenuOptions options)
        {
            if (topMenu == null)
                Logger.Error("[SubMenu] TopMenu cannot be null");

            if (options == null)
                Logger.Error("[SubMenu] Options cannot be null");

            if (container == null)
                Logger.Error("[SubMenu] Container cannot be null");

            _topMenu = topMenu;
            _options = options;
            _container = container;
            Initialize();
        }

        private void Initialize()
        {
            if (_container == null)
                return;

            _button = new(_container, new ButtonOptions
            {
                Label = _options.Label,
                Tooltip = _options.Tooltip,
                Icon = _options.Icon,
                OnClickAction = SwitchToMenu
            });
        }

        private void SwitchToMenu()
        {
            if (_options.NestedMenu == null)
            {
                Logger.Warn("[SubMenu] NestedMenu cannot be null");
                _options.NestedMenu = new Menu(new MenuOptions { Title = _options.Label });
            }

            _topMenu.SwitchToMenu(_options.NestedMenu, false);
        }
    }

    internal class SubMenuOptions
    {
        internal string Label = "Infinium Menu";
        internal string Tooltip = "Infinium Tooltip";
        internal Sprite Icon;
        internal Menu NestedMenu;
    }
}
