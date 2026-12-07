// VRTool.Api — ported from VRTool ButtonAPI.Controls.Base_Classes.ControlWithText.
// Text is TextMeshProUGUIEx on 1921 (VRChat's TMP subclass), resolved recursively.

using UnityEngine;
using UnityEngine.UI;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    public class ControlWithText : GenericControl
    {
        public Image buttonBackground
            => transform?.Find("Background")?.GetComponentInChildren<Image>(true)
            ?? transform?.Find("Container/Background")?.GetComponentInChildren<Image>(true);

        public TextMeshProUGUIEx text
            => gameObject == null ? null : gameObject.GetComponentInChildren<TextMeshProUGUIEx>(true);

        public void SetText(string newText)
        {
            var t = text;
            if (t == null) return;
            t.richText = true;
            t.text = newText;
            // Pin the localizable string too, or VRChat's localisation pass can blank/overwrite it.
            try { t._localizableString = ApiUtils.LocalizeString(newText); } catch { }
        }
    }
}
