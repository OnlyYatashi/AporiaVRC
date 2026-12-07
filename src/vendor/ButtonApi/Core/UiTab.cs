using VRC.UI.Core.Styles;
using UnityEngine;
using UnityEngine.UI;
using VRC.UI.Controls;
using MenuTab = VRC.UI.Elements.Controls.MenuTab;

namespace VRTool.ButtonApi
{
    internal static class UiTab
    {
        internal static MenuTab Bind(
            GameObject obj,
            string controlName,
            MenuStateController msc,
            Action onClick,
            string styleName)
        {
            if (obj == null)
                return null;

            var style = obj.GetComponent<StyleElement>();
            if (style != null && !string.IsNullOrEmpty(styleName))
                style.field_Public_String_0 = styleName;

            var tab = obj.GetComponent<MenuTab>();
            if (tab == null)
                return null;

            tab._sendAnalytics = false;
            tab._controlName = controlName;
            tab.field_Private_MenuStateController_0 = msc;
            tab.onClick.RemoveAllListeners();
            if (onClick != null)
                tab.onClick.AddListener(onClick);

            if (style != null)
                style.field_Private_Selectable_0 = tab;

            return tab;
        }

        internal static void ApplyIcon(GameObject obj, Sprite icon)
        {
            if (obj == null || icon == null)
                return;

            var img = obj.transform.Find("Icon")?.GetComponent<Image>();
            if (img == null)
                return;

            img.sprite = icon;
            img.overrideSprite = icon;
        }

        internal static void ApplyTooltips(ToolTip[] tooltips, string tooltip)
        {
            if (tooltips == null)
                return;

            var localized = ApiUtils.LocalizeString(tooltip);
            foreach (var component in tooltips)
            {
                component._localizableString = localized;
                component._alternateLocalizableString = localized;
            }
        }
    }
}
