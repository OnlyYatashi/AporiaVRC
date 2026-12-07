using UnityEngine;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class SubMenu : UiElement
    {
        protected Menu Menu;
        protected SubMenuOptions _options;
        internal NavigationTab Tab;

        internal SubMenu(Menu menu, SubMenuOptions options)
        {
            Menu = menu;
            Initialize(options);
        }

        private void Initialize(SubMenuOptions options)
        {
            var parent = Menu?.GetContentLayout();
            if (!CloneTemplate(ApiUtils.GetMMSubMenu(), parent, "SubMenu"))
            {
                Logger.Error("[SubMenu] Could not clone AudioAndVoice.");
                return;
            }

            for (int i = _obj.transform.childCount - 1; i >= 0; i--)
            {
                var child = _obj.transform.GetChild(i);
                if (child != null)
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            Transform extra = parent?.Find("_ExtraSpace");
            if (extra == null && parent != null)
            {
                for (int i = 0; i < parent.childCount; i++)
                {
                    var child = parent.GetChild(i);
                    if (child != null && child.name.Contains("ExtraSpace"))
                    {
                        extra = child;
                        break;
                    }
                }
            }

            if (extra != null)
                _obj.transform.SetSiblingIndex(Mathf.Max(0, extra.GetSiblingIndex()));

            _placementTransform = _obj.transform;
            UpdateOptions(options);

            Tab = new NavigationTab(Menu, this, new NavigationTabOptions
            {
                Name = _options.Name,
                Icon = _options.Icon
            });
        }

        internal void UpdateOptions(SubMenuOptions options)
        {
            _options = options ?? new SubMenuOptions();
        }

        internal string GetName() => _options?.Name ?? string.Empty;
    }

    internal class SubMenuOptions
    {
        internal Sprite Icon = null;
        internal string Name = "Infinium Tab";
    }
}
