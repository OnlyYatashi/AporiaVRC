using Il2Cpp;
using Il2CppVRC.UI;
using VRC.UI.Core.Styles;
using VRTool.ButtonApi.Patches;
using UnityEngine;
using VRC.UI;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    /// <summary>
    /// One more round icon in the Main Menu's top row, beside VRChat's own.
    /// </summary>
    /// <remarks>
    /// The row is Panel_MM_Header/Content/HeaderRight and it holds Button_Search, Notification,
    /// Calendar, Inventory, Safety, Help, Settings and the wallet cell. Each of those is the same
    /// shape - a transform with a Background and an Icon under it - so ours is one of them cloned
    /// with a different sprite, which is why it lines up and themes itself without any layout work.
    ///
    /// NO Button COMPONENT ON IT. VRChat's header icons carry a Selectable and their click arrives
    /// through the event system rather than through UnityEngine.UI.Button, so the click is taken
    /// with MenuTabClickPatch the way every other cloned control in this API does it. Registering
    /// is not optional: without it the DONOR's action runs, and the donor here opens VRChat's
    /// settings page.
    ///
    /// Placed before the wallet cell rather than at the end. The wallet is anchored hard right and
    /// reads as part of the window chrome; dropping something after it looks like a mistake.
    /// </remarks>
    internal class HeaderIcon : UiElement
    {
        private HeaderIconOptions _options;
        private ImageEx _icon;
        private GameObject _background;

        private StyleElement _style;

        /// <summary>The mask a quiet header icon wears, and the same with the selected bit set.</summary>
        private long _restMask = 4;
        private long _litMask = 36;

        /// <summary>The difference between a quiet icon's mask and the open page's, from the dump.</summary>
        private const long SelectedBit = 32;

        /// <summary>Whether the icon is currently showing as the open page.</summary>
        private bool _lit;

        internal HeaderIcon(HeaderIconOptions options) => Initialize(options);

        /// <summary>Swaps the icon without rebuilding the row.</summary>
        internal void SetIcon(Sprite sprite)
        {
            if (_options != null) _options.Icon = sprite;
            ApplySprite(_icon, sprite);
        }

        private void Initialize(HeaderIconOptions options)
        {
            GameObject row = ApiUtils.GetMMHeaderRow();
            GameObject donor = ApiUtils.GetMMHeaderButton();

            if (row == null || donor == null)
            {
                Logger.Error("[HeaderIcon] The Main Menu header row was not found.");
                return;
            }

            if (!CloneTemplate(donor, row.transform, "HeaderIcon"))
            {
                Logger.Error("[HeaderIcon] Could not clone the header button.");
                return;
            }

            // NOT ActivateClone(), and only the root.
            //
            // ActivateClone switches on every child recursively, and on a header button one of
            // those children is Background - the highlight plate. Turning it on with everything
            // else left the icon permanently lit, which looked like it was somehow linked to
            // VRChat's Settings icon.
            //
            // Background and Icon are then left exactly as the clone arrived. StyleElement draws
            // both, and every attempt to help it - forcing them on, forcing them off, mirroring the
            // donor - cost either the hover or the highlight.
            _obj.SetActive(true);

            _background = _obj.transform.Find("Background")?.gameObject;
            _icon = _obj.transform.Find("Icon")?.GetComponent<ImageEx>() ?? ResolveIcon();

            Rest(row.transform);
            _toolTips = _obj.GetComponents<ToolTip>();

            // The donor is VRChat's settings icon and its own handler is still on the clone, so the
            // click has to be taken over rather than added to.
            StripDonorScripts();
            MenuTabClickPatch.Register(_obj, () => _options?.OnClick?.Invoke());

            Place(row.transform);

            UpdateOptions(options);
        }

        /// <summary>
        /// Lights the icon while its menu is the page on screen, and darkens it otherwise.
        /// </summary>
        /// <remarks>
        /// Polled rather than pushed, because the page can change without us: VRChat's own header
        /// icons, the tabs along the bottom and the back button all move it, and none of them are
        /// going to tell us. Two null-checked reads a frame is cheaper than hooking every one of
        /// those and getting the list wrong.
        ///
        /// This is the other half of the double-highlight fix. Switching Background on at build
        /// time lit the icon permanently; leaving it off never lit it at all, which is what the
        /// first correction did. The state belongs to the page, so it is read from the page.
        /// </remarks>
        internal void Sync()
        {
            if (_obj == null || _icon == null || _options?.Watch == null) return;

            bool current;

            try
            {
                // Compared by NATIVE POINTER, not with ==.
                //
                // Both sides are Il2Cpp interop wrappers, and asking for the same page twice can
                // hand back two different managed objects around one native instance - so == is
                // false for a page that genuinely is the one on screen. That is why the icon never
                // lit: the check was right and the comparison was not.
                var shown = ApiUtils.MSC_MM?.field_Private_IUIPage_0;
                var mine = _options.Watch.GetUIPageExt();
                current = shown != null && mine != null
                    && shown.Pointer == mine.Pointer;

                // A menu's sections are pages of their own, so opening "Ranks" makes the live page
                // a child of ours rather than ours. VRChat's gear stays lit all the way through its
                // sub-pages and this should behave the same, so anything under our page counts.
                if (!current) current = Owns(shown);
            }
            catch { return; }

            // ONE BIT, not the whole mask. This is what was eating the hover.
            //
            // The mask is not just "selected" - StyleElement puts hover and whatever else it tracks
            // in there too. Writing the whole value every frame meant that the instant a hover bit
            // appeared it differed from what we wanted, so we stamped our value back over it and
            // the hover never survived long enough to draw. The correction count climbing while
            // nothing was being clicked is exactly that fight.
            //
            // Selection is ours; every other bit belongs to VRChat and passes straight through.
            long live = _style != null ? _style.field_Private_Int64_0 : _restMask;

            long want = current ? (live | SelectedBit) : (live & ~SelectedBit);

            // Re-asserted against what the mask ACTUALLY is, every frame, instead of being written
            // once when our own answer changes. This is the double-click bug.
            //
            // VRChat restyles this row itself at moments it does not announce - clicking a page
            // that is already open is one of them - so a value we set and then stopped looking at
            // got overwritten and STAYED overwritten: our answer had not changed, so nothing
            // triggered a rewrite. Double-clicking Settings left ours lit, double-clicking ours
            // left it dark, and both were the same cause.
            //
            // Comparing the live field makes it self-healing - whatever stamps on it, the next
            // frame puts it back. One field read a frame at rest; the repaint only runs on drift.
            //
            // Moves the STATE and lets VRChat draw the consequences rather than painting the icon
            // ourselves: what a header icon looks like is a function of the theme AND the state,
            // and only one of those is ours to know.
            if (_style != null && live != want) Wear(want);

            _lit = current;

            // Background is NOT touched here, and that is the fix for the missing hover.
            //
            // It is the rounded plate behind the glyph, and StyleElement owns it: that plate is
            // what VRChat draws for hover as well as for selection. Switching the object off to
            // un-highlight took the hover with it, because a disabled object cannot be tinted back
            // into view. Setting the state and leaving the drawing alone is the whole lesson of
            // this control.
        }

        /// <summary>
        /// Puts the icon into one of VRChat's style states and makes it actually repaint.
        /// </summary>
        /// <remarks>
        /// The repaint is the whole trick, and its absence is what made the last attempt look
        /// fixed while doing nothing. StyleElement applies a style when something tells it to, not
        /// by watching its own field - so writing the mask changed the number and left the pixels
        /// alone, and the clone simply kept wearing the look it was instantiated with. Settings was
        /// open when it was cloned, so that look was "selected", which is exactly why it appeared
        /// right on our own page and wrong on every other.
        ///
        /// Toggling enabled is the blunt way to make a Unity component re-run its setup, and it is
        /// the only lever here that does not need a method name out of an obfuscated type. It costs
        /// nothing: this runs when the state changes, not per frame.
        /// </remarks>
        private void Wear(long mask)
        {
            if (_style == null) return;

            try
            {
                // The field, and nothing else. No enabled toggle.
                //
                // Toggling it was how this forced a repaint back when the element was bound to the
                // donor's Selectable and therefore inert - but disabling a component makes it
                // re-initialise, and what it forgets on the way back is that the pointer is
                // currently inside it. So clicking the icon WHILE hovering wiped the hover, which
                // is the last thing that looked wrong here.
                //
                // It is not needed any more. With the Selectable bound to our own, StyleElement is
                // actively drawing this button every frame - that is what makes the hover work at
                // all - so it reads the bit on its own.
                _style.field_Private_Int64_0 = mask;
            }
            catch { }
        }

        /// <summary>Whether the page on screen lives inside the menu this icon watches.</summary>
        private bool Owns(IUIPage shown)
        {
            try
            {
                GameObject root = _options?.Watch?.GetGameObject();
                var page = shown?.TryCast<UIPage>();

                if (root == null || page == null) return false;

                return page.transform.IsChildOf(root.transform);
            }
            catch { return false; }
        }

        /// <summary>The menu's own accent, so the icon lights in whatever colour VRChat is themed.</summary>
        private static Color Accent()
        {
            try { return VRTool.ButtonApi.Compat.MenuTheme.Vibrant; }
            catch { return Color.white; }
        }

        /// <summary>
        /// Learns the unselected state mask from a sibling, and starts the clone in it.
        /// </summary>
        /// <remarks>
        /// StyleElement carries the whole look of a header icon - its colour under the current
        /// theme, its hover, its selected tint - in one state mask. Two of VRChat's icons dumped
        /// side by side were identical in every field but that one: Search read 4 and Settings, the
        /// page that was open at the time, read 36. Selection is a bit in it.
        ///
        /// Our clone therefore arrived carrying Settings' 36 and was permanently lit. That is the
        /// bug this file has now chased twice. Switching StyleElement off silenced it and broke the
        /// two things StyleElement was doing correctly - the icon stopped following the theme, so it
        /// stayed white when the menu went red, and it lost its hover.
        ///
        /// Read from Search rather than the donor, because the donor is Settings and Settings is
        /// selected often; sampling it at the wrong moment would teach us "selected" as the resting
        /// state and the icon would never look off.
        /// </remarks>
        private void Rest(Transform row)
        {
            _style = _obj.GetComponent<StyleElement>();

            // Point the style at OUR selectable, the way UiTab.Bind does for the tabs.
            //
            // This is the bug the whole control has been chasing. A StyleElement decides what to
            // draw from the Selectable in field_Private_Selectable_0, and on VRChat's own header
            // buttons that field points at the button itself. A clone can arrive with it still
            // aimed at the DONOR - so ours was reading the gear's state, and faithfully drawing
            // whatever the gear was doing. Every symptom follows from that: the gear lights and we
            // light with it, double-clicking the gear re-stamps us, and no amount of writing our
            // own mask survives the next time the style recomputes from the gear.
            //
            // The tabs never had this problem because UiTab.Bind rebinds the field. Same fix.
            var mine = _obj.GetComponent<UnityEngine.UI.Selectable>();
            if (_style != null && mine != null) _style.field_Private_Selectable_0 = mine;

            StyleElement sibling = row.Find("Button_Search")?.GetComponent<StyleElement>()
                ?? row.Find("Button_Calendar")?.GetComponent<StyleElement>();

            if (sibling != null) _restMask = sibling.field_Private_Int64_0;

            // The bit that differed between the open page's icon and a quiet one. Derived rather
            // than hardcoded so a build that renumbers the mask still lands on the right bit.
            _litMask = _restMask | SelectedBit;

            // Seeded through the same path Sync uses, so the clone drops Settings' "selected" look
            // at build time rather than carrying it until the first time the page changes.
            // Only the selected bit is cleared, for the same reason Sync only ever touches that one:
            // whatever else the clone arrived carrying is VRChat's to manage.
            if (_style != null) Wear(_style.field_Private_Int64_0 & ~SelectedBit);        }

        /// <summary>Sits it before the wallet, or last when there is no wallet to sit before.</summary>
        private void Place(Transform row)
        {
            Transform wallet = row.Find("Cell_Wallet_Contents");

            _obj.transform.SetSiblingIndex(wallet != null
                ? wallet.GetSiblingIndex()
                : row.childCount - 1);
        }

        internal void UpdateOptions(HeaderIconOptions options)
        {
            _options = options ?? new HeaderIconOptions();

            ApplySprite(_icon, _options.Icon);
            ApplyTooltips(_options.Tooltip);

            if (_obj != null) _obj.name = _options.Name;
        }
    }

    internal class HeaderIconOptions
    {
        internal string Name = "Button_Infinium";
        internal string Tooltip = "Infinium";
        internal Sprite Icon;
        internal Action OnClick;

        /// <summary>The menu whose being-on-screen lights this icon. Null leaves it never lit.</summary>
        internal Menu Watch;
    }
}
