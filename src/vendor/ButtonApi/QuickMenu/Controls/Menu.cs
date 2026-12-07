using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
// VRTool: `using Object = UnityEngine.Object;` removed — it is now a global using (ButtonApi/GlobalUsings.cs).
using Il2Cpp;
using VRC.UI.Controls;
using VRC.UI.Pages.QM;

namespace VRTool.ButtonApi.QuickMenu.Controls
{
    public class Menu : MenuBase<Menu>
    {
        protected GameObject _backBtn;
        protected MenuOptions _menuOptions;

        /// <summary>
        /// Where the back button goes when it is not the shared stack - the selected-user page
        /// returns to VRChat's own selected-user menu, which no menu of ours can be pushed onto.
        /// </summary>
        private Action _backOverride;

        /// <summary>Sends this page's back button to somewhere the shared stack cannot reach.</summary>
        internal void SetBackOverride(Action action)
        {
            _backOverride = action;
            BindBackButton();
        }

        protected override MenuStateController Controller => ApiUtils.MSC_QM;
        protected override Il2Cpp.UIPageFactory Factory => ApiUtils.UIPageFactory_QM;
        protected override Il2Cpp.TransitionType TabTransition => Il2Cpp.TransitionType.Right;

        internal Menu(MenuOptions options)
        {
            Initialize(options);
        }

        private void Initialize(MenuOptions options)
        {
            int value = ApiUtils.RandomNumbers();
            if (!BuildPage(
                    ApiUtils.GetQMMenu(),
                    $"Menu_{ApiUtils.Identifier}_{value}",
                    $"QuickMenu{ApiUtils.Identifier}{value}".ToLower()))
            {
                return;
            }

            if (_placementTransform == null)
                Logger.Error("[QuickMenu] Scroll content VerticalLayoutGroup was not found on the cloned menu.");

            Transform header = UiLayout.FindHeader(_obj.transform);
            _backBtn = header?.Find("LeftItemContainer/Button_Back")?.gameObject;
            BindBackButton();

            ConfigureScrolling();
            UpdateOptions(options);
        }

        protected override void StripExistingPage()
        {
            // Strip the page component the object carries, by the stable base type UIPage. (The concrete
            // VRChat subclass — SettingsPage on 1919 — lost its deobf-map friendly name on 1921 and the map
            // even mislabeled it; UIPage is a real, stable name, and removing the base reference removes the
            // actual subclass component regardless of what the map calls it this build.)
            var page = _obj.GetComponent<VRC.UI.Elements.UIPage>();
            if (page != null)
                Object.DestroyImmediate(page);
        }

        protected override void OnShown(Menu target)
        {
            target.ConfigureScrolling();
            target.RefreshScrollbarVisibility();
        }

        internal void UpdateOptions(MenuOptions options)
        {
            if (options == null)
            {
                Logger.Error("[QuickMenu] UpdateOptions: options == null");
                return;
            }

            _menuOptions = options;
            OnShow = options.OnShow;
            OnClose = options.OnClose;
            ApplyLabel(options.Title);

            Transform header = UiLayout.FindHeader(_obj.transform);
            Transform exitButton = header?.Find("RightItemContainer/Button_QM_Exit");
            if (exitButton != null)
                Object.Destroy(exitButton.gameObject);

            Transform expandButton = header?.Find("RightItemContainer/Button_QM_Expand");
            expandButton?.gameObject.SetActive(options.IsExpandButtonShown);

            ConfigureScrolling();
            _backBtn?.SetActive(!options.IsMenuRoot);

            if (options.IsMenuRoot)
                MarkRoot();
        }

        internal void OnBackClicked()
        {
            if (_backOverride != null)
            {
                _backOverride();
                return;
            }

            GoBack();
        }

        internal void SetTitle(string title)
        {
            if (_menuOptions != null)
                _menuOptions.Title = title;

            ApplyLabel(title);
        }

        /// <summary>
        /// Centres the page title across the whole header, for a root page with no back button.
        /// </summary>
        /// <remarks>
        /// The title lives in LeftItemContainer, which is laid out from the left beside the back
        /// button - centring the text inside it only centres it in that container. So the container
        /// is stretched across the whole header, taken out of the header's own layout, and set to
        /// centre what it holds. The title stays where it is in the hierarchy: VRChat finds page
        /// titles by that path, and a title that was not there would be its problem and then ours.
        /// </remarks>
        internal void CentreTitle()
        {
            try
            {
                Transform header = UiLayout.FindHeader(_obj.transform);
                Transform left = header?.Find("LeftItemContainer");
                Transform title = left?.Find("Text_Title");
                if (title == null)
                {
                    Logger.Warn("[QuickMenu] CentreTitle: no Text_Title in the header.");
                    return;
                }

                var element = left.GetComponent<LayoutElement>() ?? left.gameObject.AddComponent<LayoutElement>();
                element.ignoreLayout = true;

                var rect = left.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                }

                var row = left.GetComponent<HorizontalLayoutGroup>();
                if (row != null)
                    row.childAlignment = TextAnchor.MiddleCenter;

                var text = title.GetComponent<TextMeshProUGUI>();
                if (text != null)
                    text.alignment = VRTool.ButtonApi.Compat.Align.Center;
            }
            catch (Exception ex) { Logger.Warn("[QuickMenu] CentreTitle failed: " + ex.Message); }
        }

        internal void SetOnShow(Action action) => OnShow = action;
        internal void SetOnClose(Action action) => OnClose = action;
        internal MenuOptions GetMenuOptions() => _menuOptions;

        private void BindBackButton()
        {
            _backBtn?.SetActive(true);

            VRCButtonHandle backButton = _backBtn?.GetComponent<VRCButtonHandle>();
            if (backButton != null)
            {
                backButton.interactable = true;
                backButton._disabled = false;
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(
                    DelegateSupport.ConvertDelegate<UnityAction>(OnBackClicked));
            }

            var trigger = _backBtn?.GetComponent<EventTrigger>();
            if (trigger)
                Object.Destroy(trigger);

            Graphic graphic = _backBtn?.GetComponentInChildren<Graphic>();
            if (graphic != null)
                graphic.raycastTarget = true;
        }

        private void ConfigureScrolling()
        {
            Transform scrollRectTrans = UiLayout.FindScrollRect(_obj.transform);
            if (scrollRectTrans == null)
                return;

            bool scrollable = _menuOptions == null || _menuOptions.IsMenuScrollable;
            Transform viewportTrans = scrollRectTrans.Find("Viewport");
            Transform contentTrans = viewportTrans?.Find("VerticalLayoutGroup")
                ?? UiLayout.FindScrollContent(_obj.transform);

            if (viewportTrans != null)
            {
                var mask = viewportTrans.GetComponent<VRCRectMask2D>()
                    ?? viewportTrans.gameObject.AddComponent<VRCRectMask2D>();
                mask.enabled = true;
                mask.m_ForceClip = true;
                mask._clippingEnabled = true;
                mask.prop_Boolean_0 = true;
            }

            if (contentTrans != null)
            {
                var layout = contentTrans.GetComponent<VerticalLayoutGroup>();
                if (layout != null)
                {
                    layout.childControlHeight = true;
                    layout.childForceExpandHeight = false;

                    // Centred, for the same reason Category centres its body: the page stack sets
                    // where a child sits, not how wide it is, so a button grid or a sub-page row
                    // narrower than the page was left-packed under the donor's alignment.
                    layout.childAlignment = TextAnchor.UpperCenter;
                }

                var fitter = contentTrans.GetComponent<ContentSizeFitter>()
                    ?? contentTrans.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            var scrollbarTrans = scrollRectTrans.Find("Scrollbar")
                ?? scrollRectTrans.Find("Scrollbar Vertical")
                ?? scrollRectTrans.GetComponentInChildren<Scrollbar>(true)?.transform;
            var scrollbar = scrollbarTrans?.GetComponent<Scrollbar>();
            var viewportRect = viewportTrans?.GetComponent<RectTransform>();
            var contentRect = contentTrans?.GetComponent<RectTransform>();

            var vrcScroll = scrollRectTrans.GetComponent<VRCScrollRect>();
            if (vrcScroll != null)
            {
                vrcScroll.enabled = scrollable;
                vrcScroll.horizontal = false;
                vrcScroll.vertical = scrollable;
                vrcScroll.movementType = ScrollRect.MovementType.Clamped;
                vrcScroll.field_Public_Boolean_0 = true;
                vrcScroll._autoClampScroll = true;
                vrcScroll._routeToParentWhenContentFits = true;
                if (viewportRect != null)
                    vrcScroll.viewport = viewportRect;
                if (contentRect != null)
                    vrcScroll.content = contentRect;
                if (scrollbar != null)
                {
                    vrcScroll.verticalScrollbar = scrollbar;
                    vrcScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                }
            }

            RefreshScrollbarVisibility();
        }

        private void RefreshScrollbarVisibility()
        {
            Transform scrollRectTrans = UiLayout.FindScrollRect(_obj.transform);
            if (scrollRectTrans == null)
                return;

            bool scrollable = _menuOptions == null || _menuOptions.IsMenuScrollable;
            var viewport = scrollRectTrans.Find("Viewport")?.GetComponent<RectTransform>();
            var content = UiLayout.FindScrollContent(_obj.transform)?.GetComponent<RectTransform>();
            var scrollbar = (scrollRectTrans.Find("Scrollbar")
                ?? scrollRectTrans.Find("Scrollbar Vertical")
                ?? scrollRectTrans.GetComponentInChildren<Scrollbar>(true)?.transform)?.gameObject;
            var vrcScroll = scrollRectTrans.GetComponent<VRCScrollRect>();

            if (content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);

            bool needed = false;
            if (scrollable && viewport != null && content != null)
                needed = content.rect.height > viewport.rect.height + 2f;

            scrollbar?.SetActive(needed);

            if (vrcScroll != null)
            {
                vrcScroll.vertical = needed;
                if (!needed)
                    vrcScroll.verticalNormalizedPosition = 1f;
            }
        }
    }

    public class MenuOptions
    {
        internal string Title = VRTool.ButtonApi.Compat.Common.BrandTitle;
        internal bool IsExpandButtonShown = false;
        internal bool IsMenuScrollable = true;
        internal bool IsMenuRoot = false;
        internal Action OnClose = null;
        internal Action OnShow = null;
    }
}
