// VRTool.Api — ported from VRTool ButtonAPI.Controls.Tab.
//
// Clones the Quick-Menu page tab (Page_Buttons_QM/HorizontalLayoutGroup/Page_Settings — the path
// still resolves on 1921, via GetQMTabButton). VRTool set MenuTab.field_Private_MenuStateController_0
// and field_Public_String_0 by hand; here it is bound through Infinium's 1921-correct
// VRTool.ButtonApi.UiTab.Bind (which sets _controlName, _sendAnalytics, the MenuStateController and
// the StyleElement selectable) and the click is routed through VRTool's single click patch.

using UnityEngine;
using UnityEngine.UI;
using ApiUtils = VRTool.ButtonApi.ApiUtils;
using MenuTab = VRC.UI.Elements.Controls.MenuTab;

namespace VRTool.Api
{
    public class Tab : GenericControl
    {
        public readonly MenuTab menuTab;
        public readonly Image tabIcon;
        public readonly GameObject badgeGameObject;
        public readonly TextMeshProUGUIEx badgeText;

        private readonly MenuPage _page;

        // The tab click is bound twice (MenuTab.onClick + the click patch) and a double-click fired two
        // root transitions, which left the native home page showing under ours. Collapse rapid re-fires.
        private float _lastOpen;
        private void OpenGuarded()
        {
            float now = Time.unscaledTime;
            if (now - _lastOpen < 0.5f) return;
            _lastOpen = now;
            _page.OpenMenu();
        }

        public Tab(MenuPage menu, string tooltip, Sprite icon = null, Transform parent = null)
        {
            _page = menu;

            var template = VRToolApi.menuTabBase;
            parent ??= template.transform.parent;

            gameObject = Object.Instantiate(template, parent);
            gameObject.name = menu.menuName + "Tab";

            string controlName = menu.ControlName;

            menuTab = VRTool.ButtonApi.UiTab.Bind(
                gameObject,
                controlName,
                ApiUtils.MSC_QM,
                OpenGuarded,
                controlName.Replace("QuickMenu", string.Empty));

            VRTool.ButtonApi.Patches.MenuTabClickPatch.Register(gameObject, OpenGuarded);

            VRTool.ButtonApi.UiTab.ApplyIcon(gameObject, icon);
            tabIcon = gameObject.transform.Find("Icon")?.GetComponent<Image>();

            VRTool.ButtonApi.UiTab.ApplyTooltips(gameObject.GetComponents<ToolTip>(), tooltip);

            badgeGameObject = gameObject.transform.Find("Badge")?.gameObject;
            badgeText = badgeGameObject?.GetComponentInChildren<TextMeshProUGUIEx>(true);
        }

        public void SetBadge(bool showing = true, string text = "")
        {
            if (badgeGameObject == null || badgeText == null) return;
            badgeGameObject.SetActive(showing);
            badgeText.text = text;
        }
    }
}
