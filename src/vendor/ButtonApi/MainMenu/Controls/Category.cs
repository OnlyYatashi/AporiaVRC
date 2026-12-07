using UnityEngine;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class Category : UiElement
    {
        protected GameObject _headerObj;
        protected GameObject _bodyObj;
        protected FoldoutToggle _foldoutToggle;
        protected CategoryOptions _options;
        protected bool _isEmpty = true;

        internal Category(SubMenu submenu, CategoryOptions options)
            => Initialize(submenu?.GetPlacementTransform(), options);

        internal Category(Transform parent, CategoryOptions options)
            => Initialize(parent, options);

        private void Initialize(Transform parent, CategoryOptions options)
        {
            if (!CloneTemplate(ApiUtils.GetMMCategory(), parent, "Category"))
            {
                Logger.Error("[Category] Could not clone AudioVolume.");
                return;
            }

            _headerObj = _obj.transform.Find("MM_Foldout")?.gameObject;
            _bodyObj = _obj.transform.Find("Settings_Panel_1")?.gameObject
                ?? _obj.transform.Find("MM_Settings_Panel")?.gameObject;

            if (_headerObj == null || _bodyObj == null)
            {
                Logger.Error("[Category] Cloned foldout is missing MM_Foldout or Settings_Panel_1.");
                return;
            }

            var numbers = ApiUtils.RandomNumbers();
            _headerObj.name = $"{ApiUtils.Identifier}-Category-Header-{numbers}";
            _bodyObj.name = $"{ApiUtils.Identifier}-Category-Body-{numbers}";

            _placementTransform = _bodyObj.transform.Find("VerticalLayoutGroup");
            if (_placementTransform == null)
            {
                Logger.Error("[Category] VerticalLayoutGroup was not found on Settings_Panel_1.");
                return;
            }

            for (int i = _placementTransform.childCount - 1; i >= 0; i--)
            {
                var child = _placementTransform.GetChild(i);
                if (child == null || child.name == "Background_Info")
                    continue;
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            _text = _headerObj.transform.Find("Label")?.GetComponent<TextMeshProUGUIEx>();
            _foldoutToggle = _headerObj.GetComponentInChildren<FoldoutToggle>(true);
            if (_foldoutToggle != null)
                _foldoutToggle._prefsKey = string.Empty;

            UpdateOptions(options);
        }

        internal void UpdateOptions(CategoryOptions options)
        {
            _options = options ?? new CategoryOptions();
            ApplyLabel(_options.LabelText);
        }

        internal void AddSeparator()
        {
            var template = ApiUtils.GetMMSeparator();
            if (template == null || _placementTransform == null)
                return;

            var separator = UnityEngine.Object.Instantiate(template, _placementTransform, false);
            separator.name = $"{ApiUtils.Identifier}-Separator-{ApiUtils.RandomNumbers()}";
            separator.SetActive(true);
            foreach (var transform in separator.GetComponentsInChildren<Transform>(true))
            {
                if (transform != null)
                    transform.gameObject.SetActive(true);
            }
        }

        internal Transform PrepareForNextControl()
        {
            if (_options != null && _options.AutoAddSeparators && !_isEmpty)
                AddSeparator();

            _isEmpty = false;
            return _placementTransform;
        }

        internal CategoryOptions GetOptions() => _options;
        internal bool GetIsEmpty() => _isEmpty;
        internal void SetIsEmpty(bool state) => _isEmpty = state;
    }

    internal class CategoryOptions
    {
        internal string LabelText = "Infinium Category";
        internal bool AutoAddSeparators = true;
    }
}
