// VRTool.Api — ported from VRTool ButtonAPI.Controls.SingleButton.
//
// Clones the square action tile (GetQMSingleButton -> Button_PhotoCamera family). Click routes
// through VRTool's single click patch (WUtils.WireClick), which also drops the donor's GoHomeButton
// so VRChat's own camera/home job can't fire on the clone.

using System;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class SingleButton : Button
    {
        public SingleButton(
            Transform parent,
            string text,
            string tooltip,
            Action click,
            bool subMenuIcon = false,
            Sprite icon = null,
            bool preserveColor = false,
            int textAlignment = 514)
        {
            // No icon -> the simpler, label-forward tile, matching VRTool.
            if (icon == null)
            {
                var simple = new SimpleSingleButton(parent, text, tooltip, click, subMenuIcon);
                gameObject = simple.gameObject;
                return;
            }

            gameObject = Object.Instantiate(VRToolApi.singleButtonBase, parent);
            gameObject.name = "WorldButton_" + text;

            SetText(text);
            var tx = base.text;
            if (tx != null) tx.alignment = (TextAlignmentOptions)textAlignment;

            WUtils.WireClick(gameObject, click);

            ApplyTooltip(tooltip);

            var img = buttonImage;
            if (img != null)
            {
                img.sprite = icon;
                img.overrideSprite = icon;
                img.gameObject.SetActive(true);
                if (preserveColor) img.color = Color.white;
            }

            if (subMenuIcon)
                subMenuIcon_SetActive(true);
        }

        public SingleButton(MenuPage page, string text, string tooltip, Action click, bool subMenuIcon = false, Sprite icon = null, bool preserveColor = false, int textAlignment = 514)
            : this(page.menuContents, text, tooltip, click, subMenuIcon, icon, preserveColor, textAlignment) { }

        public SingleButton(ButtonGroup group, string text, string tooltip, Action click, bool subMenuIcon = false, Sprite icon = null, bool preserveColor = false, int textAlignment = 514)
            : this(group.gameObject.transform, text, tooltip, click, subMenuIcon, icon, preserveColor, textAlignment) { }

        public SingleButton(CollapsibleButtonGroup group, string text, string tooltip, Action click, bool subMenuIcon = false, Sprite icon = null, bool preserveColor = false, int textAlignment = 514)
            : this(group.buttonGroup.gameObject.transform, text, tooltip, click, subMenuIcon, icon, preserveColor, textAlignment) { }

        private void ApplyTooltip(string tooltipText)
        {
            var tips = base.tooltip;
            if (!string.IsNullOrEmpty(tooltipText))
            {
                var ls = ApiUtils.LocalizeString(tooltipText);
                foreach (var s in tips)
                {
                    if (s == null) continue;
                    s._localizableString = ls;
                    s._alternateLocalizableString = ls;
                }
            }
            else
            {
                foreach (var s in tips)
                    if (s != null) s.enabled = false;
            }
        }

        private void subMenuIcon_SetActive(bool state)
        {
            var sm = subMenuIcon;
            if (sm != null) sm.gameObject.SetActive(state);
        }
    }
}
