using VRTool.ButtonApi.QuickMenu.Controls;
using UnityEngine;

namespace VRTool.ButtonApi.QuickMenu
{
    internal static class Create
    {
        internal static Menu Menu(string title, bool root = false) =>
            new(new MenuOptions { Title = title, IsMenuRoot = root });

        internal static TabButton TabButton(Menu menu, Sprite icon = null, string tooltip = "Infinium") =>
            new(menu, new TabButtonOptions { Icon = icon, Tooltip = tooltip });

        internal static Container Container(Menu menu, string label = "", bool showLabel = false) =>
            new(menu, new ContainerOptions { Label = label, ShowLabel = showLabel });

        internal static Container Container(Transform parent, string label, bool showLabel = true) =>
            new(parent, new ContainerOptions { Label = label, ShowLabel = showLabel });

        internal static Category Category(Menu menu, string label) =>
            new(menu, new CategoryOptions { LabelText = label });

        internal static SubMenu NestedMenu(Menu parent, Container container, string label, string tooltip, Menu nested, Sprite icon = null) =>
            new(parent, container, new SubMenuOptions
            {
                Label = label,
                Tooltip = tooltip,
                NestedMenu = nested,
                Icon = icon
            });

        internal static Button Button(Container container, string label, string tooltip, Action click,
            Sprite icon = null, ButtonStyle style = ButtonStyle.Icon) =>
            new(container, new ButtonOptions
            {
                Label = label,
                Tooltip = tooltip,
                OnClickAction = click,
                Icon = icon,
                Style = style
            });

        /// <summary>A category built directly onto a transform, for menus we did not create.</summary>
        internal static Category Category(Transform parent, string label) =>
            new(parent, new CategoryOptions { LabelText = label });

        /// <summary>A category with an icon on its header (e.g. the Infinium logo on the selected-user page).</summary>
        internal static Category Category(Transform parent, string label, Sprite icon) =>
            new(parent, new CategoryOptions { LabelText = label, Icon = icon });

        internal static Button Toggle(Container container, string label, string tooltip, bool state, Action<bool> onChange) =>
            new(container, new ButtonOptions
            {
                Label = label,
                Tooltip = tooltip,
                DefaultState = state,
                Style = ButtonStyle.Toggle,
                OnEnabledAction = () => onChange(true),
                OnDisabledAction = () => onChange(false)
            });

        internal static Switch Switch(Category category, string label, string tooltip, bool state, Action<bool> onChange, Sprite icon = null) =>
            new(category, new SwitchOptions
            {
                Label = label,
                Tooltip = tooltip,
                DefaultState = state,
                OnEnabledAction = () => onChange(true),
                OnDisabledAction = () => onChange(false),
                Icon = icon
            });

        internal static Slider Slider(Category category, string label, string tooltip, float current, float min, float max, Action<float> onChange, Sprite icon = null, string suffix = null, bool compact = false) =>
            new(category, new SliderOptions
            {
                Label = label,
                Tooltip = tooltip,
                CurrentValue = current,
                MinValue = min,
                MaxValue = max,
                OnValueChanged = onChange,
                Icon = icon,
                Suffix = suffix ?? "",
                Compact = compact
            });

        internal static Enum Enum(Category category, string label, string tooltip, string[] values, int current, Action<int> onChange, Sprite icon = null) =>
            new(category, new EnumOptions
            {
                Label = label,
                Tooltip = tooltip,
                Values = values,
                CurrentIndex = current,
                OnValueChanged = onChange,
                Icon = icon
            });

        internal static HeaderButton HeaderButton(Menu menu, Sprite icon, string tooltip, Action click) =>
            new(menu, new HeaderButtonOptions
            {
                Icon = icon,
                Tooltip = tooltip,
                Action = click
            });
    }
}
