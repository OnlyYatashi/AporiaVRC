// VRTool.Api — ported from VRTool ButtonAPI.Controls.Base_Classes.Button, retargeted:
//  * icon is Icons/Icon on 1921 (not a flat Icon);
//  * the tooltip type is VRC.UI.Controls.ToolTip (alias ToolTip), not the old UiTooltip;
//  * SetAction routes through VRTool's single VRCButtonHandle click patch (WUtils.WireClick).

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UIButton = UnityEngine.UI.Button;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class Button : ControlWithText
    {
        public Image buttonImage
            => transform?.Find("Icons/Icon")?.GetComponentInChildren<Image>(true)
            ?? transform?.Find("Icon")?.GetComponentInChildren<Image>(true)
            ?? transform?.Find("Container/Icon")?.GetComponentInChildren<Image>(true);

        public Image subMenuIcon
            => transform?.Find("Badge_MMJump")?.GetComponentInChildren<Image>(true)
            ?? transform?.Find("Container/Icon_Arrow")?.GetComponentInChildren<Image>(true);

        /// <summary>VRChat's own clickable (what a Quick-Menu tile really is on 1921).</summary>
        public VRCButtonHandle vrcButton => gameObject == null ? null : gameObject.GetComponent<VRCButtonHandle>();

        /// <summary>A plain uGUI Button if the donor has one (often null on VRChat tiles).</summary>
        public UIButton button => gameObject == null ? null : gameObject.GetComponentInChildren<UIButton>(true);

        public List<ToolTip> tooltip
            => gameObject == null ? new List<ToolTip>() : gameObject.GetComponents<ToolTip>().ToList();

        public void SetAction(Action newAction) => WUtils.WireClick(gameObject, newAction);

        public void SetInteractable(bool val)
        {
            var b = button; if (b != null) b.interactable = val;
            var v = vrcButton; if (v != null) v.interactable = val;
        }

        public void SetIcon(Sprite newIcon, bool preserveColor = false)
        {
            var img = buttonImage;
            if (img == null) return;
            if (newIcon == null) { img.gameObject.SetActive(false); return; }
            img.sprite = newIcon;
            img.overrideSprite = newIcon;
            img.gameObject.SetActive(true);
            if (preserveColor) img.color = Color.white;
        }

        public void SetIconColor(Color color)
        {
            var img = buttonImage;
            if (img != null) img.color = color;
        }

        public void SetTooltip(string newTooltip)
        {
            var ls = ApiUtils.LocalizeString(newTooltip);
            foreach (var s in tooltip)
            {
                if (s == null) continue;
                s._localizableString = ls;
                s._alternateLocalizableString = ls;
            }
        }
    }
}
