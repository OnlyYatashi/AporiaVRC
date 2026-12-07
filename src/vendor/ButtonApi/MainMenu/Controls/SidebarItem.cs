using System;
using Il2Cpp;
using Il2CppTMPro;
using Il2CppVRC.UI;
using VRTool.ButtonApi.Patches;
using UnityEngine;
using UnityEngine.UI;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    /// <summary>
    /// One row in a Main Menu side list, cloned from VRChat's own.
    /// </summary>
    /// <remarks>
    /// Cloned, not built. A hand-made row was tried first and looked exactly like what it was: the
    /// plate, the corner radius, the selected state and the hover all belong to VRChat's cell, and
    /// matching them by eye against a list they sit directly beside is a losing game.
    ///
    /// Every other control in this API works this way for the same reason, and the parts that are
    /// awkward about the donor - components whose type names are obfuscated beyond reading - turn
    /// out not to matter here. Nothing needs to call them. The label and the icon are reachable by
    /// path, the click is handled the way every other cloned control in this API handles it, and
    /// whatever else the cell carries is what makes it look right.
    /// </remarks>
    internal class SidebarItem : UiElement
    {
        private TextMeshProUGUIEx _subtitle;
        private TextMeshProUGUIEx _count;
        private ImageEx _icon;
        private UnityEngine.UI.Button _btn;
        private SidebarItemOptions _options;

        internal SidebarItem(Transform parent, SidebarItemOptions options)
        {
            GameObject donor = ApiUtils.GetMMAvatarButton();

            if (donor == null)
            {
                donor = DonorBeside(parent);

                if (donor != null)
                    Logger.Warn("[SidebarItem] The named sidebar cell is not on this build; "
                              + $"cloning '{donor.name}' out of the list instead.");
            }

            if (!CloneTemplate(donor, parent, "SidebarItem"))
            {
                Complain();
                return;
            }

            _obj.SetActive(true);

            // The "New" badge belongs to whatever the donor was advertising, not to us.
            SetChildActive("Button_MM_Sidebar_Badge_New", false);

            _text = _obj.transform.Find("Mask/Text_Name")?.GetComponent<TextMeshProUGUIEx>()
                 ?? FindTitle(_obj.transform, null);

            _subtitle = _obj.transform.Find("Text_Subtitle")?.GetComponent<TextMeshProUGUIEx>();
            _count = _obj.transform.Find("Count_BG/Text_Number")?.GetComponent<TextMeshProUGUIEx>();
            _icon = _obj.transform.Find("Icon")?.GetComponent<ImageEx>();
            _toolTips = _obj.GetComponents<ToolTip>();

            _btn = _obj.GetComponent<UnityEngine.UI.Button>()
                ?? _obj.GetComponentInChildren<UnityEngine.UI.Button>(true);

            BindClick(_btn, () => _options?.OnClickAction?.Invoke());
            MenuTabClickPatch.Register(_obj, () => _options?.OnClickAction?.Invoke());

            UpdateOptions(options);
        }

        private static bool _complained;

        /// <summary>
        /// Says it once, and quietly.
        /// </summary>
        /// <remarks>
        /// The caller polls: VRChat creates the sidebar's container a frame or two before it puts
        /// any cells in it, so the first attempt after the avatar page opens has nothing to copy
        /// and the one 150ms behind it has everything. That is a race that heals itself, and it was
        /// being reported as an error every time - one line of red for a row that then appeared
        /// perfectly normally, which is worse than saying nothing.
        ///
        /// A build where the cell is genuinely gone still says so, once, because the retry that
        /// follows will fail the same way and this stays silent after the first.
        /// </remarks>
        private static void Complain()
        {
            if (_complained) return;

            _complained = true;
            Logger.Warn("[SidebarItem] Nothing to clone for the sidebar row yet - no cell by name, "
                      + "and the list is still empty. Retrying; if the row never appears, the "
                      + "donor cell has been renamed on this build.");
        }

        /// <summary>
        /// A cell already sitting in the list this row is joining.
        /// </summary>
        /// <remarks>
        /// The lookup by name wants VRChat's cell to still be called what it used to be called, and
        /// on a build where it is not, every path and every fallback name misses at once - which is
        /// why this row went missing rather than merely looking wrong.
        ///
        /// The list being joined is itself made of the cells worth copying, so the nearest one is a
        /// donor that cannot go out of date: found by position rather than by name, and it is the
        /// exact row this one will sit beside. Ours are skipped - cloning our own previous row would
        /// copy a copy, and carry every drift forward with it.
        /// </remarks>
        private static GameObject DonorBeside(Transform parent)
        {
            if (parent == null)
                return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);

                if (child == null)
                    continue;

                if (child.name.StartsWith(ApiUtils.Identifier, StringComparison.Ordinal))
                    continue;

                return child.gameObject;
            }

            return null;
        }

        internal void UpdateOptions(SidebarItemOptions options)
        {
            _options = options ?? new SidebarItemOptions();

            ApplyLabel(_options.Label);
            ApplyTooltips(_options.Tooltip);
            ApplySprite(_icon, _options.Icon);

            Write(_subtitle, _options.Subtitle);
            Write(_count, _options.Count);

            // Hidden rather than blanked. An empty badge still draws its plate, which reads as a
            // count of nothing rather than as no count.
            SetChildActive("Count_BG", !string.IsNullOrEmpty(_options.Count));
        }

        /// <summary>Sets the count badge without rebuilding the row.</summary>
        internal void SetCount(string count)
        {
            if (_options != null) _options.Count = count;

            Write(_count, count);
            SetChildActive("Count_BG", !string.IsNullOrEmpty(count));
        }

        private static void Write(TextMeshProUGUIEx text, string value)
        {
            if (text == null) return;

            text.richText = true;
            text._localizableString = ApiUtils.LocalizeString(value ?? string.Empty);
            text.text = value ?? string.Empty;
        }
    }

    internal class SidebarItemOptions
    {
        internal string Label = "Infinium";
        internal string Subtitle = string.Empty;
        internal string Count = string.Empty;
        internal string Tooltip = string.Empty;
        internal Sprite Icon;
        internal Action OnClickAction;
    }
}
