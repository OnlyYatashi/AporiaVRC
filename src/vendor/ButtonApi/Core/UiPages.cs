using Il2Cpp;
using UnityEngine;
using VRC.UI.Controls;
using VRC.UI.Elements;

namespace VRTool.ButtonApi
{
    internal static class UiPages
    {
        internal static IUIPage Resolve(UIPage page)
        {
            if (page == null)
                return null;

            return page.TryCast<IUIPage>() ?? page.prop_IUIPage_0;
        }

        internal static void Register(Il2Cpp.UIPageFactory factory, string controlName, IUIPage page)
        {
            if (factory == null || page == null || string.IsNullOrEmpty(controlName))
                return;

            if (!factory.field_Private_Dictionary_2_String_IUIPage_0.ContainsKey(controlName))
                factory.field_Private_Dictionary_2_String_IUIPage_0.Add(controlName, page);

            if (!factory.field_Private_List_1_IUIPage_0.Contains(page))
                factory.field_Private_List_1_IUIPage_0.Add(page);
        }

        internal static void AddToController(MenuStateController msc, UIPage page)
        {
            if (msc == null || page == null)
                return;

            var list = msc.field_Public_Il2CppReferenceArray_1_UIPage_0?.ToList() ?? [];
            if (list.Contains(page))
                return;

            list.Add(page);
            msc.field_Public_Il2CppReferenceArray_1_UIPage_0 = list.ToArray();
        }

        /// <summary>
        /// The VRChat page an Infinium page was opened from, so its back button can return there.
        /// </summary>
        /// <remarks>
        /// VRChat's own pages are not ours to push on <see cref="MenuBase{TMenu}"/>'s stack - that
        /// stack holds our menu types only - and a page that came off a header button inside one of
        /// theirs has nothing behind it there. The controller knows what it is currently showing, so
        /// it is read at the moment we leave that page and handed straight back on the return.
        /// </remarks>
        private static IUIPage _returnTo;

        /// <summary>Remembers whatever the Quick Menu controller is showing right now.</summary>
        internal static void RememberCurrent()
        {
            // The != null rather than ?., because a controller handed back by Il2Cpp can be a
            // live wrapper whose managed reference is already gone - the overloaded operator is
            // the check that notices, the null-conditional operator is not.
            MenuStateController msc = ApiUtils.MSC_QM;
            IUIPage current = msc != null ? msc.prop_IUIPage_0 : null;
            if (current == null)
                return;

            // Never one of our own. The controller's current page is one of ours whenever our page
            // is what is showing - and the watch loop on VRChat's menu keeps calling in after that -
            // so remembering it would point the back button at the page it is already on, and the
            // page could not be left at all.
            GameObject go = null;
            try
            {
                object obj = current;
                if (obj is Component c && c != null)
                    go = c.gameObject;
            }
            catch { }

            if (go != null && go.name.StartsWith("Menu_" + ApiUtils.Identifier + "_", StringComparison.Ordinal))
                return;

            _returnTo = current;
        }

        /// <summary>Reopens the remembered page as a back transition. False when nothing was remembered.</summary>
        internal static bool ReturnToRemembered()
        {
            MenuStateController msc = ApiUtils.MSC_QM;
            if (_returnTo == null || msc == null)
                return false;

            Open(msc, _returnTo, null, fromTab: false, isBack: true, Il2Cpp.TransitionType.Left);
            return true;
        }

        internal static void Open(
            MenuStateController msc,
            IUIPage iPage,
            string controlName,
            bool fromTab,
            bool isBack,
            Il2Cpp.TransitionType tabTransition)
        {
            if (msc == null)
                return;

            Il2Cpp.TransitionType transition = fromTab
                ? tabTransition
                : (isBack ? Il2Cpp.TransitionType.Left : Il2Cpp.TransitionType.Right);

            try
            {
                if (iPage != null)
                {
                    msc.Method_Public_Void_IUIPage_UIContext_Boolean_TransitionType_0(
                        iPage, null, fromTab, transition);
                    msc.prop_IUIPage_0 = iPage;
                    msc.field_Private_IUIPage_0 = iPage;
                    return;
                }

                if (!string.IsNullOrEmpty(controlName))
                {
                    msc.Method_Public_Void_String_UIContext_Boolean_TransitionType_0(
                        controlName, null, fromTab, transition);
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"[UiPages] Failed to open '{controlName}': {ex.Message}");
            }
        }
    }
}
