using VRTool.ButtonApi.QuickMenu.Controls;
using UnityEngine;

namespace VRTool.ButtonApi.QuickMenu
{
    internal class Category : UiElement
    {
        protected GameObject _headerObj;
        protected GameObject _bodyObj;
        protected Il2Cpp.FoldoutToggle _foldoutToggle;
        protected CategoryOptions _options;
        protected bool _isEmpty = true;

        internal Category(Menu menu, CategoryOptions options) => Initialize(menu.GetPlacementTransform(), options);
        internal Category(Transform menu, CategoryOptions options) => Initialize(menu, options);
        private void Initialize(Transform parent, CategoryOptions options)
        {
            var template = ApiUtils.GetQMCategory();
            if (template == null || parent == null)
            {
                Logger.Error("GetQMCategory() cannot be null. Check the path.");
                return;
            }

            _obj = UnityEngine.Object.Instantiate(template, parent, false);
            _headerObj = _obj.transform.Find("QM_Foldout").gameObject;
            var numbers = ApiUtils.RandomNumbers();

            // The root gets our name too, not only the header and body inside it.
            //
            // It used to keep the donor's - UIElements(Clone) - so a category was invisible to
            // anything checking a parent's children for our objects: ours were one level further
            // down. That is what let the selected-user injector believe its section had not been
            // built, and rebuild it every frame until the client was drawing a hundred copies.
            _obj.name = ApiUtils.Identifier + "-Category-" + numbers;

            _headerObj.name = ApiUtils.Identifier + "-Category-Header-" + numbers;
            _bodyObj = _obj.transform.Find("QM_Settings_Panel").gameObject;
            _bodyObj.name = ApiUtils.Identifier + "-Category-Body-" + numbers;

            _placementTransform = _bodyObj.transform.Find("VerticalLayoutGroup");

            // Centred across the panel. The body's layout group only positions its children on
            // the horizontal - it does not size them - so anything narrower than the panel sat
            // wherever the donor's alignment put it, which for a button grid was the left edge
            // with a strip of dead space beside it. Full-width rows are unaffected.
            var stack = _placementTransform.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            if (stack != null) stack.childAlignment = TextAnchor.UpperCenter;

            for (int i = _placementTransform.childCount - 1; i >= 0; i--)
            {
                var child = _placementTransform.GetChild(i);
                if (child == null || child.name == "Background_Info")
                    continue;
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            _text = _headerObj.transform.Find("Label").GetComponent<TextMeshProUGUIEx>();
            _foldoutToggle = _headerObj.GetComponentInChildren<FoldoutToggle>();
            _foldoutToggle._prefsKey = string.Empty;

            ApplyHeaderIcon(options?.Icon);
            UpdateOptions(options);
        }

        internal void UpdateOptions(CategoryOptions options)
        {
            _options = options;

            // Update Label
            if (_text == null)
                return;

            _text.richText = true;
            _text._localizableString = ApiUtils.LocalizeString(options.LabelText);
            _text.text = options.LabelText;

            // Overflow rather than ellipsis. The donor label is sized for VRChat's own short
            // headings, so a longer title collapsed to "..." - a name that had rendered itself out
            // of existence, and reads as a bug rather than as a heading.
            _text.enableWordWrapping = false;
            _text.overflowMode = TextOverflowModes.Overflow;
        }

        private GameObject _iconObj;

        /// <summary>
        /// Puts an icon on the foldout header, left of the label, and nudges the label right so they
        /// don't overlap. Built once; a null icon leaves the header as VRChat draws it.
        /// </summary>
        private void ApplyHeaderIcon(Sprite icon)
        {
            if (icon == null || _headerObj == null || _text == null) return;
            try
            {
                _iconObj = new GameObject("Infinium-Category-Icon");
                _iconObj.transform.SetParent(_headerObj.transform, false);

                var rect = _iconObj.AddComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 0.5f);
                rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(34f, 34f);
                rect.anchoredPosition = new Vector2(16f, 0f);

                var image = _iconObj.AddComponent<UnityEngine.UI.Image>();
                image.sprite = icon;
                image.preserveAspect = true;
                image.raycastTarget = false;

                // Shift the label clear of the icon so the two never sit on top of each other.
                var labelRect = _text.GetComponent<RectTransform>();
                if (labelRect != null)
                {
                    var off = labelRect.offsetMin;
                    labelRect.offsetMin = new Vector2(off.x + 44f, off.y);
                }
            }
            catch (System.Exception ex)
            {
                Logger.Warn("[category] header icon failed: " + ex.Message);
            }
        }

        internal void AddSeparator()
        {
            UnityEngine.Object.Instantiate(ApiUtils.GetQMSeparator(), _placementTransform, false);
            _isEmpty = false;
        }

        internal CategoryOptions GetOptions()
        {
            return _options;
        }

        internal bool GetIsEmpty()
        {
            return _isEmpty;
        }

        internal void SetIsEmpty(bool state)
        {
            _isEmpty = state;
        }
    }

    internal class CategoryOptions
    {
        internal string LabelText = "Infinium Category";
        /// <summary>Off by default: the compact rows read cleaner as a tight list (ArfHook style) than
        /// with a divider line between every control. A page can switch it back on if it wants them.</summary>
        internal bool AutoAddSeparators = false;
        /// <summary>Optional icon shown on the header, left of the label (e.g. the Infinium logo).</summary>
        internal Sprite Icon = null;
    }
}
