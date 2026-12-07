using Il2Cpp;
using VRTool.ButtonApi.Patches;
using UnityEngine;
using MenuTab = VRC.UI.Elements.Controls.MenuTab;

namespace VRTool.ButtonApi.QuickMenu.Controls
{
    internal class TabButton : UiElement
    {
        internal static TabButton Current;
        protected GameObject BadgeObject;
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
            var template = ApiUtils.GetQMTabButton();
            _obj = UnityEngine.Object.Instantiate(template, template.transform.parent);
            _obj.name = $"Page_{ApiUtils.Identifier}_{ApiUtils.RandomNumbers()}";
            Current = this;

            BadgeObject = _obj.transform.Find("Badge")?.gameObject;

            var extra = _obj.GetComponent<MonoBehaviour1PublicVoVo5>();
            if (extra != null)
                UnityEngine.Object.DestroyImmediate(extra);

            MenuTabComp = UiTab.Bind(
                _obj,
                Menu.GetControlName(),
                ApiUtils.MSC_QM,
                // Through OpenMenu, not straight to the menu: that is where a double-click is seen.
                // The listener is how a tab click actually arrives (the click patch alone never saw
                // it), so going straight to OpenRootMenu here meant the double-click never fired.
                () => OpenMenu(),
                Menu.GetControlName().Replace("QuickMenu", string.Empty));

            MenuTabClickPatch.Register(_obj, OpenMenu);

            _toolTips = _obj.GetComponents<ToolTip>();
            UpdateOptions(options);
        }

        /// <summary>Called on a double-click of this tab (two presses within <see cref="DoubleClickWindow"/>).</summary>
        internal Action DoubleClick;
        private const float DoubleClickWindow = 0.4f;
        private float _lastPress = -10f;

        internal void OpenMenu()
        {
            Menu?.OpenRootMenu();

            // The same click can reach here twice (the tab's own listener and the click patch), so
            // presses closer than 50 ms are one press.
            float now = Time.unscaledTime;
            float since = now - _lastPress;
            if (since < 0.05f) return;
            if (since < DoubleClickWindow && DoubleClick != null)
            {
                _lastPress = -10f;
                try { DoubleClick(); } catch (Exception ex) { Logger.Warn("[tab] double-click action failed: " + ex.Message); }
                return;
            }
            _lastPress = now;
        }

        internal void SetIndex(int newPosition) => _obj.transform.SetSiblingIndex(newPosition);

        internal void UpdateOptions(TabButtonOptions options)
        {
            _options = options;
            UiTab.ApplyIcon(_obj, _options.Icon);
            UiTab.ApplyTooltips(_toolTips, _options.Tooltip);

            if (BadgeObject != null && _text != null)
            {
                BadgeObject.SetActive(_options.ShowBadge);
                _text.text = _options.BadgeText;
            }
        }
    }

    internal class TabButtonOptions
    {
        internal Sprite Icon = null;
        internal bool ForceIconToWhite = false;
        internal bool ShowBadge = false;
        internal string BadgeText = "Infinium";
        internal string Tooltip = "Infinium";
    }
}
