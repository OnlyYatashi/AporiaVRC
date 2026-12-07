using VRTool.ButtonApi.MainMenu.Controls;
using UnityEngine;

namespace VRTool.ButtonApi.MainMenu
{
    internal static class Create
    {
        internal static Menu Menu(string title, bool root = false) =>
            new(new MenuOptions { Title = title, IsMenuRoot = root });

        internal static TabButton TabButton(Menu menu, Sprite icon = null, string name = "Infinium", string tooltip = "Infinium") =>
            new(menu, new TabButtonOptions { Icon = icon, Name = name, Tooltip = tooltip });

        /// <summary>A wide button in the side panel's header, under the page title.</summary>
        internal static HeaderButton HeaderButton(Menu menu, string label, string tooltip, Sprite icon, Action click) =>
            new(menu, label, tooltip, icon, click);

        /// <summary>
        /// A plate of text in the side panel's header, above the header buttons. The provider is
        /// read again every time the page is shown, so a live line stays current.
        /// </summary>
        internal static HeaderInfo HeaderInfo(Menu menu, Func<string> text, Sprite icon = null) =>
            new(menu, text, icon);

        internal static SubMenu SubMenu(Menu menu, string name = "Infinium Tab", Sprite icon = null) =>
            new(menu, new SubMenuOptions { Name = name, Icon = icon });

        internal static Category Category(SubMenu submenu, string label) =>
            new(submenu, new CategoryOptions { LabelText = label });

        internal static Switch Switch(Category category, string label, string tooltip, bool state, Action<bool> onChange) =>
            new(category, new SwitchOptions
            {
                Label = label,
                Tooltip = tooltip,
                DefaultState = state,
                OnEnabledAction = () => onChange(true),
                OnDisabledAction = () => onChange(false)
            });

        internal static Slider Slider(Category category, string label, string tooltip, float current, float min, float max, Action<float> onChange,
            bool wholeNumbers = false, string suffix = null) =>
            new(category, new SliderOptions
            {
                Label = label,
                Tooltip = tooltip,
                CurrentValue = current,
                MinValue = min,
                MaxValue = max,
                WholeNumbers = wholeNumbers,
                Suffix = suffix,
                OnValueChanged = onChange
            });

        internal static EnumSetting Enum(Category category, string label, string tooltip, string[] values, int current, Action<int> onChange) =>
            new(category, new EnumOptions
            {
                Label = label,
                Tooltip = tooltip,
                Values = values,
                CurrentIndex = current,
                OnValueChanged = onChange
            });

        internal static Button Button(Category category, string label, string tooltip, Action click, Sprite icon = null, string actionLabel = null) =>
            new(category, new ButtonOptions
            {
                Label = label,
                ActionLabel = actionLabel,
                Tooltip = tooltip,
                OnClickAction = click,
                Icon = icon
            });

        /// <summary>
        /// One more round icon in the Main Menu's top row, beside VRChat's search, bell and gear.
        /// </summary>
        /// <remarks>
        /// Cloned from VRChat's own settings icon, so it lines up and themes itself. There is only
        /// ever a reason for one of these - it is the client's front door, not a place to put
        /// features - so callers should keep the instance rather than building it per page.
        /// </remarks>
        internal static HeaderIcon HeaderIcon(string tooltip, Sprite icon, Action click,
            Menu watch = null, string name = "Button_Infinium") =>
            new(new HeaderIconOptions
            {
                Name = name,
                Tooltip = tooltip,
                Icon = icon,
                OnClick = click,
                Watch = watch
            });

        // VRTool: Create.ColourRow(...) was dropped in the port — ColourRow depends on the skipped
        // Swatches/ColourWheel sprite-generator cluster. Re-add it only if that cluster is ported.
    }
}
