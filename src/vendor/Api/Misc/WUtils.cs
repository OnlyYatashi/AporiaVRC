// VRTool.Api — click wiring for cloned 1921 tiles.
//
// VRTool bound UnityEngine.UI.Button.onClick. On 1921 a Quick-Menu tile is clicked through
// VRChat's VRCButtonHandle.OnPointerClick, and a clone arrives wired to its donor cell's job (which
// is how a stray click could crash QuickMenu.OnEnable — see the Infinium port's note in
// QuickMenu/Controls/Button.cs). VRTool already patches VRCButtonHandle.OnPointerClick exactly once
// (VRTool.VRToolClickPatch); the ButtonApi shim MenuTabClickPatch forwards to it. We route every
// cloned tile's click through that single patch (requirement #3: do NOT add a second patch), and
// also neutralise the donor's GoHomeButton so VRChat's own handler can't fire on our copy.

using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Il2CppInterop.Runtime;

namespace VRTool.Api
{
    internal static class WUtils
    {
        /// <summary>Routes a click on this clone (or its VRCButtonHandle) to <paramref name="onClick"/>.</summary>
        internal static void WireClick(GameObject obj, Action onClick)
        {
            if (obj == null) return;
            onClick ??= static () => { };

            // Drop the donor cell's own job (e.g. the camera/home button carried by a cloned tile).
            var home = obj.GetComponent<GoHomeButton>();
            if (home != null)
                Object.Destroy(home);

            // A real uGUI Button, when the donor has one.
            var btn = obj.GetComponentInChildren<UnityEngine.UI.Button>(true);
            if (btn != null)
            {
                btn.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                btn.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClick));
            }

            // VRChat's own button component carries an onClick too — clear the donor's and bind ours.
            var vrc = obj.GetComponent<VRCButtonHandle>();
            if (vrc != null)
            {
                try
                {
                    vrc.interactable = true;
                    vrc._disabled = false;
                    vrc.onClick.RemoveAllListeners();
                    vrc.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClick));
                }
                catch { }
            }

            // The reliable path: VRTool's single VRCButtonHandle.OnPointerClick patch.
            VRTool.ButtonApi.Patches.MenuTabClickPatch.Register(obj, onClick);
        }
    }
}
