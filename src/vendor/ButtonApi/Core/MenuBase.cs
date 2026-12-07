using Il2Cpp;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VRC.UI.Controls;
using VRC.UI.Elements;

namespace VRTool.ButtonApi
{
    public abstract class MenuBase<TMenu> : UiElement where TMenu : MenuBase<TMenu>
    {
        private static readonly Stack<TMenu> BackStack = new(32);
        private static readonly Dictionary<IUIPage, TMenu> Pages = new(64);
        private static TMenu Current;
        private static TMenu Root;

        protected string _menuName;
        protected string _controlName;
        protected UIPage _menuPage;
        protected Action OnClose;
        protected Action OnShow;

        protected abstract MenuStateController Controller { get; }
        protected abstract Il2Cpp.UIPageFactory Factory { get; }
        protected abstract Il2Cpp.TransitionType TabTransition { get; }

        protected TMenu Self => (TMenu)this;
        protected static TMenu RootMenu => Root;

        protected bool BuildPage(GameObject template, string objectName, string controlName)
        {
            if (template == null)
            {
                Logger.Error($"[{GetType().Name}] Menu template was not found.");
                return false;
            }

            _menuName = objectName;
            _controlName = controlName;

            _obj = UnityEngine.Object.Instantiate(template, template.transform.parent);
            _obj.name = _menuName;
            _obj.SetActive(false);

            UiLayout.EnableCanvas(_obj);
            StripExistingPage();

            _menuPage = _obj.AddComponent<UIPage>();
            if (_menuPage == null)
            {
                Logger.Error($"[{GetType().Name}] Cloned menu has no UIPage.");
                return false;
            }

            _menuPage.enabled = true;
            _menuPage.prop_Boolean_0 = true; // fuck u vrchat
            _menuPage.field_Public_String_0 = _controlName;

            IUIPage ext = GetUIPageExt();
            UiPages.Register(Factory, _controlName, ext);
            if (ext == null)
                Logger.Error($"[{GetType().Name}] Failed to resolve IUIPage from the cloned page.");
            else
                Pages[ext] = Self;

            UiPages.AddToController(Controller, _menuPage);

            _placementTransform = UiLayout.FindScrollContent(_obj.transform);
            if (_placementTransform != null)
                ApiUtils.DestroyChildren(_placementTransform);

            _text = _obj.GetComponentInChildren<TextMeshProUGUIEx>(true);
            return true;
        }

        protected abstract void StripExistingPage();

        protected void MarkRoot() => Root = Self;

        internal void OpenRootMenu()
        {
            BackStack.Clear();
            Show(Self, isBack: false, fromTab: true);
        }

        /// <summary>
        /// Shows this page with an empty back stack.
        /// </summary>
        /// <remarks>
        /// For a page reached from somewhere the stack cannot name - the icon on VRChat's own
        /// selected-user header, which is a page none of ours ever holds. Pushing whatever happened
        /// to be current would stack a stale Infinium page behind every press and nothing would
        /// ever drain it, because this page's back button is wired to go back to the selected user
        /// rather than through the stack at all.
        /// </remarks>
        internal void OpenFresh()
        {
            BackStack.Clear();
            Show(Self, isBack: false, fromTab: false);
        }

        internal void SwitchToMenu(TMenu target, bool isBack)
        {
            if (target == null)
            {
                Logger.Warn($"[{GetType().Name}] SwitchToMenu called with a null target.");
                return;
            }

            if (target == Root)
                BackStack.Clear();

            if (!isBack && Current != null && Current != target)
                BackStack.Push(Current);

            Show(target, isBack, fromTab: false);
        }

        internal void GoBack()
        {
            if (BackStack.Count > 0)
            {
                SwitchToMenu(BackStack.Pop(), true);
                return;
            }

            if (Root != null)
                SwitchToMenu(Root, true);
        }

        private void Show(TMenu target, bool isBack, bool fromTab)
        {
            if (target?._obj == null)
            {
                Logger.Warn($"[{GetType().Name}] OpenMenu called with a null target.");
                return;
            }

            TMenu previous = Current;
            target._obj.SetActive(true);
            target.OnShow?.Invoke();

            UiPages.Open(
                Controller,
                target.GetUIPageExt(),
                target.GetControlName(),
                fromTab,
                isBack,
                TabTransition);

            CoroutineHelper.Start(FinishOpen(target, previous));
            Current = target;
        }

        protected virtual void OnShown(TMenu target) { }

        private IEnumerator FinishOpen(TMenu target, TMenu previous)
        {
            float t = Time.time + 0.05f;
            while (Time.time < t)
                yield return null;

            if (target?._obj == null)
                yield break;

            UiLayout.EnableCanvas(target._obj);
            OnShown(target);

            t = Time.time + 0.2f;
            while (Time.time < t)
                yield return null;

            foreach (var menu in Pages.Values)
            {
                if (menu == null || menu == target || menu._obj == null)
                    continue;

                menu._obj.SetActive(false);
                if (menu == previous)
                    menu.OnClose?.Invoke();
            }

            OnShown(target);
        }

        private static float _nextStrayCheck;
        private static int _strayStreak;

        /// <summary>
        /// Hides our pages when VRChat's controller has moved on to one of its own pages.
        /// </summary>
        /// <remarks>
        /// Our pages are switched on by us but switched off by the controller, and a path that
        /// closes the menu mid-open (the tab double-click opening the Main Menu) left one active
        /// behind every stock tab. Two checks in a row, so a page mid-transition is left alone.
        /// </remarks>
        internal static void HideStrayPages()
        {
            float now = Time.unscaledTime;
            if (now < _nextStrayCheck) return;
            _nextStrayCheck = now + 0.3f;
            try
            {
                var msc = Root?.Controller;
                var cur = msc?.prop_IUIPage_0;
                if (cur == null) { _strayStreak = 0; return; }
                foreach (var page in Pages.Keys)
                    if (page != null && page.Pointer == cur.Pointer) { _strayStreak = 0; return; }

                bool any = false;
                foreach (var menu in Pages.Values)
                    if (menu?._obj != null && menu._obj.activeSelf) { any = true; break; }
                if (!any) { _strayStreak = 0; return; }
                if (++_strayStreak < 2) return;

                _strayStreak = 0;
                foreach (var menu in Pages.Values)
                    if (menu?._obj != null && menu._obj.activeSelf) menu._obj.SetActive(false);
                Current = null;
                BackStack.Clear();
                Logger.Info($"[{typeof(TMenu).Name}] hid a page left open behind a VRChat page.");
            }
            catch (Exception ex) { Logger.Warn("[menu] stray page check failed: " + ex.Message); _nextStrayCheck = now + 5f; }
        }

        internal string GetMenuName() => _menuName;
        internal string GetControlName() => _controlName;
        internal UIPage GetPageComponent() => _menuPage;
        internal Transform GetTransform() => _obj.transform;
        internal IUIPage GetUIPageExt() => UiPages.Resolve(_menuPage);
    }
}
