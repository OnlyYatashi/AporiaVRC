using System.Collections;
using UnityEngine;
using Il2Cpp;

namespace VRTool.ButtonApi.MainMenu.Controls
{
    internal class Switch : UiElement
    {
        protected SwitchOptions _options;
        protected bool _currentState;

        protected override bool FitsLabelToRow => true;

        internal Switch(Category category, SwitchOptions options)
        {
            category?.PrepareForNextControl();
            Initialize(category?.GetPlacementTransform(), options);
        }

        internal Switch(Transform parent, SwitchOptions options)
            => Initialize(parent, options);

        internal bool GetCurrentState() => _currentState;

        internal void SetState(bool newState, bool shouldInvoke = false)
        {
            _currentState = newState;
            AnimateToggle(newState);

            if (!shouldInvoke)
                return;

            InvokeToggle(newState);
        }

        private void Initialize(Transform parent, SwitchOptions options)
        {
            if (!CloneTemplate(ApiUtils.GetMMToggle(), parent, "Switch"))
            {
                Logger.Error("[Switch] Could not clone Cell_MM_ToggleSetting.");
                return;
            }

            ActivateClone();
            SetChildActive("LeftItemContainer/SubElementIndicator", false);

            _options = options ?? new SwitchOptions();
            _currentState = _options.DefaultState;

            _tooltipText = _options.Tooltip;
            var tooltip = _obj.GetComponent<UiToggleTooltip>();
            if (tooltip != null)
            {
                var localized = ApiUtils.LocalizeString(_options.Tooltip);
                tooltip._localizableString = localized;
                tooltip._alternateLocalizableString = localized;
            }

            AnimateToggle(_currentState);

            var nativeToggle = _obj.GetComponentInChildren<UnityEngine.UI.Toggle>();
            nativeToggle?.onValueChanged.AddListener(new Action<bool>(_ =>
            {
                if (IsDisabled) return; // greyed out (coexistence): never flips, never invokes
                _currentState = !_currentState;
                AnimateToggle(_currentState);
                InvokeToggle(_currentState);
            }));

            var title = _obj.transform.Find("LeftItemContainer/Title")?.GetComponent<TextMeshProUGUIEx>();
            if (title != null)
            {
                title.richText = true;
                title._localizableString = ApiUtils.LocalizeString(_options.Label);
                title.text = _options.Label;
            }
        }

        private void InvokeToggle(bool on)
        {
            if (IsDisabled) return;
            if (on)
                _options.OnEnabledAction?.Invoke();
            else
                _options.OnDisabledAction?.Invoke();
        }

        private void AnimateToggle(bool value)
        {
            if (_obj == null)
                return;

            CoroutineHelper.Start(AnimateToggleCoroutine(value));
        }

        private IEnumerator AnimateToggleCoroutine(bool value)
        {
            Transform cell = _obj.transform.Find("RightItemContainer/Cell_MM_OnOffSwitch");
            if (cell == null)
                yield break;

            GameObject offObj = cell.Find("Off_Container")?.gameObject;
            GameObject onObj = cell.Find("On_Container")?.gameObject;
            GameObject handle = cell.Find("Handle")?.gameObject;

            if (!offObj || !onObj || !handle)
                yield break;

            CanvasGroup offCanvas = offObj.GetComponent<CanvasGroup>();
            CanvasGroup onCanvas = onObj.GetComponent<CanvasGroup>();

            float duration = 0.20f;
            float t = 0f;

            float offStart = offCanvas.alpha;
            float onStart = onCanvas.alpha;

            float offTarget = value ? 0f : 1f;
            float onTarget = value ? 1f : 0f;

            Vector3 handleStart = handle.transform.localPosition;
            float handleTargetX = value ? 95.4f : 27.4f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float lerp = Mathf.Clamp01(t / duration);

                offCanvas.alpha = Mathf.Lerp(offStart, offTarget, lerp);
                onCanvas.alpha = Mathf.Lerp(onStart, onTarget, lerp);

                handle.transform.localPosition = new Vector3(
                    Mathf.Lerp(handleStart.x, handleTargetX, lerp),
                    handleStart.y,
                    handleStart.z);

                yield return null;
            }

            offCanvas.alpha = offTarget;
            onCanvas.alpha = onTarget;
            handle.transform.localPosition = new Vector3(handleTargetX, handleStart.y, handleStart.z);
        }
    }

    internal class SwitchOptions
    {
        internal string Label = "Infinium Toggle";
        internal string Tooltip = "Infinium Tooltip";
        internal bool DefaultState = false;
        internal Action OnEnabledAction;
        internal Action OnDisabledAction;
    }
}
