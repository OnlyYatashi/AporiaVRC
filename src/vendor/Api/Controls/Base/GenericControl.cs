// VRTool.Api — ported from VRTool ButtonAPI.Controls.Base_Classes.GenericControl.
// Verbatim behaviour; `.active` (removed from modern Unity) swapped for activeInHierarchy.

using UnityEngine;

namespace VRTool.Api
{
    public class GenericControl
    {
        public GameObject gameObject;

        public bool IsNull => gameObject == null;
        public bool active => gameObject != null && gameObject.activeInHierarchy;
        public bool activeSelf => gameObject != null && gameObject.activeSelf;
        public Transform transform => gameObject == null ? null : gameObject.transform;

        public void SetActive(bool state)
        {
            if (gameObject != null)
                gameObject.SetActive(state);
        }

        public void Destroy() => Object.Destroy(gameObject);
    }
}
