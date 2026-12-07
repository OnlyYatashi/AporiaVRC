using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppVRC.Localization;
using UnityEngine;
using UnityEngine.UI;
using VRC.UI;

namespace VRTool.ButtonApi
{
    /// <summary>
    /// The "greyed out and inert" state of ONE control, with everything it changed remembered so that
    /// turning it off puts every value back exactly (coexistence: a control whose feature Infinium owns).
    /// </summary>
    /// <remarks>
    /// What disabling does:
    ///  - CanvasGroup on the control's root: alpha 0.45 and interactable false. An existing group is reused and
    ///    its alpha/interactable restored; a missing one is added and destroyed again on restore.
    ///  - Every Selectable and VRCButtonHandle under the root: interactable false (originals remembered).
    ///  - VRToolClickPatch blocks the root: VRTool's click patch runs a registered handler regardless of
    ///    "interactable", so a Quick-Menu tile (which has no uGUI Button) is only truly inert with this.
    ///  - The note is appended to each tooltip component; the original localised strings are put back on restore.
    /// Main thread only.
    /// </remarks>
    internal sealed class DisableMemo
    {
        internal const float DisabledAlpha = 0.45f;

        private IntPtr _ptr;
        private GameObject _root;

        private CanvasGroup _group;
        private bool _groupAdded;
        private float _groupAlpha;
        private bool _groupInteractable;

        private readonly List<Selectable> _selectables = new List<Selectable>();
        private readonly List<bool> _selectableOriginal = new List<bool>();
        private readonly List<VRCButtonHandle> _handles = new List<VRCButtonHandle>();
        private readonly List<bool> _handleOriginal = new List<bool>();

        private readonly List<ToolTip> _tips = new List<ToolTip>();
        private readonly List<LocalizableString> _tipMain = new List<LocalizableString>();
        private readonly List<LocalizableString> _tipAlt = new List<LocalizableString>();
        private readonly List<UiToggleTooltip> _toggleTips = new List<UiToggleTooltip>();
        private readonly List<LocalizableString> _toggleTipMain = new List<LocalizableString>();
        private readonly List<LocalizableString> _toggleTipAlt = new List<LocalizableString>();

        /// <summary>True between a disabling Set and the restoring one.</summary>
        internal bool Active { get; private set; }

        /// <summary>Disable (greyed, inert, note on the tooltip) or restore everything.</summary>
        /// <param name="root">The control's root GameObject.</param>
        /// <param name="tooltipText">The tooltip as originally written; the note is appended to it.</param>
        internal void Set(GameObject root, bool disabled, string note, string tooltipText)
        {
            if (!disabled)
            {
                Restore();
                return;
            }

            if (root == null) return;
            if (Active && _root != root) Restore();
            if (!Active) Capture(root);

            Active = true;
            _group.alpha = DisabledAlpha;
            _group.interactable = false;
            for (int i = 0; i < _selectables.Count; i++)
                if (_selectables[i] != null) _selectables[i].interactable = false;
            for (int i = 0; i < _handles.Count; i++)
                if (_handles[i] != null) _handles[i].interactable = false;
            VRToolClickPatch.SetBlocked(_ptr, true);

            if (!string.IsNullOrEmpty(note)) WriteNote(string.IsNullOrEmpty(tooltipText) ? note : tooltipText + " — " + note);
        }

        /// <summary>Puts everything back exactly as it was before the first disabling Set. No-op when not active.</summary>
        internal void Restore()
        {
            if (!Active) return;
            Active = false;

            VRToolClickPatch.SetBlocked(_ptr, false);
            bool alive = _root != null;

            if (alive)
            {
                for (int i = 0; i < _selectables.Count; i++)
                    if (_selectables[i] != null) _selectables[i].interactable = _selectableOriginal[i];
                for (int i = 0; i < _handles.Count; i++)
                    if (_handles[i] != null) _handles[i].interactable = _handleOriginal[i];

                for (int i = 0; i < _tips.Count; i++)
                {
                    if (_tips[i] == null) continue;
                    _tips[i]._localizableString = _tipMain[i];
                    _tips[i]._alternateLocalizableString = _tipAlt[i];
                }
                for (int i = 0; i < _toggleTips.Count; i++)
                {
                    if (_toggleTips[i] == null) continue;
                    _toggleTips[i]._localizableString = _toggleTipMain[i];
                    _toggleTips[i]._alternateLocalizableString = _toggleTipAlt[i];
                }

                if (_group != null)
                {
                    _group.alpha = _groupAlpha;
                    _group.interactable = _groupInteractable;
                    if (_groupAdded) UnityEngine.Object.Destroy(_group);
                }
            }

            Clear();
        }

        /// <summary>Drops a disabled control whose GameObject was destroyed (menu rebuilt): lifts the click block.</summary>
        internal void Abandon()
        {
            if (!Active) return;
            VRToolClickPatch.SetBlocked(_ptr, false);
            Active = false;
            Clear();
        }

        private void Capture(GameObject root)
        {
            Clear();
            _root = root;
            _ptr = root.Pointer;

            _group = root.GetComponent<CanvasGroup>();
            _groupAdded = _group == null;
            if (_groupAdded) _group = root.AddComponent<CanvasGroup>();
            _groupAlpha = _group.alpha;
            _groupInteractable = _group.interactable;

            foreach (var s in root.GetComponentsInChildren<Selectable>(true))
            {
                if (s == null) continue;
                _selectables.Add(s);
                _selectableOriginal.Add(s.interactable);
            }
            foreach (var h in root.GetComponentsInChildren<VRCButtonHandle>(true))
            {
                if (h == null) continue;
                _handles.Add(h);
                _handleOriginal.Add(h.interactable);
            }

            foreach (var t in root.GetComponentsInChildren<UiToggleTooltip>(true))
            {
                if (t == null) continue;
                _toggleTips.Add(t);
                _toggleTipMain.Add(t._localizableString);
                _toggleTipAlt.Add(t._alternateLocalizableString);
            }
            foreach (var t in root.GetComponents<ToolTip>())
            {
                if (t == null || t.TryCast<UiToggleTooltip>() != null) continue; // a toggle tooltip is already listed
                _tips.Add(t);
                _tipMain.Add(t._localizableString);
                _tipAlt.Add(t._alternateLocalizableString);
            }
        }

        private void WriteNote(string text)
        {
            var ls = ApiUtils.LocalizeString(text);
            foreach (var t in _tips)
                if (t != null) { t._localizableString = ls; t._alternateLocalizableString = ls; }
            foreach (var t in _toggleTips)
                if (t != null) { t._localizableString = ls; t._alternateLocalizableString = ls; }
        }

        private void Clear()
        {
            _root = null;
            _ptr = IntPtr.Zero;
            _group = null;
            _groupAdded = false;
            _selectables.Clear(); _selectableOriginal.Clear();
            _handles.Clear(); _handleOriginal.Clear();
            _tips.Clear(); _tipMain.Clear(); _tipAlt.Clear();
            _toggleTips.Clear(); _toggleTipMain.Clear(); _toggleTipAlt.Clear();
        }
    }
}
