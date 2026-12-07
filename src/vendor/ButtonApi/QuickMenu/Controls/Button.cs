using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
using Il2CppVRC.UI;
using VRC.UI;

namespace VRTool.ButtonApi.QuickMenu
{
    internal enum ButtonStyle
    {
        Icon,
        Text,
        Half,
        Toggle
    }

    internal class Button : UiElement
    {
        protected ButtonOptions _options;
        protected ImageEx _image;
        protected ImageEx _background;
        protected UnityEngine.UI.Button _btn;
        protected VRCButtonHandle VrcBtn;
        protected bool _currentState;

        internal Button(Container container, ButtonOptions options)
            => Initialize(container.GetPlacementTransform(), options);

        internal Button(Transform parent, ButtonOptions options)
            => Initialize(parent, options);

        internal void SetInteractable(bool interactable)
        {
            if (_btn != null)
                _btn.interactable = interactable;
            if (VrcBtn != null)
                VrcBtn.interactable = interactable;
            if (_obj == null)
                return;

            _obj.SetActive(false);
            _obj.SetActive(true);
        }

        internal bool GetCurrentState() => _currentState;

        internal void SetState(bool newState, bool shouldInvoke = false)
        {
            _currentState = newState;
            ApplyToggleIcon(newState);
            PopupHelper.HudMessage(_options.Label, newState ? "Activated" : "Deactivated");

            if (!shouldInvoke)
                return;

            InvokeToggle(newState);
        }

        private void Initialize(Transform parent, ButtonOptions options)
        {
            options ??= new ButtonOptions();
            var style = options.Style;
            var kind = style switch
            {
                ButtonStyle.Half => "Half-Button",
                ButtonStyle.Text => "Text-Button",
                ButtonStyle.Toggle => "Toggle-Button",
                _ => "Single-Button"
            };

            // A half button comes from VRChat's own half button - the Live Now quick link - and
            // everything else from the square tile.
            GameObject template = style == ButtonStyle.Half
                ? ApiUtils.GetQMHalfButton() ?? ApiUtils.GetQMSingleButton()
                : ApiUtils.GetQMSingleButton();

            if (!CloneTemplate(template, parent, kind))
                return;

            DestroyHomeButton();
            _btn = _obj.GetComponent<UnityEngine.UI.Button>();
            VrcBtn = _obj.GetComponent<VRCButtonHandle>();
            _background = _obj.transform.Find("Background")?.GetComponent<ImageEx>();
            _image = ResolveIcon();
            CacheLabelAndTooltips();

            if (style == ButtonStyle.Toggle)
                _obj.transform.SetAsFirstSibling();

            if (style == ButtonStyle.Half)
                ApplyHalfLayout();
            else if (style == ButtonStyle.Text)
                ApplyTextLayout();
            else
                _bgSprite = SpriteHelper.LoadSpriteFromAppdata("ButtonGlow.png");

            _currentState = options.DefaultState;
            UpdateOptions(options);
        }

        private void ApplyTextLayout()
        {
            _bgSprite = SpriteHelper.LoadSpriteFromAppdata("ButtonGlow.png");
            _image?.gameObject.SetActive(false);
            if (_text != null)
                _text.fontSize = 30;
        }

        // Where the art and the caption sit on a half button. The distances from the left edge are
        // measured off the real thing with the Lens gizmo; the vertical is the row's middle line
        // rather than the measured offset, so a taller cell centres them instead of leaving them
        // high. Anchored left-middle for the same reason the x is an offset: the cell's size is the
        // grid's to decide.
        private static readonly Vector2 HalfIconSeat = new Vector2(66.902f, 0f);
        private static readonly Vector2 HalfIconSize = new Vector2(72f, 72f);
        private static readonly Vector2 HalfTextSeat = new Vector2(233.4f, 0f);
        private static readonly Vector2 HalfTextSize = new Vector2(200f, 0f);

        /// <summary>
        /// The wide, short button: art on the left, label beside it.
        /// </summary>
        /// <remarks>
        /// The plate comes from the client's own home screen - MenuTheme's button art, through the
        /// same call the launchpad quick links go through - so these match the buttons on the front
        /// page rather than wearing the donor's bare Live Now plate.
        ///
        /// The art goes at the left and the caption beside it, at the seats measured off the real
        /// thing. The donor arranges its own art above its caption with a layout group, and that is
        /// why writing these rects did nothing the first time: the group put everything back on the
        /// next layout pass. So the group goes first.
        ///
        /// Nothing here makes the button short. The cell does that, and the plate fills the cell, so
        /// the height is the grid's business and the proportions stay right at any width.
        /// </remarks>
        private void ApplyHalfLayout()
        {
            // The donor is shown only when somebody is live, and carries the script that decides
            // that - along with whatever else writes its caption.
            StripDonorScripts();
            _obj.SetActive(true);
            SetChildActive("Background", true);
            SetChildActive("Icons", true);
            SetChildActive("Icons/Icon", true);

            int stopped = StopLayout();
            LogHalfTemplate(stopped);

            VRTool.ButtonApi.Compat.MenuTheme.SkinButton(_obj.transform);

            var icons = _obj.transform.Find("Icons")?.GetComponent<RectTransform>();
            if (icons != null)
            {
                icons.anchorMin = new Vector2(0f, 0.5f);
                icons.anchorMax = new Vector2(0f, 0.5f);
                icons.pivot = new Vector2(0.5f, 0.5f);
                icons.anchoredPosition = HalfIconSeat;
                icons.sizeDelta = HalfIconSize;
                icons.localScale = Vector3.one;
            }

            // Stretched to the container above, so the icon is that box and nothing else decides it.
            var icon = _image != null ? _image.rectTransform : null;
            if (icon != null)
            {
                icon.anchorMin = Vector2.zero;
                icon.anchorMax = Vector2.one;
                icon.offsetMin = Vector2.zero;
                icon.offsetMax = Vector2.zero;
                icon.localScale = Vector3.one;
            }

            // The parent, where there is one: the caption sits in a layout group inside it, and
            // moving the group is what keeps that layout intact.
            Transform host = _obj.transform.Find("TextLayoutParent") ?? _text?.transform;
            var text = host != null ? host.GetComponent<RectTransform>() : null;
            if (text != null)
            {
                text.anchorMin = new Vector2(0f, 0.5f);
                text.anchorMax = new Vector2(0f, 0.5f);
                text.pivot = new Vector2(0.5f, 0.5f);
                text.anchoredPosition = HalfTextSeat;
                text.sizeDelta = HalfTextSize;
                text.localScale = Vector3.one;
            }

            if (_text != null)
            {
                _text.fontSize = 24;
                _text.alignment = VRTool.ButtonApi.Compat.Align.Left;

                // One line, running on if it must: the caption's box has no height of its own here,
                // so there is nothing for wrapping or an ellipsis to measure against.
                _text.enableWordWrapping = false;
                _text.overflowMode = TextOverflowModes.Overflow;
            }
        }

        /// <summary>
        /// Switches off whatever would lay this button out for itself, and says how much it found.
        /// </summary>
        /// <remarks>
        /// The same move the launchpad makes with its quick-link grid: let the donor's layout be,
        /// then switch it off and place things by hand. A layout group silently owns every rect
        /// under it, so a position written while it is running lasts until the end of the frame.
        /// </remarks>
        private int StopLayout()
        {
            int stopped = 0;

            foreach (var group in _obj.GetComponents<LayoutGroup>())
            {
                if (group == null || !group.enabled) continue;

                group.enabled = false;
                stopped++;
            }

            foreach (var fitter in _obj.GetComponents<ContentSizeFitter>())
            {
                if (fitter == null || !fitter.enabled) continue;

                fitter.enabled = false;
                stopped++;
            }

            return stopped;
        }

        private static bool _loggedHalf;

        /// <summary>
        /// Writes the half-button donor's own children out once.
        /// </summary>
        /// <remarks>
        /// The layout above assumes this donor keeps its art in Icons/Icon and its caption in
        /// TextLayoutParent, which is how every other quick link is built. If Live Now is built
        /// differently, this is the line that says so - a control that came out looking wrong is
        /// otherwise indistinguishable from one whose pieces were never found.
        /// </remarks>
        private void LogHalfTemplate(int layoutsStopped)
        {
            if (_loggedHalf) return;
            _loggedHalf = true;

            try
            {
                var names = new List<string>();
                foreach (var child in _obj.GetComponentsInChildren<Transform>(true))
                    if (child != null && child != _obj.transform) names.Add(child.name);

                Logger.Info($"[ui] half button donor: {layoutsStopped} layout driver(s) switched off, "
                          + "children " + string.Join(", ", names));
            }
            catch { }
        }

        internal void UpdateOptions(ButtonOptions options)
        {
            _options = options ?? new ButtonOptions();

            // Registered with the click patch as well as bound, the same way the Main Menu button, the
            // enum and the sidebar item already are. A clone arrives wired to its donor cell's job, and
            // that wiring lives on VRCButtonHandle, so binding onClick alone left it in place: every
            // click also ran VRChat's own handler against context our copy does not have. A few presses
            // of the Preview/List/Media BG buttons was enough to leave QuickMenu.OnEnable throwing on
            // every open, so the menu would not come back until the game restarted. A button with no
            // action still registers a no-op, so its donor's job is blocked all the same.
            if (_options.Style == ButtonStyle.Toggle)
            {
                BindClick(_btn, HandleToggle);
                VRTool.ButtonApi.Patches.MenuTabClickPatch.Register(_obj, HandleToggle);
                ApplyToggleIcon(_currentState);
            }
            else
            {
                Action click = _options.OnClickAction ?? (() => { });

                BindClick(_btn, click);
                VRTool.ButtonApi.Patches.MenuTabClickPatch.Register(_obj, click);

                // ApplyIcon, not ApplySprite. ApplySprite returns early on a null icon, which left
                // the clone wearing the donor's - and that is where the row of camera icons on the
                // user menu came from. Null has to mean none.
                if (_options.Style == ButtonStyle.Icon || _options.Style == ButtonStyle.Half)
                    ApplyIcon(_options.Icon);
            }

            ApplyBackgroundSprite();
            ApplyLabel(_options.Label);
            ApplyTooltips(_options.Tooltip);
            if (_btn != null)
                _btn.interactable = _options.Interactable;
            if (VrcBtn != null)
                VrcBtn.interactable = _options.Interactable;
        }

        private void HandleToggle()
        {
            _currentState = !_currentState;
            ApplyToggleIcon(_currentState);
            InvokeToggle(_currentState);
        }

        private void ApplyToggleIcon(bool on)
        {
            ApplySprite(_image, on ? ApiUtils.GetOnSprite() : ApiUtils.GetOffSprite());
        }

        private void InvokeToggle(bool on)
        {
            if (on)
                _options.OnEnabledAction?.Invoke();
            else
                _options.OnDisabledAction?.Invoke();
        }
    }

    internal class ButtonOptions
    {
        internal string Label = "Infinium Button";
        internal string Tooltip = "Infinium Tooltip";
        internal Action OnClickAction;
        internal Sprite Icon;
        internal bool Interactable = true;
        internal ButtonStyle Style = ButtonStyle.Icon;
        internal bool DefaultState = false;
        internal Action OnEnabledAction;
        internal Action OnDisabledAction;
    }
}
