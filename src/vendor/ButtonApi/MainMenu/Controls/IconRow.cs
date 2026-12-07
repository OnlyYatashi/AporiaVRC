using System;
using Il2Cpp;
using Il2CppVRC.UI;
using UnityEngine;
using UnityEngine.UI;
using VRC.UI;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    /// <summary>
    /// A Main Menu row whose value is a row of icons, one of which is chosen.
    /// </summary>
    /// <remarks>
    /// The alternative to the cycle button, and it exists because a cycle button hides its own
    /// options. <see cref="EnumSetting"/> shows one value and steps to the next on click, so finding
    /// the setting you want means clicking blind through the others and the count is never visible -
    /// four options and five clicks feel identical until you have gone round twice. A row shows all
    /// of them at once, says which is on, and reaches any of them in one press.
    ///
    /// CLONED FROM VRCHAT'S BUTTON ROW, the same donor <see cref="ColourRow"/> uses. The first
    /// version of this was built from scratch, and it looked like it: a small plain label in a short
    /// row with no separator, sitting between VRChat's big bold titles like something pasted in
    /// from another program. The title, the row height, the divider under it and the tooltip
    /// binding are all things the donor already has right, and the only part that is genuinely ours
    /// is the strip of icons on the right - so that is the only part built here.
    ///
    /// Clicks are POLLED, not bound. Same reason as PresetStrip: this is several targets inside one
    /// row, and uGUI would want a Button and an event chain per cell, all of which VRChat's own
    /// input handling sits above. One rect test per press against a handful of rects is cheaper and
    /// has no donor to disagree with. See <see cref="Tick"/>.
    /// </remarks>
    internal class IconRow : UiElement
    {
        /// <summary>
        /// Sized against VRChat's own icon rows, a shade smaller.
        /// </summary>
        /// <remarks>
        /// The reference is VRChat's safety list - a ~30px glyph in a ~48px row - which is the size
        /// the rest of this menu reads at, so anything much off it looks like a mistake rather than
        /// a choice. The cell is the hit target, the glyph inside it is what you see, and with
        /// nothing drawn behind the glyph the two can sit close together.
        /// </remarks>
        private const float CellW = 34f;
        private const float CellH = 34f;
        private const float GlyphInset = 2f;
        private const float Gap = 12f;
        private const float EdgePad = 14f;

        protected override bool FitsLabelToRow => true;

        /// <summary>One icon on screen, and which value it stands for.</summary>
        private sealed class Cell
        {
            internal RectTransform Rect;
            internal Image Glyph;
            internal int Index;

            /// <summary>The icon this cell wants, kept so an unresolved one can be retried.</summary>
            internal string Icon;

            /// <summary>The letter drawn while no sprite has been found. Hidden once one is.</summary>
            internal TextMeshProUGUI Fallback;
        }

        private readonly System.Collections.Generic.List<Cell> _cells = new();

        /// <summary>The cell the pointer is over, or -1. Drives the hover glow.</summary>
        private int _hover = -1;

        private Action<int> _set;
        private int _index;

        /// <summary>Whether the button was down last frame, so a press fires once and not per frame.</summary>
        private bool _wasDown;

        /// <summary>Whether any cell is still showing a letter instead of its icon.</summary>
        private bool _pending = true;

        /// <summary>When the row was built, so a miss can be told apart from a slow load.</summary>
        private float _builtAt;

        /// <summary>Whether the unresolved names have been reported. Once per row, ever.</summary>
        private bool _reported;

        /// <summary>
        /// How long an icon gets to turn up before its name is reported as probably wrong.
        /// </summary>
        /// <remarks>
        /// THE INSTRUMENT THIS ROW WAS MISSING. Six names chosen off the texture dump never resolved
        /// as sprites, and the only way that was found out was by reading fallback letters off
        /// screenshots after a deploy - one row per screenshot, one build per round. A miss that is
        /// still a miss half a minute after the menu was built is not a slow load; it is a name the
        /// game does not serve, and the log should say so by name before anybody has to look.
        /// </remarks>
        private const float ReportAfter = 30f;

        internal IconRow(Category category, IconRowOptions options)
        {
            category?.PrepareForNextControl();
            Initialize(category?.GetPlacementTransform(), options);
        }

        /// <summary>Shows a new selection without running the callback.</summary>
        internal void SetIndex(int index)
        {
            _index = index;
            Repaint();
        }

        private void Initialize(Transform parent, IconRowOptions options)
        {
            if (options?.Icons == null || options.Icons.Length == 0)
            {
                Logger.Error("[IconRow] No icons given for " + (options?.Label ?? "?") + ".");
                return;
            }

            if (!CloneTemplate(ApiUtils.GetMMButton(), parent, "IconRow"))
            {
                Logger.Error("[IconRow] Could not clone the MM button row.");
                return;
            }

            _set = options.OnValueChanged;
            _index = Mathf.Clamp(options.CurrentIndex, 0, options.Icons.Length - 1);
            _builtAt = Time.unscaledTime;

            ActivateClone();
            SetChildActive("RightItemContainer", true);

            // The donor's own button is switched off rather than flattened. ColourRow keeps its
            // cell because the cell IS its click target; here the icons are the targets and the
            // donor's button would only ever be something the pointer could land on by mistake.
            SetChildActive("RightItemContainer/Cell_MM_Button", false);

            // ⚠ THE BUTTON DONOR DOES NOT USE LeftItemContainer. Its caption lives under
            // TitleMainContainer/TitlesContainer, with a Subtitle beside the Title and a "↳"
            // SubElementIndicator next to both. The first cut of this row used the switch donor's
            // paths, and every one of them was a silent no-op: the label never applied, so the row
            // kept its placeholder caption and read "Subtitle / Title" with an arrow in front of it,
            // on every page it was used on. Both extra pieces are hidden by their real paths, and the
            // title is found by FindTitle, which knows both donors' layouts.
            SetChildActive("TitleMainContainer/SubElementIndicator", false);
            SetChildActive("TitleMainContainer/TitlesContainer/Subtitle", false);

            _text = FindTitle(_obj.transform, null);
            _toolTips = _obj.GetComponents<ToolTip>();

            // No label when the caller sent none - the category heading already says it. The
            // donor's Title OBJECT is hidden, not just its text: an empty caption would still hold
            // its height and leave a blank left half on the row.
            bool labelled = !string.IsNullOrEmpty(options.Label);
            if (labelled) ApplyLabel(options.Label);
            else if (_text != null) _text.gameObject.SetActive(false);

            ApplyTooltips(options.Tooltip);

            Transform right = _obj.transform.Find("RightItemContainer") ?? _obj.transform;
            RectTransform holder = MakeHolder(right, options.Icons.Length);

            // Laid out from the RIGHT edge, which is where VRChat's own settings put the value half
            // of a row. Anchoring to the right edge needs no width: that is what an anchor is for.
            for (int i = 0; i < options.Icons.Length; i++)
            {
                float x = -(EdgePad + (options.Icons.Length - 1 - i) * (CellW + Gap));
                Add(holder, x, i, options.Icons[i],
                    options.Values != null && i < options.Values.Length ? options.Values[i] : null);
            }

            Repaint();
        }

        /// <summary>
        /// One object under the donor's right-hand container to hang the cells off.
        /// </summary>
        /// <remarks>
        /// Not the cells straight into the container. Whether that container runs a layout group
        /// differs between VRChat builds, and a layout group repositions every child it finds - so
        /// cells placed there directly would be laid out by it on one build and sit where they were
        /// put on another. A single holder carrying a LayoutElement answers both: a layout group
        /// sizes it as one item of a declared width, and without one the anchors below do the job.
        /// </remarks>
        private RectTransform MakeHolder(Transform parent, int count)
        {
            var obj = new GameObject("Icons");
            obj.transform.SetParent(parent, false);

            float width = EdgePad + count * CellW + (count - 1) * Gap;

            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = Vector2.zero;

            var layout = obj.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.minWidth = width;
            layout.flexibleWidth = 0f;

            return rect;
        }

        private void Add(RectTransform holder, float x, int index, string icon, string label)
        {
            var obj = new GameObject("Icon");
            obj.transform.SetParent(holder, false);

            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(CellW, CellH);
            rect.anchoredPosition = new Vector2(x, 0f);

            // NOTHING IS DRAWN BEHIND THE ICON. A lit plate under the chosen one made the row look
            // like a strip of buttons rather than a set of icons - the plate was the loudest thing
            // in it. State is carried by the glyph's own brightness.
            //
            // The Image still exists because it is the HIT TARGET: a transparent graphic is a
            // raycast target, a missing one is not, and both the click poll and VRChat's tooltip
            // want something here to point at. Fully transparent, never repainted.
            var backing = obj.AddComponent<Image>();
            backing.color = new Color(0f, 0f, 0f, 0f);
            backing.raycastTarget = true;

            // A real uGUI Button on the cell, bound the way every cloned row is bound, so VRChat's
            // laser can press it. The poll in Tick reads the mouse, and a headset has no mouse - which
            // is why these icons could be hovered in VR (the tooltip is VRChat's own) but never pressed.
            // Both paths land in Choose, which ignores a re-press of the current icon, so a desktop
            // click reaching it twice changes nothing.
            try
            {
                int chosen = index;
                var button = obj.AddComponent<UnityEngine.UI.Button>();
                button.transition = UnityEngine.UI.Selectable.Transition.None;
                button.targetGraphic = backing;
                button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                VRTool.ButtonApi.Compat.ClickPlate.Bind(button, () => Choose(chosen));
                VRTool.ButtonApi.Patches.MenuTabClickPatch.Register(obj, () => Choose(chosen));
            }
            catch (Exception ex)
            {
                Logger.Warn("[IconRow] could not make a cell pressable: " + ex.Message);
            }

            // VRChat's OWN tooltip - the bar along the bottom of the Main Menu, where every other
            // row in this menu puts its explanation. The component brings its own OnPointerEnter,
            // so nothing here detects the hover for it; it just needs a raycast target to sit on.
            try
            {
                var tip = obj.AddComponent<ToolTip>();
                if (tip != null && !string.IsNullOrEmpty(label))
                {
                    var localized = ApiUtils.LocalizeString(label);
                    tip._localizableString = localized;
                    tip._alternateLocalizableString = localized;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("[IconRow] could not attach a tooltip: " + ex.Message);
            }

            var glyphObj = new GameObject("Glyph");
            glyphObj.transform.SetParent(rect, false);

            var glyphRect = glyphObj.AddComponent<RectTransform>();
            glyphRect.anchorMin = new Vector2(0f, 0f);
            glyphRect.anchorMax = new Vector2(1f, 1f);
            glyphRect.offsetMin = new Vector2(GlyphInset, GlyphInset);
            glyphRect.offsetMax = new Vector2(-GlyphInset, -GlyphInset);

            var glyph = glyphObj.AddComponent<Image>();
            glyph.raycastTarget = false;
            glyph.preserveAspect = true;

            // VRChat's own art first, ours only if the game has not got it. See VrcIcons.
            Sprite art = VrcIcons.Find(icon) ?? SpriteApi.Load(icon);

            var cell = new Cell { Rect = rect, Glyph = glyph, Index = index, Icon = icon };

            if (art != null)
            {
                glyph.sprite = art;
            }
            else
            {
                // A MISSING ICON MUST NOT BECOME AN INVISIBLE BUTTON. An Image with no sprite draws
                // nothing, so an unresolved name would leave a cell that is still clickable and
                // still changes the setting while showing the user an empty gap. The first letter of
                // the value is a poor icon but an honest one.
                //
                // Usually TEMPORARY rather than wrong: the menu is built before most of VRChat's UI
                // art is in memory, so a name that misses here often resolves a moment later - see
                // Resolve, which swaps the letter back out for the picture.
                glyph.enabled = false;

                cell.Fallback = MenuFont.Make(rect, 16f, VRTool.ButtonApi.Compat.Align.Center);
                if (cell.Fallback != null)
                    cell.Fallback.text = string.IsNullOrEmpty(label) ? "?" : label.Substring(0, 1).ToUpperInvariant();
            }

            _cells.Add(cell);
        }

        /// <summary>
        /// Tints every glyph for the current selection and hover.
        /// </summary>
        /// <remarks>
        /// THE GLYPH CARRIES ALL THREE STATES, because it is the only thing drawn. Chosen is the
        /// theme colour at full strength, hovered is most of the way there so pointing at one tells
        /// you it is live before you commit, and the rest sit back far enough to read as off without
        /// disappearing.
        /// </remarks>
        private void Repaint()
        {
            Color theme = MenuTheme.Vibrant;

            foreach (Cell cell in _cells)
            {
                if (cell.Glyph == null) continue;

                bool on = cell.Index == _index;
                bool lit = cell.Index == _hover;

                cell.Glyph.color = on
                    ? new Color(theme.r, theme.g, theme.b, 1f)
                    : lit
                        ? new Color(theme.r, theme.g, theme.b, 0.80f)
                        : new Color(theme.r, theme.g, theme.b, 0.30f);
            }
        }

        /// <summary>
        /// Tries again for any icon that was not in memory when the row was built.
        /// </summary>
        /// <remarks>
        /// The menu is built once, early, and VRChat loads its UI art with whatever needs it - so at
        /// build time a good half of these names genuinely are not in memory yet and the row comes up
        /// as letters. Without this they would STAY letters for the rest of the session, which is
        /// the sort of bug that looks exactly like a wrong icon name and is not one.
        ///
        /// VrcIcons paces its own rescans, so calling this per frame while something is outstanding
        /// costs a dictionary miss and nothing else. Once every cell has a picture the flag goes
        /// down and it costs one bool.
        /// </remarks>
        private void Resolve()
        {
            bool outstanding = false;

            foreach (Cell cell in _cells)
            {
                if (cell.Glyph == null || cell.Glyph.sprite != null) continue;

                Sprite art = VrcIcons.Find(cell.Icon);
                if (art == null) { outstanding = true; continue; }

                cell.Glyph.sprite = art;
                cell.Glyph.enabled = true;

                if (cell.Fallback != null)
                {
                    cell.Fallback.gameObject.SetActive(false);
                    cell.Fallback = null;
                }
            }

            _pending = outstanding;

            // Repainted because the glyph that just appeared has the colour it was built with, not
            // the one the current selection calls for.
            if (!outstanding) Repaint();

            // Still missing well after the menu came up: name them, once, so the next log answers
            // "which icon names are wrong" without a screenshot.
            if (outstanding && !_reported && Time.unscaledTime - _builtAt > ReportAfter)
            {
                _reported = true;

                var missing = new System.Text.StringBuilder();
                foreach (Cell cell in _cells)
                {
                    if (cell.Glyph == null || cell.Glyph.sprite != null) continue;
                    if (missing.Length > 0) missing.Append(", ");
                    missing.Append(cell.Icon);
                }

                Logger.Warn("[IconRow] \"" + (_text != null ? _text.text : "?")
                    + "\": no sprite for " + missing + " after " + ReportAfter + "s - probably not a sprite name.");
            }
        }

        /// <summary>
        /// Works out which cell the pointer is over, for the hover glow.
        /// </summary>
        /// <remarks>
        /// Polled from the same tick as the click, because it is the same question - the rect test
        /// is already being done. Repainted only when the hovered cell CHANGES; writing four colours
        /// per frame for a row that is not moving costs nothing here and real money once a page has
        /// twenty of them.
        /// </remarks>
        private void Hover(Vector2 aim, Camera camera)
        {
            int over = -1;

            foreach (Cell cell in _cells)
            {
                if (cell.Rect == null || !Inside(cell.Rect, aim, camera)) continue;

                over = cell.Index;
                break;
            }

            if (over == _hover) return;

            _hover = over;
            Repaint();
        }

        /// <summary>
        /// One frame of pointing. Fires on the press, once.
        /// </summary>
        /// <remarks>
        /// On the press rather than the release, matching PresetStrip: a release can land somewhere
        /// else after the pointer has drifted, and every setting behind one of these is instant and
        /// reversible.
        /// </remarks>
        internal void Tick()
        {
            if (_obj == null || !_obj.activeInHierarchy) return;

            if (_pending) Resolve();

            bool down = Input.GetMouseButton(0);

            bool pressed = down && !_wasDown;
            _wasDown = down;

            if (!PanelPointer.Free)
            {
                // The pointer has been taken by something else - a drag, a modal. Drop the hover so
                // the row is not left glowing under a menu that has moved on.
                if (_hover != -1) { _hover = -1; Repaint(); }
                return;
            }

            Camera camera = PanelPointer.Cam();
            if (camera == null) return;

            Vector2 aim = PanelPointer.Aim();

            Hover(aim, camera);

            if (!pressed) return;

            foreach (Cell cell in _cells)
            {
                if (cell.Rect == null || !Inside(cell.Rect, aim, camera)) continue;

                Choose(cell.Index);
                return;
            }
        }

        /// <summary>Selects an icon, from either the mouse poll or a uGUI click. A re-press of the current one is nothing.</summary>
        private void Choose(int index)
        {
            if (index == _index) return;

            _index = index;
            Repaint();
            _set?.Invoke(_index);
        }

        private static bool Inside(RectTransform rect, Vector2 screen, Camera camera) =>
            rect != null
            && RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, camera, out Vector2 local)
            && rect.rect.Contains(local);
    }

    internal class IconRowOptions
    {
        internal string Label = "Infinium Option";
        internal string Tooltip = "Infinium Tooltip";

        /// <summary>Icon names, one per value, in the same order as <see cref="Values"/>.</summary>
        internal string[] Icons = Array.Empty<string>();

        /// <summary>The value names. Used for the tooltip, the fallback letter and the Quick Menu copy.</summary>
        internal string[] Values = Array.Empty<string>();

        internal int CurrentIndex = 0;
        internal Action<int> OnValueChanged;
    }
}
