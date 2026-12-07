using Il2Cpp;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VRC.UI.Controls;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class Menu : MenuBase<Menu>
    {
        private readonly List<NavigationTab> _tabs = new();
        private SubMenu _currentSubMenu;
        protected MenuOptions _menuOptions;

        protected override MenuStateController Controller => ApiUtils.MSC_MM;
        protected override Il2Cpp.UIPageFactory Factory => ApiUtils.UIPageFactory_MM;
        protected override Il2Cpp.TransitionType TabTransition => Il2Cpp.TransitionType.Right;

        internal Menu(MenuOptions options)
        {
            Initialize(options);
        }

        private void Initialize(MenuOptions options)
        {
            int value = ApiUtils.RandomNumbers();
            if (!BuildPage(
                    ApiUtils.GetMMMenu(),
                    $"Menu_{ApiUtils.Identifier}_{value}",
                    $"MainMenu{ApiUtils.Identifier}{value}".ToLower()))
            {
                return;
            }

            UpdateOptions(options);
            _placementTransform = GetContentLayout();

            // The "Search for settings" field searches OUR rows (VRChat's search only knows its own).
            MmSearch.Register(this);
        }

        /// <summary>The tab currently shown (for search to come back to).</summary>
        internal SubMenu CurrentSubMenu => _currentSubMenu;

        internal Transform GetNavigationLayout()
        {
            return _obj?.transform.Find(
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container/ScrollRect_Navigation/Viewport/VerticalLayoutGroup");
        }

        internal Transform GetContentLayout()
        {
            return _obj?.transform.Find(
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container/ScrollRect_Content/Viewport/VerticalLayoutGroup");
        }

        internal void RegisterTab(NavigationTab tab)
        {
            if (tab == null || _tabs.Contains(tab))
                return;

            _tabs.Add(tab);
            if (_tabs.Count == 1)
            {
                ShowSubMenu(tab.GetSubMenu());
                return;
            }

            tab.SetSelected(false);
            tab.GetSubMenu()?.GetGameObject()?.SetActive(false);

            string MenuContainer =
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container";

            string LayoutGroupPath =
                $"{MenuContainer}/ScrollRect_Navigation/Viewport/VerticalLayoutGroup";

            var NavLayout = _obj?.transform.Find(LayoutGroupPath);
            if (NavLayout == null)
                return;

            // Type name changes between VRChat builds — find by characteristic prefix at runtime.
            UnityEngine.Component NavStateComp = null;
            foreach (var c in NavLayout.GetComponents<UnityEngine.Component>())
                if (c != null && c.GetType().Name.StartsWith("MonoBehaviourPublicIAsyncStateMachine", System.StringComparison.Ordinal))
                { NavStateComp = c; break; }
            if (NavStateComp == null)
                return;

            try
            {
                var arrField = NavStateComp.GetType().GetField(
                    "field_Public_Il2CppReferenceArray_1_MonoBehaviourPublicSt_ILo_nObGa_n_tToGaUnique_0",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (arrField == null) return;
                var arr = arrField.GetValue(NavStateComp) as Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<MonoBehaviourPublicSt_ILo_nObGa_n_tToGaUnique>;
                if (arr != null) _ = arr.Append<MonoBehaviourPublicSt_ILo_nObGa_n_tToGaUnique>(tab.GetTabComponent());
            }
            catch { }
        }

        internal void ShowSubMenu(SubMenu submenu)
        {
            if (submenu?.GetGameObject() == null)
                return;

            if (_currentSubMenu != null && _currentSubMenu != submenu)
                _currentSubMenu.GetGameObject()?.SetActive(false);

            GameObject shown = submenu.GetGameObject();
            var content = GetContentLayout();
            if (content != null)
            {
                for (int i = 0; i < content.childCount; i++)
                {
                    var child = content.GetChild(i);
                    if (child == null || child.name.Contains("ExtraSpace"))
                        continue;

                    child.gameObject.SetActive(child.gameObject == shown);
                }
            }

            shown.SetActive(true);
            _currentSubMenu = submenu;

            // VRTool: the content title is written by us, not left to VRChat's section controller
            // (whose obfuscated type may not resolve on this build) - otherwise it keeps the donor's.
            SetContentTitle(submenu.GetName());

            // Selected state on every tab, whether or not the state component below resolves.
            foreach (var tab in _tabs)
                tab.SetSelected(tab.GetSubMenu() == submenu);

            string MenuContainer =
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container";

            string LayoutGroupPath =
                $"{MenuContainer}/ScrollRect_Navigation/Viewport/VerticalLayoutGroup";

            var NavLayout = _obj?.transform.Find(LayoutGroupPath);
            if (NavLayout == null)
                return;

            UnityEngine.Component NavStateComp2 = null;
            foreach (var c in NavLayout.GetComponents<UnityEngine.Component>())
                if (c != null && c.GetType().Name.StartsWith("MonoBehaviourPublicIAsyncStateMachine", System.StringComparison.Ordinal))
                { NavStateComp2 = c; break; }
            if (NavStateComp2 != null)
            {
                foreach (var tab in _tabs)
                {
                    if (tab.GetSubMenu() != submenu) continue;
                    try
                    {
                        var fld = NavStateComp2.GetType().GetField(
                            "field_Private_MonoBehaviourPublicSt_ILo_nObGa_n_tToGaUnique_0",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        fld?.SetValue(NavStateComp2, tab.GetTabComponent());
                    }
                    catch { }
                }
            }

            if (content is RectTransform rect)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        }

        private TextMeshProUGUIEx _contentTitle;

        /// <summary>
        /// The content panel's title ("Graphics" on the donor). Found once by the donor's own text,
        /// because the path differs between builds; then rewritten on every section switch.
        /// </summary>
        private void SetContentTitle(string title)
        {
            try
            {
                if (_contentTitle == null)
                {
                    var side = _obj?.transform.Find("Menu_MM_DynamicSidePanel");
                    if (side == null) return;
                    foreach (var t in side.GetComponentsInChildren<TextMeshProUGUIEx>(true))
                    {
                        if (t == null) continue;
                        // Not inside the navigation list or the content list - only the panel's own header text.
                        var p = t.transform;
                        bool inList = false;
                        while (p != null && p != side) { if (p.name == "VerticalLayoutGroup" || p.name == "DynamicSidePanel_Header") { inList = true; break; } p = p.parent; }
                        if (inList) continue;
                        if (t.fontSize >= 30f) { _contentTitle = t; break; }
                    }
                }
                if (_contentTitle == null) return;
                _contentTitle.richText = true;
                _contentTitle.text = title;
                try { _contentTitle._localizableString = ApiUtils.LocalizeString(title); } catch { }
            }
            catch { }
        }

        /// <summary>What the sidebar looks like after a build - the one line that settles "no tabs".</summary>
        internal string DescribeNavigation()
        {
            try
            {
                var nav = GetNavigationLayout();
                if (nav == null) return "nav layout missing";
                int active = 0;
                for (int i = 0; i < nav.childCount; i++) if (nav.GetChild(i).gameObject.activeSelf) active++;
                var rect = nav.parent?.parent?.GetComponent<RectTransform>();
                return $"nav children={nav.childCount} active={active} tabs={_tabs.Count}"
                     + (rect != null ? $" navRect pos={rect.anchoredPosition} size={rect.sizeDelta}" : "");
            }
            catch (Exception ex) { return "describe failed: " + ex.Message; }
        }

        /// <summary>
        /// Everything about the sidebar that could make eight active tabs invisible, ours next to
        /// VRChat's own on the ORIGINAL Settings page: rect sizes down the chain, layout drivers,
        /// the first cell's rect and whether its graphics are on. Read after a frame, when layout ran.
        /// </summary>
        internal string DescribeNavigationDeep()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                void Chain(string tag, Transform t)
                {
                    sb.Append(tag).Append(": ");
                    for (Transform p = t; p != null && sb.Length < 1400; p = p.parent)
                    {
                        var r = p.GetComponent<RectTransform>();
                        sb.Append(p.name).Append(p.gameObject.activeSelf ? "" : "(OFF)");
                        if (r != null) sb.Append($"[{r.rect.width:0}x{r.rect.height:0} a={r.anchorMin}-{r.anchorMax} p={r.anchoredPosition}]");
                        var cs = p.GetComponent<ContentSizeFitter>(); if (cs != null) sb.Append("{fitter}");
                        var vl = p.GetComponent<VerticalLayoutGroup>(); if (vl != null) sb.Append(vl.enabled ? "{vlg}" : "{vlg OFF}");
                        var cv = p.GetComponent<Canvas>(); if (cv != null) sb.Append(cv.enabled ? "{canvas}" : "{canvas OFF}");
                        var cg = p.GetComponent<CanvasGroup>(); if (cg != null) sb.Append($"{{cg a={cg.alpha:0.00}}}");
                        sb.Append(" < ");
                        if (p.name.StartsWith("Menu_")) break;
                    }
                    sb.AppendLine();
                }

                var nav = GetNavigationLayout();
                if (nav != null && nav.childCount > 0)
                {
                    Transform cell = nav.GetChild(0);
                    Chain("OURS", cell);
                    int on = 0, total = 0;
                    foreach (var g in cell.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) { total++; if (g.isActiveAndEnabled) on++; }
                    sb.AppendLine($"OURS cell graphics on={on}/{total} layer={cell.gameObject.layer} scale={cell.localScale}");
                }

                var original = ApiUtils.GetMMMenu()?.transform.Find(
                    "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container/ScrollRect_Navigation/Viewport/VerticalLayoutGroup");
                if (original != null && original.childCount > 0)
                {
                    Transform cell = original.GetChild(0);
                    Chain("VRC ", cell);
                    int on = 0, total = 0;
                    foreach (var g in cell.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) { total++; if (g.isActiveAndEnabled) on++; }
                    sb.AppendLine($"VRC  cell graphics on={on}/{total} children={original.childCount} layer={cell.gameObject.layer} scale={cell.localScale}");
                }
                else sb.AppendLine("VRC  original nav list: " + (original == null ? "missing" : "empty"));

                return sb.ToString();
            }
            catch (Exception ex) { return "deep describe failed: " + ex.Message; }
        }

        private void StripViewportContent()
        {
            string MenuContainer = 
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container";

            string LayoutGroupPath =
                $"{MenuContainer}/ScrollRect_Content/Viewport/VerticalLayoutGroup";

            Transform LayoutGroup = _obj.transform.Find(LayoutGroupPath);
            if (LayoutGroup == null)
            {
                Logger.Warn("[MainMenu, Menu] StripViewportContent: Couldn't find VerticalLayoutGroup");
                return;
            }

            // keep the last child (ExtraSpace)
            for (int i = LayoutGroup.GetChildCount() - 2; i >= 0; i--)
            {
                var child = LayoutGroup.GetChild(i)?.gameObject;
                if (child != null)
                    UnityEngine.Object.DestroyImmediate(child);
            }
        }

        private void StripNavigationContent()
        {
            string MenuContainer =
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container";

            string LayoutGroupPath =
                $"{MenuContainer}/ScrollRect_Navigation/Viewport/VerticalLayoutGroup";

            Transform LayoutGroup = _obj.transform.Find(LayoutGroupPath);
            if (LayoutGroup == null)
            {
                Logger.Warn("[MainMenu, Menu] StripNavigationContent: Couldn't find VerticalLayoutGroup");
                return;
            }

            for (int i = LayoutGroup.GetChildCount() - 1; i >= 0; i--)
            {
                var child = LayoutGroup.GetChild(i)?.gameObject;
                if (child != null)
                    UnityEngine.Object.DestroyImmediate(child);
            }
        }

        private void FixTitleContent()
        {
            string MenuContainer =
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container";

            string HeaderPath =
                $"{MenuContainer}/DynamicSidePanel_Header";

            Transform Header = _obj.transform.Find(HeaderPath);
            if (Header == null)
            {
                Logger.Warn("[MainMenu, Menu] FixTitleContent: Couldn't find DynamicSidePanel_Header");
                return;
            }

            string NavigationPath =
                $"{MenuContainer}/ScrollRect_Navigation";

            Transform Navigation = _obj.transform.Find(NavigationPath);
            if (Navigation == null)
            {
                Logger.Warn("[MainMenu, Menu] FixTitleContent: Couldn't find ScrollRect_Navigation");
                return;
            }

            KeepHeaderTemplate(Header);

            for (int i = Header.GetChildCount() - 1; i >= 0; i--)
            {
                var child = Header.GetChild(i)?.gameObject;
                if (child == null)
                    continue;

                // The search button is kept. It was being destroyed along with the header's other
                // buttons, which is why search never worked on the Infinium page - not a broken
                // search, an absent one. It filters the side panel's own navigation list, which on
                // our page is our own submenus, so it has something real to search.
                if (child.name.Contains("SearchBtn"))
                    continue;

                if (!child.name.Contains("Button_"))
                    continue;

                UnityEngine.Object.DestroyImmediate(child);
            }

            CoroutineHelper.Start(ApplyTitleLayoutDelayed(Header, Navigation));
        }

        // ---------------------------------------------------------------- header buttons

        /// <summary>Where the header's first button sits, and how far apart they are.</summary>
        private Vector2 _headerSlot = new Vector2(0f, -110f);
        private float _headerStep = -90f;

        /// <summary>VRChat's Link Discord button, kept switched off as the pattern for ours.</summary>
        internal GameObject HeaderButtonTemplate { get; private set; }

        /// <summary>Names every header button of ours, so the header can count them.</summary>
        internal const string HeaderButtonKind = "HeaderButton";

        /// <summary>Names the build card, which is counted differently: it is taller than a button.</summary>
        internal const string HeaderInfoKind = "HeaderInfo";

        /// <summary>How tall the build card is, and the gap under it. Two lines (VRToolX: build + build time).</summary>
        internal const float HeaderInfoHeight = 64f;
        private const float HeaderInfoGap = 10f;

        /// <summary>
        /// Keeps one of the header's own buttons, switched off, to clone ours from.
        /// </summary>
        /// <remarks>
        /// The donor's header carries Switch Account, Exit VRChat and Link Discord under its title,
        /// and they were all destroyed. Link Discord is the one kept: its own click is the harmless
        /// one if it ever got past the rebinding, where Exit's quits the game. The slot the first
        /// button sits in, and the gap between them, are read off Switch Account and Exit before
        /// they go, so our buttons land where VRChat's own would.
        /// </remarks>
        private void KeepHeaderTemplate(Transform header)
        {
            var first = header.Find("Button_Logout")?.GetComponent<RectTransform>();
            var second = header.Find("Button_Exit")?.GetComponent<RectTransform>();
            if (first != null)
            {
                _headerSlot = first.anchoredPosition;
                if (second != null)
                    _headerStep = second.anchoredPosition.y - first.anchoredPosition.y;
            }

            Transform template = header.Find("Button_LinkDiscordAccount")
                ?? header.Find("Button_LinkAccount")
                ?? header.Find("Button_Logout");
            if (template == null)
            {
                Logger.Warn("[MainMenu, Menu] No header button to use as a template.");
                return;
            }

            // Renamed so the sweep below, which takes everything called Button_, leaves it.
            template.name = $"{ApiUtils.Identifier}-HeaderTemplate";
            template.gameObject.SetActive(false);
            HeaderButtonTemplate = template.gameObject;
        }

        /// <summary>Seats a new header button under the title, below the build card if there is one.</summary>
        internal void PlaceHeaderButton(GameObject button) => LayoutHeader();

        /// <summary>Seats the build card directly under the title, above the buttons.</summary>
        internal void PlaceHeaderInfo(GameObject info) => LayoutHeader();

        /// <summary>
        /// Stacks everything we put in the header: the build card first, then the buttons.
        /// </summary>
        /// <remarks>
        /// Everything is placed together rather than each control seating itself as it is built.
        /// Order of construction is not order on screen - the card is created after the Restart
        /// button but belongs above it - and a control that only ever positioned itself left the
        /// ones already there where they were, overlapping.
        /// </remarks>
        private void LayoutHeader()
        {
            Transform header = GetHeader();
            if (header == null)
                return;

            float y = _headerSlot.y;

            Transform card = FindHeaderInfo(header);
            var cardRect = card != null ? card.GetComponent<RectTransform>() : null;
            if (cardRect != null)
            {
                cardRect.anchoredPosition = new Vector2(_headerSlot.x, y);
                y -= cardRect.sizeDelta.y + HeaderInfoGap;
            }

            int index = 0;
            string prefix = $"{ApiUtils.Identifier}-{HeaderButtonKind}";

            for (int i = 0; i < header.childCount; i++)
            {
                Transform child = header.GetChild(i);
                if (child == null || !child.gameObject.activeSelf) continue;
                if (!child.name.StartsWith(prefix, StringComparison.Ordinal)) continue;

                var rect = child.GetComponent<RectTransform>();
                if (rect == null) continue;

                rect.anchoredPosition = new Vector2(_headerSlot.x, y + _headerStep * index);
                index++;
            }

            var navigation = _obj?.transform.Find(
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container/ScrollRect_Navigation");
            ApplyTitleRects(header, navigation);
        }

        /// <summary>The build card, if one was built. Named with a random suffix, so matched by prefix.</summary>
        private static Transform FindHeaderInfo(Transform header)
        {
            string prefix = $"{ApiUtils.Identifier}-{HeaderInfoKind}";

            for (int i = 0; i < header.childCount; i++)
            {
                Transform child = header.GetChild(i);
                if (child != null && child.gameObject.activeSelf
                    && child.name.StartsWith(prefix, StringComparison.Ordinal))
                    return child;
            }

            return null;
        }

        internal Transform GetHeader() => _obj?.transform.Find(
            "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container/DynamicSidePanel_Header");

        private static int CountHeaderButtons(Transform header)
        {
            int count = 0;
            string prefix = $"{ApiUtils.Identifier}-{HeaderButtonKind}";

            for (int i = 0; i < header.childCount; i++)
            {
                Transform child = header.GetChild(i);
                if (child != null && child.gameObject.activeSelf && child.name.StartsWith(prefix, StringComparison.Ordinal))
                    count++;
            }

            return count;
        }

        protected override void OnShown(Menu target)
        {
            string MenuContainer =
                "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container";

            Transform header = target._obj?.transform.Find($"{MenuContainer}/DynamicSidePanel_Header");
            Transform navigation = target._obj?.transform.Find($"{MenuContainer}/ScrollRect_Navigation");
            if (header == null || navigation == null)
                return;

            CoroutineHelper.Start(ApplyTitleLayoutDelayed(header, navigation));
        }

        private IEnumerator ApplyTitleLayoutDelayed(Transform header, Transform navigation)
        {
            yield return null;
            yield return null;

            // The status line ages, so it is rewritten every time the page is shown rather than
            // being whatever it said when the menu was built.
            HeaderInfo.RefreshAll();
            ApplyTitleRects(header, navigation);

            float t = Time.time + 0.25f;
            while (Time.time < t)
                yield return null;

            ApplyTitleRects(header, navigation);

        }
        private float _tickAt;

        /// <summary>
        /// Polled from the mod's OnUpdate while the page is up: VRChat's style pass switches the
        /// build card's plate graphics back on at times no show-hook sees, so they are kept off
        /// for as long as the page is visible. Four times a second, writes only when needed.
        /// (The title's style is held by TextLock's setter patch, not from here.)
        /// </summary>
        internal void Tick()
        {
            if (Time.unscaledTime < _tickAt) return;
            _tickAt = Time.unscaledTime + 0.25f;
            try
            {
                if (_obj == null || !_obj.activeInHierarchy) return;
                HeaderInfo.KeepFloating();
            }
            catch { }
        }

        /// <summary>
        /// Sizes the header to the title and however many buttons are under it, and moves the
        /// navigation list down to start below it.
        /// </summary>
        /// <remarks>
        /// X is +16, VRChat's own value on its Settings page: an inset of 16 on each side. It was
        /// -16, which slid the whole header 32 to the left and left the logo visibly off centre.
        /// </remarks>
        private static void ApplyTitleRects(Transform header, Transform navigation)
        {
            if (header == null || navigation == null)
                return;

            var headerRect = header.GetComponent<RectTransform>();
            if (headerRect == null)
            {
                Logger.Warn("[MainMenu, Menu] FixTitleContent: Couldn't find HeaderRect RectTransform Component");
                return;
            }

            // VRChat's own: the title takes 110, each button 90, and the separator sits at the
            // bottom. The build card is taller than a button, so it is measured instead of counted.
            // With nothing under the title it stays at the 120 this page has always used.
            int buttons = CountHeaderButtons(header);
            var cardRect = FindHeaderInfo(header)?.GetComponent<RectTransform>();
            float card = cardRect != null ? cardRect.sizeDelta.y + HeaderInfoGap : 0f;

            float height = buttons == 0 && card <= 0f ? 120f : 110f + card + 90f * buttons;

            headerRect.anchoredPosition = new Vector2(16, 0);
            headerRect.sizeDelta = new Vector2(-32, height);

            var navigationRect = navigation.GetComponent<RectTransform>();
            if (navigationRect == null)
            {
                Logger.Warn("[MainMenu, Menu] FixTitleContent: Couldn't find NavigationRect RectTransform Component");
                return;
            }

            navigationRect.anchoredPosition = new Vector2(0, -height);
            navigationRect.sizeDelta = new Vector2(0, -height);
        }

        protected override void StripExistingPage()
        {
            UIPage oldPage = _obj.GetComponent<UIPage>();
            if (oldPage != null)
                UnityEngine.Object.DestroyImmediate(oldPage);

            // remove all sidebar tabs
            StripNavigationContent();

            // remove all viewport dropdowns
            StripViewportContent();

            // fix header section
            FixTitleContent();
        }

        internal void UpdateOptions(MenuOptions options)
        {
            if (options == null)
            {
                Logger.Error("[MainMenu] UpdateOptions: options == null");
                return;
            }

            _menuOptions = options;
            OnShow = options.OnShow;
            OnClose = options.OnClose;
            ApplyLabel(options.Title);

            // VRTool: the donor title is styled ALL CAPS and not bold ("SETTINGS"); VRToolX's reads
            // "VRTool X" in bold. VRChat's style pass rewrites the style whenever it likes, so it is
            // HELD through a setter patch rather than re-applied from a tick (which flickered).
            // Auto-sizing off too: it was clamping every size change back to fontSizeMax.
            try
            {
                if (_text != null)
                {
                    _text.enableAutoSizing = false;
                    VRTool.Features.TextLock.Hold(_text, Il2CppTMPro.FontStyles.Bold);
                }
            }
            catch { }

            if (options.IsMenuRoot)
                MarkRoot();
        }
    }

    public class MenuOptions
    {
        internal string Title = VRTool.ButtonApi.Compat.Common.BrandTitle;
        internal bool IsMenuRoot = false;
        internal Action OnClose = null;
        internal Action OnShow = null;
    }
}
