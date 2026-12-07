using Il2Cpp;
using VRTool.ButtonApi.Patches;
using UnityEngine;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class NavigationTab : UiElement
    {
        internal static NavigationTab Current;
        protected Menu Menu;
        protected SubMenu SubMenu;
        protected NavigationTabOptions _options;
        protected GameObject _selected;

        protected Il2Cpp.MonoBehaviourPublicSt_ILo_nObGa_n_tToGaUnique _tabComponent;

        internal NavigationTab(Menu menu, SubMenu submenu, NavigationTabOptions options)
        {
            Menu = menu;
            SubMenu = submenu;
            Initialize(options);
        }

        private void Initialize(NavigationTabOptions options)
        {
            var parent = Menu?.GetNavigationLayout();
            if (!CloneTemplate(ApiUtils.GetMMNavigationTab(), parent, "Navigation-Tab"))
            {
                Logger.Error("[NavigationTab] Could not clone Cell_MM_Graphics.");
                return;
            }

            // VRTool: the donor cell (Cell_MM_Graphics) is INACTIVE until VRChat's own Settings page has
            // been opened in the session, and Instantiate copies that state - so every sidebar tab was
            // cloned invisible, no section ever selected, and the content title stayed "Graphics".
            _obj.SetActive(true);

            SetChildActive("Button_MM_Sidebar_Badge_New", false);
            SetChildActive("Count_BG", false);
            SetChildActive("Text_Subtitle", false);

            _selected = _obj.transform.Find("Background_SelectedState")?.gameObject;
            _selected?.SetActive(false);
            _text = _obj.transform.Find("Mask/Text_Name")?.GetComponent<TextMeshProUGUIEx>();
            _toolTips = _obj.GetComponents<ToolTip>();

            _tabComponent = _obj.GetComponent<Il2Cpp.MonoBehaviourPublicSt_ILo_nObGa_n_tToGaUnique>();
            if (_tabComponent)
            {
                _tabComponent._ID = options.Name;
                _tabComponent.prop_String_0 = options.Name;
                _tabComponent._targetObjectToEnable = SubMenu.GetGameObject();
            }

            foreach (var button in _obj.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                BindClick(button, Open);


            // Deliberately NOT Register(): VRChat's own tab click does the page switch and the
            // selected state, through the component retargeted above. Expect() only keeps the
            // "no handler bound" warning off a control that is behaving.
            MenuTabClickPatch.Expect(_obj);
            UpdateOptions(options);
            Menu.RegisterTab(this);
        }

        internal void Open()
        {
            Menu?.ShowSubMenu(SubMenu);
        }

        internal MonoBehaviourPublicSt_ILo_nObGa_n_tToGaUnique GetTabComponent()
        {
            return _tabComponent;
        }

        internal void SetSelected(bool selected)
        {
            if (selected)
                Current = this;
            else if (Current == this)
                Current = null;

            _selected?.SetActive(selected);
        }

        internal SubMenu GetSubMenu() => SubMenu;

        internal void UpdateOptions(NavigationTabOptions options)
        {
            _options = options ?? new NavigationTabOptions();
            ApplyLabel(_options.Name);

            var icon = ResolveIcon();
            if (icon != null)
                ApplySprite(icon, _options.Icon);
            else
                UiTab.ApplyIcon(_obj, _options.Icon);

            ApplyTooltips(_options.Name);
        }
    }

    internal class NavigationTabOptions
    {
        internal Sprite Icon = null;
        internal string Name = "Infinium Tab";
    }
}
