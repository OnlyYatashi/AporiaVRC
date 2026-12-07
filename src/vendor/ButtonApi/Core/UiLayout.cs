using UnityEngine;
using UnityEngine.UI;

namespace VRTool.ButtonApi
{
    internal static class UiLayout
    {
        internal static void EnableCanvas(GameObject obj)
        {
            if (obj == null)
                return;

            var canvas = obj.GetComponent<Canvas>();
            if (canvas != null)
                canvas.enabled = true;

            var group = obj.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.enabled = true;
                group.alpha = 1f;
            }

            var raycaster = obj.GetComponent<GraphicRaycaster>();
            if (raycaster != null)
                raycaster.enabled = true;
        }

        internal static Transform FindHeader(Transform root)
        {
            if (root == null)
                return null;

            return root.Find("Header_H1")
                ?? root.Find("QMHeader_H1")
                ?? root.Find("Header_Camera")
                ?? root.Find("Header")
                ?? (root.childCount > 0 ? root.GetChild(0) : null);
        }

        internal static Transform FindScrollRect(Transform root)
        {
            if (root == null)
                return null;

            return root.Find("Panel_QM_ScrollRect")
                ?? root.Find("Panel_MM_ScrollRect")
                ?? root.Find("ScrollRect")
                ?? root.Find("Scrollrect");
        }

        internal static Transform FindScrollContent(Transform root)
        {
            Transform scroll = FindScrollRect(root);
            if (scroll == null)
                return null;

            return scroll.Find("Viewport/VerticalLayoutGroup")
                ?? scroll.Find("Viewport")?.GetComponentInChildren<VerticalLayoutGroup>(true)?.transform;
        }
    }
}
