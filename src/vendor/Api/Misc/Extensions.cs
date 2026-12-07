// VRTool.Api — the few helpers VRTool's ButtonAPI.Misc.Extensions / TransformHelper
// provided that the ported controls need. GetOrAddComponent and a Transform.DestroyChildren.

using UnityEngine;

namespace VRTool.Api
{
    internal static class WExtensions
    {
        internal static T GetOrAddComponent<T>(this GameObject go) where T : Component
        {
            if (go == null) return null;
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        internal static T GetOrAddComponent<T>(this Transform t) where T : Component
            => t == null ? null : t.gameObject.GetOrAddComponent<T>();

        internal static void DestroyChildren(this Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(t.GetChild(i).gameObject);
        }
    }
}
