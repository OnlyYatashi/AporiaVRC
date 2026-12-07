// VRTool.Api — ported from VRTool ButtonAPI.Pages.MenuPage.
//
// VRTool built a UIPage by hand and (in the decompile) had its MenuStateController registration
// commented out — that plumbing changed on 1921. Instead of guessing the new UIPage/MSC members,
// this subclasses Infinium's ALREADY-1921-WORKING VRTool.ButtonApi.MenuBase<T>, whose BuildPage()
// clones Menu_QM_GeneralSettings, adds a UIPage, sets prop_Boolean_0 / field_Public_String_0, and
// registers it with the UIPageFactory (field_Private_Dictionary_2_String_IUIPage_0 /
// field_Private_List_1_IUIPage_0) and the controller page array
// (field_Public_Il2CppReferenceArray_1_UIPage_0). The page is opened via
// MenuStateController.Method_Public_Void_IUIPage/String_UIContext_Boolean_TransitionType_0.
//
// The public shape (ctor, menuContents, OpenMenu/CloseMenu/SetTitle) matches VRTool so VRTool
// code reads the same.

using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Il2CppInterop.Runtime;
using Il2Cpp;
using VRC.UI.Controls;
using Layout = VRTool.ButtonApi.UiLayout;

namespace VRTool.Api
{
    public class MenuPage : VRTool.ButtonApi.MenuBase<MenuPage>
    {
        protected override MenuStateController Controller => VRTool.ButtonApi.ApiUtils.MSC_QM;
        protected override Il2Cpp.UIPageFactory Factory => VRTool.ButtonApi.ApiUtils.UIPageFactory_QM;
        protected override Il2Cpp.TransitionType TabTransition => Il2Cpp.TransitionType.Right;

        protected override void StripExistingPage()
        {
            var page = _obj.GetComponent<UIPage>();
            if (page != null)
                Object.DestroyImmediate(page);
        }

        /// <summary>Where controls are parented (VRTool's <c>menuContents</c>).</summary>
        public Transform menuContents => _placementTransform;

        /// <summary>VRTool's <c>menuName</c> — the stable object name of this page.</summary>
        public string menuName => GetMenuName();

        public MenuPage(
            string menuName,
            string pageTitle,
            bool root = false,
            bool backButton = true,
            bool expandButton = false,
            Action expandButtonAction = null,
            string expandButtonTooltip = "",
            Sprite expandButtonSprite = null,
            bool preserveColor = false)
        {
            int value = VRTool.ButtonApi.ApiUtils.RandomNumbers();

            if (!BuildPage(
                    VRToolApi.menuPageBase,
                    $"Menu_{menuName}_{value}",
                    $"World{menuName}{value}".ToLower()))
            {
                return;
            }

            ApplyLabel(pageTitle);

            Transform header = Layout.FindHeader(_obj.transform);

            GameObject backBtn = header?.Find("LeftItemContainer/Button_Back")?.gameObject;
            backBtn?.SetActive(backButton);
            BindButton(backBtn, GoBack);

            GameObject expandBtn = header?.Find("RightItemContainer/Button_QM_Expand")?.gameObject;
            if (expandBtn != null)
            {
                expandBtn.SetActive(expandButton);
                if (expandButton)
                {
                    BindButton(expandBtn, expandButtonAction);
                    if (expandButtonSprite != null)
                    {
                        var img = expandBtn.GetComponentInChildren<UnityEngine.UI.Image>(true);
                        if (img != null)
                        {
                            img.sprite = expandButtonSprite;
                            img.overrideSprite = expandButtonSprite;
                            if (preserveColor) img.color = Color.white;
                        }
                    }
                    foreach (var tip in expandBtn.GetComponents<ToolTip>())
                        if (tip != null) tip._localizableString = VRTool.ButtonApi.ApiUtils.LocalizeString(expandButtonTooltip);
                }
            }

            ConfigureScrolling();

            if (root)
                MarkRoot();

            VRToolApi.AllCreatedPages.Add(this);
        }

        /// <summary>Opens this page as a root transition (same effect as VRTool's OpenMenu).</summary>
        public void OpenMenu() => OpenRootMenu();

        /// <summary>Opens this page on top of the current one (its back button returns there).</summary>
        public void OpenAsSubMenu() => SwitchToMenu(this, isBack: false);

        /// <summary>False when BuildPage failed (no page object) — callers should skip filling it.</summary>
        public bool Built => menuContents != null;

        /// <summary>Returns to the previous page (VRTool's CloseMenu).</summary>
        public void CloseMenu() => GoBack();

        public void SetTitle(string title) => ApplyLabel(title);

        /// <summary>The page's control name, so a Tab can open it.</summary>
        public string ControlName => GetControlName();

        private void ConfigureScrolling()
        {
            Transform scrollRectTrans = Layout.FindScrollRect(_obj.transform);
            if (scrollRectTrans == null) return;

            Transform viewportTrans = scrollRectTrans.Find("Viewport");
            Transform contentTrans = viewportTrans?.Find("VerticalLayoutGroup")
                ?? Layout.FindScrollContent(_obj.transform);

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
                    layout.childAlignment = TextAnchor.UpperCenter;
                }

                var fitter = contentTrans.GetComponent<ContentSizeFitter>()
                    ?? contentTrans.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            var vrcScroll = scrollRectTrans.GetComponent<VRCScrollRect>();
            if (vrcScroll != null)
            {
                vrcScroll.horizontal = false;
                vrcScroll.vertical = true;
                vrcScroll.movementType = ScrollRect.MovementType.Clamped;
                vrcScroll.field_Public_Boolean_0 = true;
                vrcScroll._autoClampScroll = true;

                var viewportRect = viewportTrans?.GetComponent<RectTransform>();
                var contentRect = contentTrans?.GetComponent<RectTransform>();
                if (viewportRect != null) vrcScroll.viewport = viewportRect;
                if (contentRect != null) vrcScroll.content = contentRect;

                var scrollbar = (scrollRectTrans.Find("Scrollbar")
                    ?? scrollRectTrans.Find("Scrollbar Vertical")
                    ?? scrollRectTrans.GetComponentInChildren<Scrollbar>(true)?.transform)?.GetComponent<Scrollbar>();
                if (scrollbar != null)
                {
                    vrcScroll.verticalScrollbar = scrollbar;
                    vrcScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                }
            }
        }

        private static void BindButton(GameObject obj, Action action)
        {
            if (obj == null || action == null) return;

            var vb = obj.GetComponent<VRCButtonHandle>();
            if (vb != null)
            {
                vb.interactable = true;
                vb._disabled = false;
                vb.onClick.RemoveAllListeners();
                vb.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(action));
            }

            var btn = obj.GetComponentInChildren<UnityEngine.UI.Button>(true);
            if (btn != null)
            {
                btn.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                btn.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(action));
            }

            VRTool.ButtonApi.Patches.MenuTabClickPatch.Register(obj, action);
        }
    }
}
