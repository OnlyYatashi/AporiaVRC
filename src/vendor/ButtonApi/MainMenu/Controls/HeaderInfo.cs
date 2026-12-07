using Il2CppTMPro;
using Il2CppVRC.UI;
using UnityEngine;
using UnityEngine.UI;
using VRC.UI;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    /// <summary>
    /// A plate of text in the Main Menu side panel's header, under the logo and above the header
    /// buttons - the build and how the session is going.
    /// </summary>
    /// <remarks>
    /// Infinium's HeaderInfo, step for step. Cloned from the same Link Discord button the header
    /// buttons come from, rather than built out of a bare GameObject: the plate, its corners and its
    /// text style are the menu's own, and the only work here is taking the button out of it - the
    /// donor's scripts, its click and its selectable. The plate's art is then switched off so the
    /// lines float on the panel (VRToolX's look); the text itself is never moved out of the button,
    /// because lifted out on its own it came up with a stale glyph mesh and had to be toggled to
    /// draw right - fighting that every show is what flickered.
    ///
    /// The text is fetched from a provider each time the page is shown, so the status line is
    /// current rather than whatever it said when the menu was first built.
    /// </remarks>
    internal class HeaderInfo : UiElement
    {
        /// <summary>Every card built this session, so the page can refresh them when it is shown.</summary>
        private static readonly List<HeaderInfo> Live = new();

        private readonly Func<string> _provider;
        private TextMeshProUGUI _plain;

        internal HeaderInfo(Menu menu, Func<string> provider, Sprite icon)
        {
            _provider = provider ?? (() => string.Empty);

            GameObject template = menu?.HeaderButtonTemplate;
            Transform header = menu?.GetHeader();
            if (template == null || header == null)
            {
                Logger.Warn("[MainMenu, HeaderInfo] no header template; the build card has nowhere to go.");
                return;
            }

            if (!CloneTemplate(template, header, Menu.HeaderInfoKind))
                return;

            StripDonorScripts();

            _obj.SetActive(true);
            SetChildActive("Background_Field", true);

            Float();
            Deaden();
            Size(menu);
            Bind();
            SetIcon(icon);
            Refresh();

            Live.Add(this);
            menu.PlaceHeaderInfo(_obj);
        }

        /// <summary>Rewrites every card's text. Called when the page is shown.</summary>
        internal static void RefreshAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                HeaderInfo card = Live[i];

                if (card?._obj == null) { Live.RemoveAt(i); continue; }

                card.Refresh();
            }
        }

        /// <summary>
        /// VRChat's style pass switches the donor's plate graphics back on after the page shows
        /// (the box came back in the user's 10:52 screenshot with every graphic disabled at build).
        /// Polled while the page is up: anything that is not the text is switched off again. Only
        /// writes when something is on, so it never dirties the canvas on a quiet frame.
        /// </summary>
        internal static void KeepFloating()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                HeaderInfo card = Live[i];
                if (card?._obj == null) { Live.RemoveAt(i); continue; }
                if (!card._obj.activeInHierarchy) continue;
                try { card.Float(); } catch { }
            }
        }

        internal void Refresh()
        {
            string text = _provider();

            // The Ex type first: it is the one the header's own text uses, and setting its
            // localisation key is what stops the localiser writing the donor's caption back.
            if (_text != null)
            {
                _text.richText = true;
                _text._localizableString = ApiUtils.LocalizeString(text);
                _text.text = text;
            }

            if (_plain != null)
            {
                _plain.richText = true;
                _plain.text = text;
            }
        }

        /// <summary>
        /// Takes the plate out from behind the text, leaving the lines floating on the panel
        /// rather than sitting in a card of their own.
        /// </summary>
        /// <remarks>
        /// Infinium switches off a named list of plates. On 1921 the donor carries one more graphic
        /// than that list knows, and the card kept its box - so here every graphic under the clone
        /// goes except the text (which is a Graphic too, and lives inside Background_Field).
        /// </remarks>
        private void Float()
        {
            foreach (var graphic in _obj.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic == null) continue;
                if (graphic.TryCast<TMP_Text>() != null) continue;
                if (graphic.enabled) graphic.enabled = false;
            }
        }

        /// <summary>Takes the button out of the button: nothing here is meant to be clickable.</summary>
        private void Deaden()
        {
            foreach (var selectable in _obj.GetComponentsInChildren<Selectable>(true))
            {
                if (selectable == null) continue;

                selectable.interactable = false;
                selectable.enabled = false;
            }

            foreach (var tooltip in _obj.GetComponentsInChildren<ToolTip>(true))
                if (tooltip != null) tooltip.enabled = false;

            // A click that reaches the donor's own handler would open Discord's linking page, so the
            // patch is told this object is ours and does nothing.
            Patches.MenuTabClickPatch.Register(_obj, () => { });
        }

        /// <summary>Finds the text on the plate and lays it out for several lines.</summary>
        private void Bind()
        {
            Transform field = _obj.transform.Find("Background_Field/Text_FieldContent");
            var host = field != null ? field : _obj.transform;

            _text = host.GetComponent<TextMeshProUGUIEx>();
            _plain = _text != null ? null : host.GetComponent<TextMeshProUGUI>();

            if (_text == null && _plain == null)
            {
                _text = _obj.GetComponentInChildren<TextMeshProUGUIEx>(true);
                if (_text == null) _plain = _obj.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            TMP_Text text = _text != null ? _text : _plain;
            if (text == null)
            {
                Logger.Warn("[MainMenu, HeaderInfo] the header template has no text to write the build into.");
                return;
            }

            // The donor's layout drivers would keep re-seating the text at the plate's left edge
            // (it clipped there on 1921); with them off the seat below holds.
            try
            {
                foreach (var group in _obj.GetComponentsInChildren<LayoutGroup>(true)) if (group != null) group.enabled = false;
                var element = text.GetComponent<LayoutElement>(); if (element != null) element.enabled = false;
                var fitter = text.GetComponent<ContentSizeFitter>(); if (fitter != null) fitter.enabled = false;
            }
            catch { }

            // Filling the plate, at the seat measured off the real thing with the Lens gizmo. The
            // left edge sits slightly outside its parent, which is the donor's own inset being
            // cancelled out rather than a mistake.
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = TextSeatMin;
            rect.offsetMax = TextSeatMax;
            rect.localScale = Vector3.one;

            text.fontSize = FontSize;
            text.alignment = VRTool.ButtonApi.Compat.Align.Center;
            text.enableAutoSizing = false;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.lineSpacing = 6f;
        }

        /// <summary>An icon to the left of the lines, or none.</summary>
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
            image.enabled = true;
            image.sprite = icon;
            image.overrideSprite = icon;
            image.preserveAspect = true;
        }

        /// <summary>Two lines need a little more than a button's height.</summary>
        private void Size(Menu menu)
        {
            var rect = _obj.GetComponent<RectTransform>();
            if (rect == null) return;

            rect.sizeDelta = new Vector2(rect.sizeDelta.x, Menu.HeaderInfoHeight);
        }

        private const float FontSize = 20f;

        /// <summary>Where the lines sit on the plate, measured with the Lens gizmo on build 1886.</summary>
        private static readonly Vector2 TextSeatMin = new(-7f, 8f);
        private static readonly Vector2 TextSeatMax = new(-7f, -8f);
    }
}
