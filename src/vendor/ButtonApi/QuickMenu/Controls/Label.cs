using UnityEngine;

namespace VRTool.ButtonApi.QuickMenu
{
    internal class Label : UiElement
    {
        protected LabelOptions _options;
        protected RectTransform _rectTransform;

        internal Label(Transform parent, LabelOptions options)
        {
            Initialize(parent, options);
        }

        private void Initialize(Transform parent, LabelOptions options)
        {
            _obj = UnityEngine.Object.Instantiate(ApiUtils.GetQMLabel(), parent, false);
            _obj.name = ApiUtils.Identifier + "-Label-" + ApiUtils.RandomNumbers();
            _text = _obj.GetComponent<TextMeshProUGUIEx>();
            _rectTransform = _obj.GetComponent<RectTransform>();
            _rectTransform.sizeDelta = new Vector2(1000, 50);
            UpdateOptions(options);
        }

        internal void UpdateOptions(LabelOptions options)
        {
            _options = options;

            _text.richText = true;
            _text.color = Color.white;
            //_text._localizableString = _options.content.Localize();
            _text._localizableString = ApiUtils.LocalizeString(_options.content);
            _text.prop_String_0 = _options.content;

            if (_text.fontSize != _options.fontSize)
                _text.fontSize = _options.fontSize;

            if (_options.shouldChangePos)
                _rectTransform.anchoredPosition = new Vector2(_options.xPos, _options.yPos);
        }

        internal LabelOptions GetOptions()
            => _options;
    }

    internal class LabelOptions
    {
        internal bool shouldChangePos = true;
        internal float xPos = 0;
        internal float yPos = 0;
        internal float fontSize = 20;
        internal string content = "Infinium Label";
    }
}
