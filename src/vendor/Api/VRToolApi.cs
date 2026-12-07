// VRTool.Api — a port of VRTool's ButtonAPI (the API VRTool/VRTool is built on),
// retargeted to VRChat 2026.3.3p2-1921 / Unity 6. The control classes below reproduce VRTool's
// ToggleButton / SingleButton / HalfButton / ButtonGroup / CollapsibleButtonGroup / MenuPage / Tab /
// Slider so VRTool's tiles look exactly like VRTool's — but every base template, obfuscated
// member and MenuStateController/UIPage plumbing has been swapped for its 1921 equivalent, cribbed
// from Infinium's ALREADY-1921-WORKING port that lives alongside this one in VRTool.ButtonApi.
//
// Base templates are resolved from the live Quick Menu through VRTool.ButtonApi.ApiUtils (same
// assembly), whose GetQM* helpers already resolve the real 1921 hierarchy paths
// (Canvas_QuickMenu(Clone)/CanvasGroup/Container/Window/QMParent/Body/Menu_*(Clone)/...). That is
// where VRTool's old paths (which lacked the CanvasGroup+Body layers and used Menu_Dashboard /
// Button_Respawn / Button_ToggleQMInfo / QM_Foldout_UI_Elements / Page_Settings) are translated.

using System;
using System.Collections.Generic;
using UnityEngine;
using VRC.UI.Elements;
using ApiUtils = VRTool.ButtonApi.ApiUtils;

namespace VRTool.Api
{
    /// <summary>
    /// Central access point for the ported API: the base templates (resolved on 1921), the toggle
    /// art sprites, and a one-shot <see cref="Init"/> the host calls once the Quick Menu exists.
    /// </summary>
    /// <remarks>
    /// This is the renamed VRTool <c>ButtonAPI</c> class. It is deliberately NOT a MelonMod /
    /// MelonLoaderEvents — VRTool already owns the entry point (Entry.cs) and polls for the Quick
    /// Menu; it drives this through <see cref="Init"/>, and the controls read the templates directly.
    /// </remarks>
    public static class VRToolApi
    {
        public static QuickMenu GetQuickMenuInstance() => ApiUtils.QuickMenu;
        public static MenuStateController GetMenuStateControllerInstance() => ApiUtils.MSC_QM;

        // ---- 1921 base templates (VRTool name -> what we clone now) ----
        /// <summary>Action/"single" tile. VRTool: Menu_Dashboard/.../Button_Respawn. 1921: the
        /// square Camera tile (Menu_Camera/.../Button_PhotoCamera) via GetQMSingleButton.</summary>
        public static GameObject singleButtonBase => ApiUtils.GetQMSingleButton();

        /// <summary>Square toggle tile. VRTool: Menu_Settings/.../Button_ToggleQMInfo. 1921: the
        /// selected-user action toggle tile (Buttons_UserActions/Button_Mute) via GetQMToggleButton —
        /// same family as the dumped Button_HideDrone (Icons/Icon_On, Icons/Icon_Off, TextLayoutParent).</summary>
        public static GameObject toggleButtonBase => ApiUtils.GetQMToggleButton();

        /// <summary>Wide "half" tile. VRTool reshaped a single tile; 1921 has a real one — the
        /// Live Now quick link (Menu_QM_Launchpad/.../Button_LiveNow) via GetQMHalfButton.</summary>
        public static GameObject halfButtonBase => ApiUtils.GetQMHalfButton() ?? ApiUtils.GetQMSingleButton();

        /// <summary>Button grid. VRTool: Buttons_QuickActions. 1921: a quick-link grid
        /// (Buttons / Buttons_QuickLinks) via GetQMContainer.</summary>
        public static GameObject buttonGroupBase => ApiUtils.GetQMContainer();

        /// <summary>Collapsible section (chevron header + body). VRTool: QM_Foldout_UI_Elements
        /// (QMFoldout — gone on 1921). 1921: the GeneralSettings UIElements category, whose QM_Foldout
        /// child carries a FoldoutToggle, via GetQMCategory.</summary>
        public static GameObject categoryBase => ApiUtils.GetQMCategory();

        /// <summary>Page. VRTool: Menu_Dashboard. 1921: Menu_QM_GeneralSettings via GetQMMenu.</summary>
        public static GameObject menuPageBase => ApiUtils.GetQMMenu();

        /// <summary>Tab. VRTool: Page_Buttons_QM/HorizontalLayoutGroup/Page_Settings — same path
        /// still resolves on 1921, via GetQMTabButton.</summary>
        public static GameObject menuTabBase => ApiUtils.GetQMTabButton();

        /// <summary>Slider. VRTool: Menu_AudioSettings/.../VolumeSlider_Master. 1921: the audio
        /// Master row (SnapSliderExtendedCallbacks) via GetQMSlider.</summary>
        public static GameObject sliderBase => ApiUtils.GetQMSlider();

        /// <summary>The "on" check sprite. VRTool pulled it off the notifications panel icon;
        /// here it comes from VRTool's generated toggle art (Compat.SpriteHelper via ApiUtils).</summary>
        public static Sprite onIconSprite => ApiUtils.GetOnSprite();
        public static Sprite offIconSprite => ApiUtils.GetOffSprite();

        /// <summary>VRTool's ring-with-X brand mark, for the Quick-Menu tab icon.</summary>
        public static Sprite markSprite => ApiUtils.GetMark();

        public static readonly List<MenuPage> AllCreatedPages = new();

        public static event Action OnInit;
        public static bool HasInit { get; private set; }

        /// <summary>
        /// Resolves the base templates against the live Quick Menu and fires <see cref="OnInit"/>.
        /// Idempotent; returns false (keep polling) until the Quick Menu and its templates exist.
        /// </summary>
        public static bool Init()
        {
            if (HasInit)
                return true;

            if (ApiUtils.QuickMenu == null)
                return false;

            // The two that must exist for anything to build. Resolving them also warms ApiUtils' cache.
            if (menuTabBase == null || singleButtonBase == null)
                return false;

            HasInit = true;
            try { OnInit?.Invoke(); }
            catch (Exception ex) { Logger.Error("[VRTool] OnInit handler threw: " + ex.Message); }
            return true;
        }
    }
}
