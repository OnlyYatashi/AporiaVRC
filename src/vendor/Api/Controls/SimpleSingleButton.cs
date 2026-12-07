// VRTool.Api — ported from VRTool ButtonAPI.Controls.SimpleSingleButton.
// The label-forward action tile: clone the square tile, hide its art, bump the caption.

using System;
using UnityEngine;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class SimpleSingleButton : Button
    {
        public SimpleSingleButton(Transform parent, string text, string tooltip, Action click, bool subMenuIcon = false)
        {
            gameObject = Object.Instantiate(VRToolApi.singleButtonBase, parent);
            gameObject.name = "WorldButton_" + text;

            SetText(text);
            var tx = base.text;
            if (tx != null)
            {
                tx.fontSize = 28f;
                tx.color = new Color(0.9f, 0.9f, 0.9f);
            }

            WUtils.WireClick(gameObject, click);

            var tips = base.tooltip;
            if (!string.IsNullOrEmpty(tooltip))
            {
                var ls = ApiUtils.LocalizeString(tooltip);
                foreach (var s in tips) { if (s == null) continue; s._localizableString = ls; s._alternateLocalizableString = ls; }
            }
            else
            {
                foreach (var s in tips) if (s != null) s.enabled = false;
            }

            // Keep the donor's icon visible (VRTool tiles show an icon above the label).
            // Callers can override it via SetIcon() after construction.

            if (subMenuIcon)
            {
                var sm = this.subMenuIcon;
                if (sm != null) sm.gameObject.SetActive(true);
            }
        }

        public SimpleSingleButton(MenuPage page, string text, string tooltip, Action click, bool subMenuIcon = false)
            : this(page.menuContents, text, tooltip, click, subMenuIcon) { }

        public SimpleSingleButton(ButtonGroup group, string text, string tooltip, Action click, bool subMenuIcon = false)
            : this(group.gameObject.transform, text, tooltip, click, subMenuIcon) { }

        public SimpleSingleButton(CollapsibleButtonGroup group, string text, string tooltip, Action click, bool subMenuIcon = false)
            : this(group.buttonGroup.gameObject.transform, text, tooltip, click, subMenuIcon) { }
    }
}
