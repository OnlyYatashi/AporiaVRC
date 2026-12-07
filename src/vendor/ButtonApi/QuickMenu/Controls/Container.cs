using VRTool.ButtonApi.QuickMenu.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace VRTool.ButtonApi.QuickMenu
{
    internal class Container : UiElement
    {
        /// <summary>How many buttons sit across a row. Three is what VRChat uses on its own pages.</summary>
        private const int Columns = 3;

        protected GameObject _headerObj;
        protected ContainerOptions _options;

        internal Container(Menu menu, ContainerOptions options)
            => Initialize(menu.GetPlacementTransform(), options);

        internal Container(Transform menu, ContainerOptions options)
            => Initialize(menu, options);

        private void Initialize(Transform parent, ContainerOptions options)
        {
            if (parent == null)
            {
                Logger.Error("[Container] Parent transform is null. Check Menu scroll content.");
                return;
            }

            var numbers = ApiUtils.RandomNumbers();
            var headerTemplate = ApiUtils.GetQMHeader();
            if (headerTemplate != null)
            {
                _headerObj = UnityEngine.Object.Instantiate(headerTemplate, parent, false);
                _headerObj.name = ApiUtils.Identifier + "-Container-Header-" + numbers;
                // Text_Title by name first. GetComponentInChildren hands back whichever label comes
                // first in the hierarchy, so on a donor carrying more than one it can rewrite the
                // wrong node and leave the visible one showing whatever the donor had - which is
                // how a header ended up displaying somebody's bio instead of its own title.
                _text = _headerObj.transform.Find("LeftItemContainer/Text_Title")?.GetComponent<TextMeshProUGUIEx>()
                     ?? _headerObj.transform.Find("LeftItemContainer")?.GetComponentInChildren<TextMeshProUGUIEx>();
            }

            var containerTemplate = ApiUtils.GetQMContainer();
            if (containerTemplate != null)
            {
                _obj = UnityEngine.Object.Instantiate(containerTemplate, parent, false);
                _obj.name = ApiUtils.Identifier + "-Container-Body-" + numbers;

                // Immediately, as Category does. Destroy waits for the end of the frame, so for the
                // rest of the frame the grid still counted the donor's cells as well as ours - which
                // is what made the row-centring pass move the Infinium tab's last button onto a row
                // of its own under a gap.
                for (int i = _obj.transform.childCount - 1; i >= 0; i--)
                {
                    var child = _obj.transform.GetChild(i);
                    if (child != null)
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                }

                // The donor's own grid, corrected rather than trusted.
                //
                // VRChat's container template is laid out for whatever page it was cloned from, and
                // on several of those that is a single column - which is why the Avatar, Files and
                // Save pages came out as one button per row with two thirds of the width empty
                // beside them. The clone brings that layout with it, and nothing here was
                // overriding it, so every page built from this template inherited the wrong shape.
                //
                // Cell size is left as the donor set it. That is the size VRChat's own buttons are
                // and the size the art is drawn for; the fault was the column count, not the cell.
                var donorGrid = _obj.GetComponent<GridLayoutGroup>();

                if (donorGrid != null)
                {
                    donorGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    donorGrid.constraintCount = Columns;
                    // Centred, not left-packed. A three-column grid holding four buttons leaves the
                    // second row hugging the left edge with two cells of dead space beside it, and
                    // the page reads as broken rather than as a grid that is not full.
                    donorGrid.childAlignment = TextAnchor.UpperCenter;
                }
            }
            else
            {
                Logger.Warn("[Container] Button container template missing; using a fallback layout.");
                _obj = new GameObject(ApiUtils.Identifier + "-Container-Body-" + numbers);
                _obj.transform.SetParent(parent, false);
                if (_obj.GetComponent<RectTransform>() == null)
                    _obj.AddComponent<RectTransform>();

                var layout = _obj.AddComponent<GridLayoutGroup>();
                layout.cellSize = new Vector2(167f, 92f);
                layout.spacing = new Vector2(8f, 8f);
                layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                layout.constraintCount = Columns;
                layout.childAlignment = TextAnchor.UpperCenter;
            }

            _placementTransform = _obj.transform;
            UpdateOptions(options);
        }

        internal void UpdateOptions(ContainerOptions options)
        {
            _options = options;

            _headerObj?.SetActive(_options.ShowLabel);

            if (_text == null)
                return;

            _text.richText = true;
            _text._localizableString = ApiUtils.LocalizeString(_options.Label);
            _text.text = _options.Label;
        }

        internal Transform GetTransform()
        {
            return _obj.transform;
        }

        internal void ClearChildren()
        {
            if (_placementTransform != null)
                ApiUtils.DestroyChildren(_placementTransform);
        }

    }

    internal class ContainerOptions
    {
        internal string Label = "Infinium Container";
        internal bool ShowLabel = true;
    }
}
