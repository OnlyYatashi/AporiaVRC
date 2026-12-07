using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Il2CppVRC.UI;
using VRC.UI;
using Il2Cpp;
using Il2CppVRC.Localization;
using System.Collections.Generic;

namespace VRTool.ButtonApi
{
    public class UiElement
    {
        protected GameObject _obj;
        /// <summary>The control's tooltip text as written (what a disabled note is appended to).</summary>
        protected string _tooltipText;
        private readonly DisableMemo _disable = new DisableMemo();

        /// <summary>True while the control is greyed out and inert (see <see cref="SetDisabled"/>).</summary>
        internal bool IsDisabled => _disable.Active;

        /// <summary>
        /// Greys the control (CanvasGroup alpha 0.45), makes every Selectable under it non-interactable, blocks
        /// VRChat's click patch for it and appends <paramref name="note"/> to its tooltip.
        /// <c>SetDisabled(false, null)</c> puts every one of those back exactly as captured.
        /// </summary>
        internal void SetDisabled(bool disabled, string note) => _disable.Set(_obj, disabled, note, _tooltipText);

        /// <summary>True when the control's GameObject has been destroyed (a rebuilt menu).</summary>
        internal bool IsGone => _obj == null;

        internal DisableMemo DisableState => _disable;
        protected Transform _placementTransform;
        protected TextMeshProUGUIEx _text;
        protected ToolTip[] _toolTips;
        protected Sprite _bgSprite;

        internal GameObject GetGameObject() => _obj;
        internal Transform GetPlacementTransform() => _placementTransform;

        protected bool CloneTemplate(GameObject template, Transform parent, string kind)
        {
            if (template == null || parent == null)
                return false;

            _obj = UnityEngine.Object.Instantiate(template, parent, false);
            if (_obj == null)
                return false;

            _obj.name = $"{ApiUtils.Identifier}-{kind}-{ApiUtils.RandomNumbers()}";
            return true;
        }

        protected void ActivateClone()
        {
            if (_obj == null)
                return;

            _obj.SetActive(true);
            foreach (var transform in _obj.GetComponentsInChildren<Transform>(true))
            {
                if (transform != null)
                    transform.gameObject.SetActive(true);
            }
        }

        protected void SetChildActive(string path, bool active)
        {
            _obj?.transform.Find(path)?.gameObject.SetActive(active);
        }

        protected void DestroyHomeButton()
        {
            var home = _obj?.GetComponent<GoHomeButton>();
            if (home != null)
                UnityEngine.Object.Destroy(home);
        }

        protected ImageEx ResolveIcon()
        {
            return _obj.transform.Find("Icons/Icon")?.GetComponent<ImageEx>()
                ?? _obj.transform.Find("Icon")?.GetComponent<ImageEx>();
        }

        protected void CacheLabelAndTooltips()
        {
            _text = _obj.GetComponentInChildren<TextMeshProUGUIEx>();
            _toolTips = _obj.GetComponents<ToolTip>();
        }

        /// <summary>
        /// Writes a control's row label.
        /// </summary>
        /// <remarks>
        /// Two things had to go right here and only one of them did, which is how every Main Menu
        /// button ended up captioned "Title" - the placeholder its donor row ships with.
        ///
        /// The first is finding the text at all. A null <see cref="_text"/> used to return in
        /// silence, so a donor whose title sits somewhere else produced no label and no complaint.
        /// It now says so once.
        ///
        /// The second is keeping it. These rows come from VRChat's settings screens and some carry a
        /// localiser that rewrites the text from its own key whenever the language is applied -
        /// which lands after we set it and puts the placeholder straight back. Setting
        /// _localizableString covers the polite version of that; switching the component off covers
        /// the rest.
        /// </remarks>
        protected void ApplyLabel(string label)
        {
            if (_text == null)
            {
                Logger.Warn($"[ui] no title text found for \"{label}\"; the row will keep its donor caption.");
                return;
            }

            _text.richText = true;
            _text._localizableString = ApiUtils.LocalizeString(label);
            _text.text = label;

            if (FitsLabelToRow) FitToRow(_text);
            Unlocalize(_text.gameObject);
        }

        /// <summary>Stops anything on this object rewriting its text from a language key.</summary>
        private static void Unlocalize(GameObject host)
        {
            try
            {
                foreach (var component in host.GetComponents<Component>())
                {
                    if (component == null) continue;

                    var behaviour = component.TryCast<Behaviour>();
                    if (behaviour == null || !behaviour.enabled) continue;

                    string name = component.GetIl2CppType().Name;

                    // By name, because the localiser is VRChat's and its type is not something we
                    // can reference. Narrow enough not to catch anything else on a text object.
                    if (name.IndexOf("Localiz", StringComparison.OrdinalIgnoreCase) >= 0
                     || name.IndexOf("Localis", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        behaviour.enabled = false;
                    }
                }
            }
            catch { }
        }

        /// <summary>
        /// The row's title text, wherever this particular donor keeps it.
        /// </summary>
        /// <remarks>
        /// VRChat's settings rows keep the caption in one of two places. Toggle, slider and
        /// dropdown rows have LeftItemContainer/Title. The row the Main Menu button clones - the
        /// language setting - has no LeftItemContainer at all: its caption is
        /// TitleMainContainer/TitlesContainer/Title, with a Subtitle beside it (confirmed against
        /// the build-1880 hierarchy dump). The old fallback took the first text on the row, and on
        /// that donor the first text is the hidden Subtitle - so every button's label was written
        /// where nobody could see it, and the visible caption stayed "Title". Both known paths are
        /// tried first; failing those, the first text actually named Title, and never a Subtitle.
        /// </remarks>
        protected static TextMeshProUGUIEx FindTitle(Transform row, Transform skip)
        {
            if (row == null) return null;

            var direct = row.Find("LeftItemContainer/Title")?.GetComponent<TextMeshProUGUIEx>()
                ?? row.Find("TitleMainContainer/TitlesContainer/Title")?.GetComponent<TextMeshProUGUIEx>();
            if (direct != null) return direct;

            TextMeshProUGUIEx first = null;

            foreach (var text in row.GetComponentsInChildren<TextMeshProUGUIEx>(true))
            {
                if (text == null) continue;

                // Never the button's own caption - that is the other half of the row and taking it
                // would leave the label right and the button reading "Copy Avatar ID" twice.
                if (skip != null && text.transform.IsChildOf(skip)) continue;

                if (text.gameObject.name == "Title") return text;
                if (first == null && text.gameObject.name != "Subtitle") first = text;
            }

            return first;
        }

        /// <summary>Whether this control's label should shrink to fit its row. Main Menu rows say yes.</summary>
        protected virtual bool FitsLabelToRow => false;

        /// <summary>
        /// Lets a long label shrink to fit its row instead of spilling out of it.
        /// </summary>
        /// <remarks>
        /// The Main Menu's caption area is a fixed width. A label like "Max Rate Over Distance"
        /// wrapped onto three lines there and ran over the rows above and below it. Auto-sizing
        /// shrinks the text until it fits, down to two thirds of its size; a label that already fits
        /// is untouched, because auto-sizing never grows past the size it started at. Skipped once
        /// it is on, so relabelling a row does not keep shrinking its ceiling.
        /// </remarks>
        private static void FitToRow(TextMeshProUGUIEx text)
        {
            try
            {
                if (text.enableAutoSizing) return;

                float size = text.fontSize;
                if (size <= 0f) return;

                text.fontSizeMax = size;

                // 0.88, NOT 0.65. This is the "text goes small" fault.
                //
                // A label that does not fit its row both wraps and shrinks, and at a 35% cut the
                // shrink is unmistakable: "Third Person Distance" and "Flashlight Brightness" sat
                // visibly smaller than "Flashlight Range" two rows under them, which reads as the
                // menu being broken rather than as text being fitted.
                //
                // Wrapping already handles the genuinely long ones. Autosizing only needs enough
                // room to take the edge off a label a hair too wide for one line - 12% is invisible
                // where 35% is not, and anything longer now wraps at close to full size, which is
                // what every other row in the menu already looks like.
                text.fontSizeMin = size * 0.88f;
                text.enableAutoSizing = true;
            }
            catch { }
        }

        protected void ApplyTooltips(string tooltip)
        {
            if (_toolTips == null)
                return;

            _tooltipText = tooltip;
            var localized = ApiUtils.LocalizeString(tooltip);
            foreach (var tooltipComponent in _toolTips)
            {
                tooltipComponent._localizableString = localized;
                tooltipComponent._alternateLocalizableString = localized;
            }
        }

        protected void ApplyBackgroundSprite()
        {
            if (_bgSprite == null)
                return;

            var background = _obj.transform.Find("Background")?.GetComponent<ImageEx>();
            if (background == null)
                return;

            background.sprite = _bgSprite;
            background.overrideSprite = _bgSprite;
        }

        protected void BindClick(Button button, Action action)
        {
            if (button == null || action == null)
                return;

            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(action));
        }

        /// <summary>
        /// Removes VRChat's own scripts from a clone, leaving what draws it, what clicks it and its
        /// tooltip.
        /// </summary>
        /// <remarks>
        /// VRChat's scripts are recognised by their obfuscated names - runs of accented capitals
        /// ("ÍÍÍÌÏÏÏÎ…") in this build, MonoBehaviourPublic… in older ones. The first version of this
        /// only knew the second, so on build 1886 it removed nothing, and the script behind Link
        /// Discord went on writing "Link Discord" over our label. VRChat's button and its text are
        /// obfuscated too, which is why what is kept is decided by what a component is - a Graphic,
        /// a Selectable, a tooltip - and not by its name.
        /// </remarks>
        protected void StripDonorScripts()
        {
            foreach (var behaviour in _obj.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                if (!IsVrchatScript(TypeName(behaviour))) continue;

                if (behaviour.TryCast<Graphic>() != null) continue;
                if (behaviour.TryCast<Selectable>() != null) continue;
                if (behaviour.TryCast<ToolTip>() != null) continue;

                UnityEngine.Object.DestroyImmediate(behaviour);
            }
        }

        protected static bool IsVrchatScript(string type)
        {
            if (string.IsNullOrEmpty(type)) return false;
            if (type.StartsWith("MonoBehaviour", StringComparison.Ordinal)) return true;

            foreach (char c in type)
                if (c > 127) return true;

            return false;
        }

        protected static string TypeName(Component component)
        {
            try { return component.GetIl2CppType().Name ?? string.Empty; }
            catch { return string.Empty; }
        }

        protected void ApplySprite(ImageEx image, Sprite sprite)
        {
            if (image == null || sprite == null)
                return;

            image.sprite = sprite;
            image.overrideSprite = sprite;
        }

        /// <summary>
        /// Puts an icon on a cloned control, or takes the donor's off when there is none.
        /// </summary>
        /// <remarks>
        /// The second half is the part that matters. Every control here is a clone of one of
        /// VRChat's, and a clone arrives wearing whatever icon its donor had - so a toggle with no
        /// icon of its own did not render blank, it rendered the donor's. That is where the camera
        /// on half the Infinium menu came from: nothing set it, and nothing cleared it either.
        ///
        /// ApplySprite alone cannot fix that, because it returns early on a null sprite. Passing no
        /// icon has to mean "no icon", which means switching the object off rather than leaving it
        /// showing somebody else's art.
        /// </remarks>
        protected void ApplyIcon(Sprite sprite)
        {
            var image = ResolveIcon();
            if (image == null)
                return;

            if (sprite == null)
            {
                image.gameObject.SetActive(false);
                return;
            }

            image.gameObject.SetActive(true);
            image.sprite = sprite;
            image.overrideSprite = sprite;
        }
    }
}
