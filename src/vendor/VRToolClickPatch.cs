using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace VRTool
{
    /// <summary>
    /// VRChat's Quick-Menu buttons fire VRCButtonHandle.OnPointerClick (not Button.onClick), and a
    /// clone arrives wired to its donor's action. So we patch OnPointerClick: if the clicked object
    /// (or an ancestor) is one we registered, run our handler and suppress VRChat's original.
    ///
    /// Two registries: plain (<see cref="Register"/>, the whole tile is one button) and zoned
    /// (<see cref="RegisterZoned"/>, the handler gets WHERE on the tile the click landed as a
    /// normalised x, 0 = left edge .. 1 = right edge) — that is how one cloned tile with one
    /// VRCButtonHandle can act as VRTool's three-part −/reset/+ slider tile.
    /// </summary>
    [HarmonyPatch(typeof(Il2Cpp.VRCButtonHandle), nameof(Il2Cpp.VRCButtonHandle.OnPointerClick))]
    internal static class VRToolClickPatch
    {
        private static readonly Dictionary<IntPtr, Action> Handlers = new Dictionary<IntPtr, Action>();
        private static readonly Dictionary<IntPtr, Action<float>> ZoneHandlers = new Dictionary<IntPtr, Action<float>>();

        // Controls greyed out by coexistence (Infinium owns their feature). A click anywhere under a blocked
        // root is swallowed - VRChat's original included - whether or not a handler is registered. Read only
        // on a click, and skipped entirely while nothing is blocked.
        private static readonly HashSet<IntPtr> Blocked = new HashSet<IntPtr>();

        internal static void SetBlocked(IntPtr root, bool blocked)
        {
            if (root == IntPtr.Zero) return;
            if (blocked) Blocked.Add(root); else Blocked.Remove(root);
        }

        public static void Register(GameObject go, Action onClick)
        {
            if (go == null || onClick == null) return;
            Handlers[go.Pointer] = onClick;
            foreach (var h in go.GetComponentsInChildren<Il2Cpp.VRCButtonHandle>(true))
                if (h != null && h.gameObject != null) Handlers[h.gameObject.Pointer] = onClick;
        }

        /// <summary>Drops a <see cref="Register"/> binding (before the object is destroyed, so a reused pointer can't inherit it).</summary>
        public static void Unregister(GameObject go)
        {
            if (go == null) return;
            Handlers.Remove(go.Pointer);
            ZoneHandlers.Remove(go.Pointer);
            foreach (var h in go.GetComponentsInChildren<Il2Cpp.VRCButtonHandle>(true))
                if (h != null && h.gameObject != null) { Handlers.Remove(h.gameObject.Pointer); ZoneHandlers.Remove(h.gameObject.Pointer); }
        }

        /// <summary>Like <see cref="Register"/>, but the handler receives the hit's normalised x on <paramref name="go"/>'s rect.</summary>
        public static void RegisterZoned(GameObject go, Action<float> onClick)
        {
            if (go == null || onClick == null) return;
            ZoneHandlers[go.Pointer] = onClick;
            foreach (var h in go.GetComponentsInChildren<Il2Cpp.VRCButtonHandle>(true))
                if (h != null && h.gameObject != null) ZoneHandlers[h.gameObject.Pointer] = onClick;
        }

        [HarmonyPrefix]
        public static bool Prefix(Il2Cpp.VRCButtonHandle __instance, [HarmonyArgument(0)] PointerEventData eventData, ref bool __runOriginal)
        {
            if (__instance == null) return true;
            if (Blocked.Count > 0)
            {
                for (Transform b = __instance.transform; b != null; b = b.parent)
                {
                    GameObject bg = b.gameObject;
                    if (bg != null && Blocked.Contains(bg.Pointer))
                    {
                        __runOriginal = false;
                        return false;
                    }
                }
            }
            for (Transform t = __instance.transform; t != null; t = t.parent)
            {
                GameObject go = t.gameObject;
                if (go == null) continue;
                // Zoned first: a zoned tile is also plain-registered (WireClick's no-op) to drop the donor's job.
                if (ZoneHandlers.TryGetValue(go.Pointer, out Action<float> zoned) && zoned != null)
                {
                    float x = HitX(go, eventData);
                    try { zoned(x); } catch { }
                    __runOriginal = false;
                    return false;
                }
                if (Handlers.TryGetValue(go.Pointer, out Action act) && act != null)
                {
                    try { act(); } catch { }
                    __runOriginal = false;
                    return false; // skip VRChat's original click
                }
            }
            return true;
        }

        // Normalised x of the pointer hit on go's RectTransform. The raycast's world position covers
        // both the desktop cursor and VR lasers; the screen-point conversion is the fallback.
        private static float HitX(GameObject go, PointerEventData ev)
        {
            var rect = go.GetComponent<RectTransform>();
            if (rect == null || ev == null) return 0.5f;

            Vector2 local = Vector2.zero;
            bool ok = false;
            try
            {
                Vector3 world = ev.pointerCurrentRaycast.worldPosition;
                if (world != Vector3.zero)
                {
                    Vector3 l = rect.InverseTransformPoint(world);
                    local = new Vector2(l.x, l.y);
                    ok = true;
                }
            }
            catch { }
            if (!ok)
            {
                try
                {
                    Camera cam = ev.enterEventCamera ?? ev.pressEventCamera;
                    ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, ev.position, cam, out local);
                }
                catch { }
            }
            if (!ok) return 0.5f;

            Rect r = rect.rect;
            if (r.width <= 0f) return 0.5f;
            return Mathf.Clamp01((local.x - r.xMin) / r.width);
        }
    }
}
