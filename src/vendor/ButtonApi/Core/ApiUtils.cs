using Il2Cpp;
using Il2CppVRC.Localization;
using System;
using UnityEngine;
using UnityEngine.UI;
using VRC.UI.Controls;
using VRC.UI.Elements;

namespace VRTool.ButtonApi
{
    internal static class ApiUtils
    {
        // Stable name used for GameObjects and UIPage keys. Config.Identifier is display-only.
        internal static string Identifier => Config.PermIdentifier;
        private static readonly System.Random rnd = new();

        private static MenuStateController _msc_qm;
        private static MenuStateController _msc_mm;
        private static Il2Cpp.UIPageFactory _uiPageFactory_qm;
        private static Il2Cpp.UIPageFactory _uiPageFactory_mm;

        private static VRC.UI.Elements.QuickMenu _quickMenu;
        private static float _qmMissUntil;
        private static GameObject _mainMenu;
        private static UIMenu _leftWingMenu;
        private static UIMenu _rightWingMenu;


        private static GameObject _mmTabButton;
        private static GameObject _mmMenu;
        private static GameObject _mmNavigationTab;
        private static GameObject _mmSubMenu;
        private static GameObject _mmCategory;
        private static GameObject _mmToggle;
        private static GameObject _mmSlider;
        private static GameObject _mmButton;
        private static GameObject _mmSeparator;
        private static GameObject _mmEnum;


        private static GameObject _qmTabButton;
        private static GameObject _qmMenu;
        private static GameObject _qmCategory;
        private static GameObject _qmSeparator;
        private static GameObject _qmNavbar;
        private static GameObject _qmSlider;
        private static GameObject _qmEnum;
        private static GameObject _qmToggle;
        private static GameObject _qmHeader;
        private static GameObject _qmContainer;
        private static GameObject _qmToggleButton;
        private static GameObject _qmSingleButton;
        private static GameObject _qmHalfButton;
        private static GameObject _qmLabel;
        private static GameObject _qmHeaderButton;
        private static GameObject _mmAvatarButton;
        private static GameObject _wingPage;
        private static GameObject _wingButton;

        private static Sprite _onSprite;
        private static Sprite _offSprite;

        internal static VRC.UI.Elements.QuickMenu QuickMenu
        {
            get
            {
                if (_quickMenu != null && _quickMenu.gameObject != null
                    && _quickMenu.gameObject.scene.IsValid())
                    return _quickMenu;

                _quickMenu = null;

                // A miss is re-scanned at most once a second: during a loading screen there is no Quick
                // Menu, and every feature that asks for it each frame re-ran this scene-wide search
                // (part of the loading-screen FPS drop, measured 2026-10-05).
                if (Time.unscaledTime < _qmMissUntil) return null;

                var found = Resources.FindObjectsOfTypeAll<VRC.UI.Elements.QuickMenu>();
                if (found == null || found.Length == 0)
                {
                    _qmMissUntil = Time.unscaledTime + 1f;
                    return null;
                }

                foreach (var candidate in found)
                {
                    if (candidate == null || candidate.gameObject == null)
                        continue;
                    if (!candidate.gameObject.scene.IsValid())
                        continue;
                    _quickMenu = candidate;
                    break;
                }

                if (_quickMenu == null) _qmMissUntil = Time.unscaledTime + 1f;
                return _quickMenu;
            }
        }

        internal static void InvalidateQuickMenu()
        {
            _quickMenu = null;
            _leftWingMenu = null;
            _rightWingMenu = null;
            _msc_qm = null;
        }

        internal static GameObject MainMenu
        {
            get
            {
                if (_mainMenu == null)
                    _mainMenu = Common.GetMainMenu();
                return _mainMenu;
            }
        }

        internal static UIMenu LeftWingMenu
        {
            get
            {
                if (_leftWingMenu == null)
                    _leftWingMenu = QuickMenu?.transform.Find("CanvasGroup/Container/Window/Wing_Left").GetComponent<UIMenu>();
                return _leftWingMenu;
            }
        }

        internal static UIMenu RightWingMenu
        {
            get
            {
                if (_rightWingMenu == null)
                    _rightWingMenu = QuickMenu?.transform.Find("CanvasGroup/Container/Window/Wing_Right").GetComponent<UIMenu>();
                return _rightWingMenu;
            }
        }
        
        public static MenuStateController MSC_QM =>
            _msc_qm ??= ApiUtils.QuickMenu?.prop_MenuStateController_0;

        public static MenuStateController MSC_MM =>
            _msc_mm ??= ApiUtils.MainMenu?.GetComponent<MenuStateController>();

        public static Il2Cpp.UIPageFactory UIPageFactory_QM =>
            _uiPageFactory_qm ??= MSC_QM
                ?.field_Private_IUIPageFactory_0
                ?.TryCast<Il2Cpp.UIPageFactory>();

        public static Il2Cpp.UIPageFactory UIPageFactory_MM =>
            _uiPageFactory_mm ??= MSC_MM
                ?.field_Private_IUIPageFactory_0
                ?.TryCast<Il2Cpp.UIPageFactory>();

        private const string MmParent = "Container/MMParent";
        private const string MmHeader = $"{MmParent}/HeaderOffset";
        private const string MmTabs = "Container/PageButtons/HorizontalLayoutGroup";
        private const string MmSidePanel = "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container";
        private const string MmNavLayout = $"{MmSidePanel}/ScrollRect_Navigation/Viewport/VerticalLayoutGroup";
        private const string MmContentLayout = $"{MmSidePanel}/ScrollRect_Content/Viewport/VerticalLayoutGroup";

        private static GameObject _mmHeaderRow;
        private static GameObject _mmHeaderButton;

        /// <summary>
        /// The row of round icons along the top of the Main Menu - search, bell, calendar and so on.
        /// </summary>
        /// <remarks>
        /// Not reachable through ResolveMM like everything else here: the header is a SIBLING of
        /// Menu_Settings(Clone) rather than part of it, hanging off MMParent directly. Looked up
        /// from the Main Menu root instead, with the same fall back to a search by name for when
        /// VRChat moves it.
        /// </remarks>
        internal static GameObject GetMMHeaderRow()
        {
            if (_mmHeaderRow != null) return _mmHeaderRow;

            Transform found = MainMenu?.transform
                .Find($"{MmParent}/Panel_MM_Header/Content/HeaderRight");

            found ??= FindInMainMenu("HeaderRight");

            _mmHeaderRow = found?.gameObject;
            return _mmHeaderRow;
        }

        /// <summary>
        /// One of VRChat's own header icons, to clone ours from.
        /// </summary>
        /// <remarks>
        /// Settings rather than any of its neighbours, because it is the one that is always there
        /// and never contextual: Notification carries a badge, Inventory and the wallet cell come
        /// and go with entitlements, and Safety is hidden outright on some builds.
        /// </remarks>
        internal static GameObject GetMMHeaderButton()
        {
            if (_mmHeaderButton != null) return _mmHeaderButton;

            Transform row = GetMMHeaderRow()?.transform;

            Transform found = row?.Find("Button_Settings")
                ?? row?.Find("Button_Help")
                ?? FindInMainMenu("Button_Settings");

            _mmHeaderButton = found?.gameObject;
            return _mmHeaderButton;
        }

        internal static GameObject GetMMTabButton()
        {
            if (_mmTabButton == null)
                _mmTabButton = MainMenu?.transform.Find($"{MmTabs}/Shop_Button_Tab")?.gameObject;
            return _mmTabButton;
        }

        internal static GameObject GetMMMenu()
        {
            if (_mmMenu == null)
                _mmMenu = MainMenu?.transform.Find($"{MmHeader}/Menu_Settings(Clone)")?.gameObject;
            return _mmMenu;
        }

        internal static Transform FindOnMMMenu(string relative)
        {
            return GetMMMenu()?.transform.Find(relative);
        }

        internal static GameObject GetMMNavigationTab()
        {
            return ResolveMM(ref _mmNavigationTab,
                new[] { $"{MmNavLayout}/Cell_MM_Graphics" },
                "Cell_MM_Graphics");
        }

        internal static GameObject GetMMSubMenu()
        {
            return ResolveMM(ref _mmSubMenu,
                new[] { $"{MmContentLayout}/AudioAndVoice" },
                "AudioAndVoice");
        }

        internal static GameObject GetMMCategory()
        {
            return ResolveMM(ref _mmCategory,
                new[] { $"{MmContentLayout}/AudioAndVoice/AudioVolume" },
                "AudioVolume");
        }

        private static GameObject _mmKeyRow;

        /// <summary>
        /// A native key-&gt;action row from Settings &gt; Controls ("Z   Prone"), the donor for the
        /// keybind list. Persistent (lives in Menu_Settings), so it can be resolved like the others.
        /// </summary>
        internal static GameObject GetMMKeyRow()
        {
            return ResolveMM(ref _mmKeyRow,
                new[] { $"{MmContentLayout}/Controls/ControlMenus/ControlDisplay/MM_Controls_Keyboard/ControlsSection/CenterControlsColumn/Z_Key_Binding" },
                "Z_Key_Binding");
        }

        /// <summary>The Main Menu's HeaderOffset — where VRChat's own modals live; our popups go here too.</summary>
        internal static Transform GetMMHeaderOffset() => MainMenu?.transform.Find(MmHeader);

        internal static GameObject GetMMToggle()
        {
            return ResolveMM(ref _mmToggle,
                new[] { $"{MmContentLayout}/AudioAndVoice/Microphone/Settings_Panel_1/VerticalLayoutGroup/Cell_MM_ToggleSetting" },
                "Cell_MM_ToggleSetting");
        }

        internal static GameObject GetMMSlider()
        {
            return ResolveMM(ref _mmSlider,
                new[]
                {
                    $"{MmContentLayout}/AudioAndVoice/AudioVolume/Settings_Panel_1/VerticalLayoutGroup/MasterVolume",
                    $"{MmContentLayout}/Controls/ControlMenus/ControlDisplay/MM_Controls_Keyboard/MouseKeyboardControlSettingsGroup/Settings_Panel_1/VerticalLayoutGroup/Cell_MM_SliderSetting"
                },
                "MasterVolume",
                "Cell_MM_SliderSetting");
        }

        internal static GameObject GetMMButton()
        {
            return ResolveMM(ref _mmButton,
                new[]
                {
                    $"{MmContentLayout}/UserInterface/GeneralUISettings/Settings_Panel_1/VerticalLayoutGroup/PreferredLanguage",
                    $"{MmContentLayout}/Debug/User Data/Settings_Panel_1/VerticalLayoutGroup/ResetAllUserData"
                },
                "PreferredLanguage");
        }

        internal static GameObject GetMMEnum()
        {
            return ResolveMM(ref _mmEnum,
                new[] { $"{MmContentLayout}/UserInterface/Nameplate/Settings_Panel_1/VerticalLayoutGroup/NameplateVisibility" },
                "NameplateVisibility");
        }

        internal static GameObject GetMMSeparator()
        {
            return ResolveMM(ref _mmSeparator,
                new[]
                {
                    $"{MmContentLayout}/AudioAndVoice/AudioVolume/Settings_Panel_1/VerticalLayoutGroup/Separator",
                    $"{MmContentLayout}/ShieldLevel/MM_Settings_Panel/VerticalLayoutGroup/Cell_MM_Separator"
                },
                "Cell_MM_Separator");
        }

        private const string QmWindow = "CanvasGroup/Container/Window";
        private const string QmParent = QmWindow + "/QMParent";
        private const string QmBody = QmParent + "/Body";

        internal static GameObject GetQMTabButton()
        {
            return Resolve(ref _qmTabButton, $"{QmWindow}/Page_Buttons_QM/HorizontalLayoutGroup/Page_Settings");
        }

        internal static GameObject GetQMMenu()
        {
            return Resolve(ref _qmMenu, $"{QmBody}/Menu_QM_GeneralSettings");
        }

        internal static GameObject GetQMCategory()
        {
            return Resolve(ref _qmCategory, $"{QmBody}/Menu_QM_GeneralSettings/Panel_QM_ScrollRect/Viewport/VerticalLayoutGroup/UIElements");
        }

        internal static GameObject GetQMSeparator()
        {
            if (_qmSeparator != null)
                return _qmSeparator;

            var category = GetQMCategory();
            _qmSeparator = category?.transform.Find("QM_Settings_Panel/VerticalLayoutGroup/Separator")?.gameObject
                ?? FindByName("Separator")?.gameObject;
            return _qmSeparator;
        }

        internal static GameObject GetQMNavbar()
        {
            if (_qmNavbar != null)
                return _qmNavbar;

            var category = GetQMCategory();
            _qmNavbar = category?.transform.Find("QM_Settings_Panel/VerticalLayoutGroup/NameplateVisibility")?.gameObject
                ?? FindByName("NameplateVisibility")?.gameObject;
            return _qmNavbar;
        }

        internal static GameObject GetQMSlider()
        {
            return Resolve(ref _qmSlider, $"{QmBody}/Menu_QM_AudioSettings/Panel_QM_ScrollRect/Viewport/VerticalLayoutGroup/AudioVolume/QM_Settings_Panel/VerticalLayoutGroup/Master");
        }

        internal static GameObject GetQMEnum()
        {
            return Resolve(ref _qmEnum, $"{QmBody}/Menu_QM_GeneralSettings/Panel_QM_ScrollRect/Viewport/VerticalLayoutGroup/UIElements/QM_Settings_Panel/VerticalLayoutGroup/NameplateVisibility");
        }

        internal static GameObject GetQMToggle()
        {
            return Resolve(ref _qmToggle, $"{QmBody}/Menu_QM_GeneralSettings/Panel_QM_ScrollRect/Viewport/VerticalLayoutGroup/UIElements/QM_Settings_Panel/VerticalLayoutGroup/ShowGroupBanner");
        }
        
        internal static GameObject GetQMHeader()
        {
            return Resolve(ref _qmHeader,
                $"{QmBody}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Header_H3",
                $"{QmBody}/Menu_Camera/ScrollRect/Viewport/VerticalLayoutGroup/Header_H3",
                $"{QmParent}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Header_H3",
                "Header_H3");
        }

        internal static GameObject GetQMContainer()
        {
            return Resolve(ref _qmContainer,
                $"{QmBody}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Buttons",
                $"{QmBody}/Menu_Camera/ScrollRect/Viewport/VerticalLayoutGroup/Buttons",
                $"{QmParent}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Buttons",
                $"{QmBody}/Menu_QM_Launchpad/ScrollRect/Viewport/VerticalLayoutGroup/Buttons_QuickLinks",
                $"{QmBody}/Menu_QM_Launchpad/Scrollrect/Viewport/VerticalLayoutGroup/Buttons_QuickLinks",
                "Buttons_QuickLinks",
                "Buttons");
        }

        // The square toggle tile (Icons/Icon_On, Icons/Icon_Off, TextLayoutParent). The dumped donor is
        // Button_HideDrone / Button_Mute, which live under the SELECTED-USER menu — real path (from the
        // 10-14 Lens dump) is Menu_SelectedUser_Local(Clone)/ScrollRect/Viewport/VerticalLayoutGroup/
        // Actions/Buttons_UserActions/... . Note the "(Clone)" suffix and the "Actions" level the old
        // path omitted, which is why it only ever hit the bare-name fallback. That menu is pooled, so it
        // is normally present (often inactive) once the QM exists; the bare-name search finds it inactive.
        internal static GameObject GetQMToggleButton()
        {
            return Resolve(ref _qmToggleButton,
                $"{QmBody}/Menu_SelectedUser_Local(Clone)/ScrollRect/Viewport/VerticalLayoutGroup/Actions/Buttons_UserActions/Button_Mute",
                $"{QmBody}/Menu_SelectedUser_Local(Clone)/ScrollRect/Viewport/VerticalLayoutGroup/Actions/Buttons_UserActions/Button_HideDrone",
                $"{QmParent}/Menu_SelectedUser_Local(Clone)/ScrollRect/Viewport/VerticalLayoutGroup/Actions/Buttons_UserActions/Button_Mute",
                $"{QmBody}/Menu_SelectedUser_Local/ScrollRect/Viewport/VerticalLayoutGroup/Actions/Buttons_UserActions/Button_Mute",
                "Button_Mute",
                "Button_HideDrone");
        }
        
        internal static GameObject GetQMSingleButton()
        {
            return Resolve(ref _qmSingleButton,
                $"{QmBody}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Buttons/Button_PhotoCamera",
                $"{QmBody}/Menu_Camera/ScrollRect/Viewport/VerticalLayoutGroup/Buttons/Button_PhotoCamera",
                $"{QmParent}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Buttons/Button_PhotoCamera",
                $"{QmBody}/Menu_QM_Launchpad/ScrollRect/Viewport/VerticalLayoutGroup/Buttons_QuickLinks/Button_Worlds",
                $"{QmBody}/Menu_QM_Launchpad/Scrollrect/Viewport/VerticalLayoutGroup/Buttons_QuickLinks/Button_Worlds",
                "Button_PhotoCamera",
                "Button_Worlds");
        }
        /// <summary>
        /// VRChat's own half button: the Live Now quick link, wide and short with its art on the
        /// left.
        /// </summary>
        /// <remarks>
        /// The path is the user's, read off the real thing. Half buttons used to be cloned from the
        /// square Photo Camera tile and re-laid out, which is why they looked wrong however the icon
        /// and label were moved: the plate was the wrong plate. The square tile stays as the
        /// fallback, so a missing Live Now button costs the look and not the control.
        /// </remarks>
        internal static GameObject GetQMHalfButton()
        {
            return Resolve(ref _qmHalfButton,
                $"{QmBody}/Menu_QM_Launchpad/ScrollRect/Viewport/VerticalLayoutGroup/Buttons_QuickLinks/Button_LiveNow",
                $"{QmBody}/Menu_QM_Launchpad/Scrollrect/Viewport/VerticalLayoutGroup/Buttons_QuickLinks/Button_LiveNow",
                $"{QmParent}/Menu_QM_Launchpad/ScrollRect/Viewport/VerticalLayoutGroup/Buttons_QuickLinks/Button_LiveNow",
                "Button_LiveNow",
                "Button_Live");
        }

        internal static Sprite GetOnSprite()
        {
            _onSprite = SpriteHelper.LoadSpriteFromAppdata("ToggleSwitchOn.png");
            return _onSprite;
        }

        internal static Sprite GetOffSprite()
        {
            _offSprite = SpriteHelper.LoadSpriteFromAppdata("ToggleSwitchOff.png");
            return _offSprite;
        }

        /// <summary>VRTool's ring-with-X brand mark (procedural; white, for tab tinting).</summary>
        internal static Sprite GetMark() => SpriteHelper.LoadMark();

        internal static GameObject GetQMLabel()
        {
            return Resolve(ref _qmLabel,
                $"{QmBody}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Header_H3/LeftItemContainer/Text_Title",
                $"{QmBody}/Menu_Camera/ScrollRect/Viewport/VerticalLayoutGroup/Header_H3/LeftItemContainer/Text_Title",
                $"{QmParent}/Menu_Camera/Scrollrect/Viewport/VerticalLayoutGroup/Header_H3/LeftItemContainer/Text_Title",
                "Text_Title");
        }
        
        internal static GameObject GetQMHeaderButton()
        {
            return Resolve(ref _qmHeaderButton,
                $"{QmBody}/Menu_Here/Header_H1/RightItemContainer/Button_QM_Expand",
                $"{QmBody}/Menu_Dashboard/Header_H1/RightItemContainer/Button_QM_Expand",
                $"{QmParent}/Menu_Here/QMHeader_H1/RightItemContainer/Button_QM_Expand",
                "Button_QM_Expand");
        }

        /// <summary>
        /// One row of the avatar page's side list, to clone entries of our own from.
        /// </summary>
        /// <remarks>
        /// Through ResolveMM like every other template here. This used to be a single hardcoded
        /// Find against a path from an older build - Menu_Avatars rather than
        /// Menu_MM_Avatars(Clone), Panel_SectionList rather than Panel_MM_DynamicSidePanel - with a
        /// trailing slash and no null check, so on this build it did not merely miss, it threw.
        /// Nothing called it, which is the only reason that went unnoticed.
        ///
        /// The live path goes first and the old one stays behind it: a template that moved once
        /// will move again, and a fallback costs nothing.
        /// </remarks>
        internal static GameObject GetMMAvatarButton()
        {
            return ResolveMM(ref _mmAvatarButton,
                new[]
                {
                    $"{MmHeader}/Menu_MM_Avatars(Clone)/Panel_MM_DynamicSidePanel/Side/Options"
                        + "/Viewport/VerticalLayoutGroup/Avatars Container/Cell_MM_SidebarListItem prefab(Clone)",
                    $"{MmHeader}/Menu_MM_Avatars(Clone)/Panel_MM_DynamicSidePanel/Side/Options"
                        + "/Viewport/VerticalLayoutGroup/Looks Container/Looks",
                    $"{MmParent}/Menu_Avatars/Menu_MM_DynamicSidePanel/Panel_SectionList"
                        + "/ScrollRect_Navigation/Viewport/VerticalLayoutGroup/VerticalLayoutGroup User"
                        + "/Cell_MM_SidebarListItem (Favorites)"
                },
                "Cell_MM_SidebarListItem prefab(Clone)", "Cell_MM_SidebarListItem (Favorites)");
        }

        internal static GameObject GetWingPage()
        {
            if (_wingPage == null)
                _wingPage = LeftWingMenu.transform.Find("Container/InnerContainer/Profile").gameObject;
            return _wingPage;
        }

        internal static GameObject GetWingButton()
        {
            if (_wingButton == null)
                _wingButton = LeftWingMenu.transform.Find("Container/InnerContainer/WingMenu/ScrollRect/Viewport/VerticalLayoutGroup/Button_Profile").gameObject;
            return _wingButton;
        }

        internal static MenuStateController GetWingController(bool left)
        {
            UIMenu menu = left ? LeftWingMenu : RightWingMenu;
            return menu?.field_Private_MenuStateController_0;
        }

        internal static Il2Cpp.UIPageFactory GetWingFactory(bool left)
        {
            return GetWingController(left)
                ?.field_Private_IUIPageFactory_0
                ?.TryCast<Il2Cpp.UIPageFactory>();
        }

        internal static Transform GetWingButtonList(bool left)
        {
            UIMenu menu = left ? LeftWingMenu : RightWingMenu;
            return menu?.transform.Find("Container/InnerContainer/WingMenu/ScrollRect/Viewport/VerticalLayoutGroup");
        }

        internal static GameObject GetWingPageTemplate(bool left)
        {
            UIMenu menu = left ? LeftWingMenu : RightWingMenu;
            Transform page = menu?.transform.Find("Container/InnerContainer/Profile");
            return page != null ? page.gameObject : GetWingPage();
        }

        internal static int RandomNumbers()
        {
            return rnd.Next(100000, 999999);
        }

        private static GameObject Resolve(ref GameObject cache, params string[] pathsOrNames)
        {
            if (cache != null)
                return cache;

            Transform found = null;
            foreach (var path in pathsOrNames)
            {
                if (string.IsNullOrEmpty(path))
                    continue;

                found = path.Contains('/') ? FindPath(path) : FindByName(path);
                if (found != null)
                    break;
            }

            cache = found?.gameObject;
            return cache;
        }

        private static GameObject ResolveMM(ref GameObject cache, string[] relativePaths, params string[] names)
        {
            if (cache != null)
                return cache;

            if (relativePaths != null)
            {
                foreach (var path in relativePaths)
                {
                    if (string.IsNullOrEmpty(path))
                        continue;

                    var found = FindOnMMMenu(path);
                    if (found == null)
                        continue;

                    cache = found.gameObject;
                    return cache;
                }
            }

            foreach (var name in names)
            {
                var found = FindInMainMenu(name);
                if (found == null)
                    continue;

                cache = found.gameObject;
                return cache;
            }

            return null;
        }

        private static Transform FindPath(string path)
        {
            return QuickMenu?.transform.Find(path);
        }

        private static Transform FindInMainMenu(string name)
        {
            var root = MainMenu;
            if (root == null || string.IsNullOrEmpty(name))
                return null;

            var all = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                if (t != null && t.name == name)
                    return t;
            }

            return null;
        }

        internal static Transform FindByName(string name)
        {
            if (QuickMenu == null || string.IsNullOrEmpty(name))
                return null;

            var all = QuickMenu.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                if (t != null && t.name == name)
                    return t;
            }

            return null;
        }

        internal static void DestroyChildren(Transform transform)
        {
            DestroyChildren(transform, null);
        }

        internal static void DestroyChildren(Transform transform, Func<Transform, bool> exclude)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (exclude == null || exclude(transform.GetChild(i)))
                    UnityEngine.Object.DestroyImmediate(transform.GetChild(i).gameObject);
            }
        }

        internal static LocalizableString LocalizeString(this string text)
        {
            return LocalizableStringExtensions.Localize(text);
        }
    }
}
