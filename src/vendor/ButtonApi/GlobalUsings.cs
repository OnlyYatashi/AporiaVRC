// VRTool: global usings for the ported Button API.
//
// Mirrors the subset of Infinium's own GlobalUsings.cs that the ported files rely on. Many ported
// files reference `Logger`, TMP types and Il2Cpp/VRC UI types UNQUALIFIED, resolving them through
// these project-wide aliases rather than per-file `using` directives. The `Logger`/`Common` aliases
// are explicit (not a namespace import) so they win over UnityEngine.Logger when a file also does
// `using UnityEngine;`.
global using System;
global using System.Collections.Generic;
global using System.Linq;
global using Il2CppTMPro;

// `global using System;` pulls System.Object into every file. VRTool's existing files (and the
// ported ones) use bare `Object` to mean UnityEngine.Object, so pin the alias the way the ported
// code expects — this keeps Entry.cs/VRToolMenu.cs compiling unchanged.
global using Object = UnityEngine.Object;

// VRTool compat shims (replace Infinium.workspace.* / Infinium.impl.assets).
global using VRTool.ButtonApi.Compat;
global using Logger = VRTool.ButtonApi.Compat.Logger;
global using Common = VRTool.ButtonApi.Compat.Common;

// Il2Cpp / VRChat UI type aliases (same targets as Infinium's GlobalUsings).
global using TextMeshProUGUIEx = Il2Cpp.TextMeshProUGUIEx;
global using ToolTip = Il2Cpp.ToolTip;
global using VRCButtonHandle = Il2Cpp.VRCButtonHandle;
global using FoldoutToggle = Il2Cpp.FoldoutToggle;
global using SnapSlider = Il2Cpp.SnapSlider;
global using SnapSliderExtendedCallbacks = Il2Cpp.SnapSliderExtendedCallbacks;
global using IUIPage = Il2Cpp.IUIPage;
global using UIPageFactory = Il2Cpp.UIPageFactory;
global using UIPage = VRC.UI.Elements.UIPage;
global using VRCRectMask2D = Il2Cpp.VRCRectMask2D;
global using VRCScrollRect = Il2Cpp.VRCScrollRect;
global using UiToggleTooltip = Il2Cpp.UiToggleTooltip;
global using GoHomeButton = Il2Cpp.GoHomeButton;
global using MenuStateController = VRC.UI.Controls.MenuStateController;
