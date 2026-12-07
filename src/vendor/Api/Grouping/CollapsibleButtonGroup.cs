// VRTool.Api — ported from VRTool ButtonAPI.Controls.Grouping.CollapsibleButtonGroup.
//
// VRTool cloned QM_Foldout_UI_Elements and drove a QMFoldout component. On 1921 QMFoldout is
// gone; the collapsible section is the GeneralSettings "UIElements" category (GetQMCategory), whose
// QM_Foldout child carries a FoldoutToggle and a Label, with the body at
// QM_Settings_Panel/VerticalLayoutGroup — exactly what Infinium's QuickMenu/Controls/Category.cs
// uses on this build. The chevron header + collapse are VRChat's own; we only relabel it, clear its
// prefs key, and hand its body to a ButtonGroup so controls parent into the section.

using UnityEngine;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class CollapsibleButtonGroup
    {
        public readonly ButtonGroup buttonGroup;
        public readonly GameObject headerGameObject;
        public bool IsOpen;

        public CollapsibleButtonGroup(Transform parent, string text, string tooltip = "deprecated", bool openByDefault = false)
        {
            var template = VRToolApi.categoryBase;
            if (template == null || parent == null)
            {
                Logger.Error("[VRTool] categoryBase (GetQMCategory) was null — can't build a collapsible group.");
                return;
            }

            var obj = Object.Instantiate(template, parent, false);
            int num = ApiUtils.RandomNumbers();
            obj.name = "WorldCat-" + num;

            headerGameObject = obj.transform.Find("QM_Foldout")?.gameObject;
            Transform body = obj.transform.Find("QM_Settings_Panel/VerticalLayoutGroup");

            if (body == null)
            {
                Logger.Error("[VRTool] collapsible body (QM_Settings_Panel/VerticalLayoutGroup) not found.");
                return;
            }

            body.DestroyChildren();

            if (headerGameObject != null)
            {
                var label = headerGameObject.transform.Find("Label")?.GetComponent<TextMeshProUGUIEx>();
                if (label != null)
                {
                    label.richText = true;
                    label.text = text;
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Overflow;
                    try { label._localizableString = ApiUtils.LocalizeString(text); } catch { }
                }

                var foldout = headerGameObject.GetComponentInChildren<FoldoutToggle>();
                if (foldout != null)
                {
                    try { foldout._prefsKey = string.Empty; } catch { }
                }
            }

            buttonGroup = new ButtonGroup(body, "", noText: true);
            IsOpen = openByDefault;
        }

        public CollapsibleButtonGroup(MenuPage parent, string text, string tooltip = "deprecated", bool openByDefault = false)
            : this(parent.menuContents, text, tooltip, openByDefault) { }

        public void Destroy()
        {
            if (buttonGroup?.gameObject != null)
                Object.Destroy(buttonGroup.gameObject);
        }

        public void SetActive(bool state) => buttonGroup?.SetActive(state);
    }
}
