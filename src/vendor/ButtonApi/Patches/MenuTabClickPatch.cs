using System;
using UnityEngine;

namespace VRTool.ButtonApi.Patches
{
    /// <summary>
    /// Compat shim for the ported Button API.
    /// </summary>
    /// <remarks>
    /// The original Infinium port shipped its OWN Harmony patch on
    /// <c>VRCButtonHandle.OnPointerClick</c> (Patches/PointerClickPatch.cs, class MenuTabClickPatch).
    /// VRTool already has that exact patch in <see cref="VRTool.VRToolClickPatch"/>, so the ported
    /// PointerClickPatch.cs was intentionally NOT copied — two prefixes on the same method would
    /// double-patch it. This shim keeps the API surface the ported controls call
    /// (<c>MenuTabClickPatch.Register</c> / <c>MenuTabClickPatch.Expect</c>) and forwards the
    /// registrations to VRTool's single real patch.
    /// </remarks>
    internal static class MenuTabClickPatch
    {
        /// <summary>Routes a click on this object (or a child VRCButtonHandle) to our handler.</summary>
        internal static void Register(GameObject go, Action onClick)
            => VRTool.VRToolClickPatch.Register(go, onClick);

        /// <summary>
        /// In Infinium this only suppressed a "no handler bound" warning for controls that run
        /// VRChat's own click on purpose (e.g. NavigationTab). VRToolClickPatch lets the original run
        /// whenever nothing is registered, which is exactly that behaviour, so this is a no-op.
        /// </summary>
        internal static void Expect(GameObject go) { /* no-op — see remarks */ }
    }
}
