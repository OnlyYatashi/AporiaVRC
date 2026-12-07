// VRTool.Api — ported from VRTool ButtonAPI.Controls.Grouping.ButtonGroup.
//
// The body is a cloned button grid (Buttons / Buttons_QuickLinks on 1921) with its donor children
// stripped; controls are parented to it. A titled (non-collapsible) group also clones a header row
// and writes its label. The collapsible variant is CollapsibleButtonGroup, which hands its foldout
// body to the internal (bodyTransform) constructor below.

using UnityEngine;
using UnityEngine.UI;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class ButtonGroup : GenericControl
    {
        public readonly TextMeshProUGUIEx headerText;
        public readonly GameObject headerGameObject;
        private readonly bool _wasNoText;

        public ButtonGroup(Transform parent, string text, bool noText = false, int buttonAlignment = 1)
        {
            _wasNoText = noText;

            gameObject = Object.Instantiate(VRToolApi.buttonGroupBase, parent);
            gameObject.name = string.IsNullOrEmpty(text) ? "WorldGroup" : text;
            gameObject.transform.DestroyChildren();

            var grid = gameObject.GetOrAddComponent<GridLayoutGroup>();
            grid.childAlignment = (TextAnchor)buttonAlignment;

            if (!noText)
            {
                var headerTpl = ApiUtils.GetQMHeader();
                if (headerTpl != null)
                {
                    headerGameObject = Object.Instantiate(headerTpl, parent);
                    headerGameObject.name = "WorldGroupHeader";
                    // Keep the header directly above its grid.
                    headerGameObject.transform.SetSiblingIndex(gameObject.transform.GetSiblingIndex());
                    headerText = headerGameObject.GetComponentInChildren<TextMeshProUGUIEx>(true);
                    if (headerText != null)
                    {
                        headerText.text = text;
                        try { headerText._localizableString = ApiUtils.LocalizeString(text); } catch { }
                    }
                }
            }
        }

        public ButtonGroup(MenuPage parent, string text, bool noText = false, int buttonAlignment = 1)
            : this(parent.menuContents, text, noText, buttonAlignment) { }

        /// <summary>Wraps an already-built body transform (used by CollapsibleButtonGroup's foldout).</summary>
        internal ButtonGroup(Transform bodyTransform)
        {
            _wasNoText = true;
            gameObject = bodyTransform.gameObject;
        }

        public void SetText(string newText)
        {
            if (_wasNoText || headerText == null) return;
            headerText.text = newText;
            try { headerText._localizableString = ApiUtils.LocalizeString(newText); } catch { }
        }
    }
}
