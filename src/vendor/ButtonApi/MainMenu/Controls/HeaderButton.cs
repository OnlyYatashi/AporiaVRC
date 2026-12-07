using Il2Cpp;
using Il2CppVRC.UI;
using VRTool.ButtonApi.Patches;
using UnityEngine;
using UnityEngine.UI;
using VRC.UI;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    /// <summary>
    /// A wide button in the Main Menu side panel's header, under the page title - where VRChat's own
    /// Settings page keeps Switch Account, Exit VRChat and Link Discord.
    /// </summary>
    /// <remarks>
    /// Cloned from the header's Link Discord button, which the menu keeps switched off for the
    /// purpose. A clone arrives wired to whatever its donor did, so three things stand between a
    /// click and Discord: every Button's onClick is replaced, the click patch is told this object
    /// is ours so VRChat's handler never runs on it, and any VRChat script on the copy that is not
    /// drawing or styling is removed - those are the obfuscated ones, and one of them could be the
    /// donor's own click or the thing that hides the button once Discord is linked.
    /// </remarks>
    internal class HeaderButton : UiElement
    {
        private static bool _loggedTemplate;

        internal HeaderButton(Menu menu, string label, string tooltip, Sprite icon, Action click)
        {
            GameObject template = menu?.HeaderButtonTemplate;
            Transform header = menu?.GetHeader();
            if (template == null || header == null)
            {
                Logger.Warn($"[MainMenu, HeaderButton] '{label}' has nowhere to go: the header template is missing.");
                return;
            }

            if (!CloneTemplate(template, header, Menu.HeaderButtonKind))
                return;

            LogComponents(template);
            StripDonorScripts();

            _obj.SetActive(true);
            SetChildActive("Background_Field", true);

            SetText(label);
            SetIcon(icon);

            _toolTips = _obj.GetComponentsInChildren<ToolTip>(true);
            ApplyTooltips(tooltip);

            var buttons = new List<UnityEngine.UI.Button>();
            foreach (var found in _obj.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                if (found != null) buttons.Add(found);

            if (buttons.Count == 0)
            {
                var added = _obj.AddComponent<UnityEngine.UI.Button>();
                added.targetGraphic = _obj.GetComponent<Graphic>();
                buttons.Add(added);
            }

            foreach (var button in buttons)
            {
                button.interactable = true;
                BindClick(button, click);
            }

            MenuTabClickPatch.Register(_obj, click);
            menu.PlaceHeaderButton(_obj);
        }

        private void SetText(string label)
        {
            Transform field = _obj.transform.Find("Background_Field/Text_FieldContent");
            if (field == null) return;

            // Through the Ex type's localisation key where it has one, or the donor's localiser
            // writes "Link Discord" back over it when the language is applied.
            var ex = field.GetComponent<TextMeshProUGUIEx>();
            if (ex != null)
            {
                _text = ex;
                ApplyLabel(label);
                return;
            }

            var text = field.GetComponent<TextMeshProUGUI>();
            if (text != null)
                text.text = label;
        }

        private void SetIcon(Sprite icon)
        {
            var image = _obj.transform.Find("Background_Field/Icon")?.GetComponent<ImageEx>();
            if (image == null) return;

            if (icon == null)
            {
                image.gameObject.SetActive(false);
                return;
            }

            image.gameObject.SetActive(true);
            image.sprite = icon;
            image.overrideSprite = icon;
            image.preserveAspect = true;
        }

        /// <summary>Writes the donor's component list to the log once, so a wrong guess can be seen.</summary>
        private static void LogComponents(GameObject template)
        {
            if (_loggedTemplate) return;
            _loggedTemplate = true;

            try
            {
                var names = new List<string>();
                foreach (var component in template.GetComponentsInChildren<Component>(true))
                    if (component != null) names.Add(component.gameObject.name + ":" + TypeName(component));

                Logger.Debug("[MainMenu, HeaderButton] template components: " + string.Join(", ", names));
            }
            catch { }
        }
    }
}
