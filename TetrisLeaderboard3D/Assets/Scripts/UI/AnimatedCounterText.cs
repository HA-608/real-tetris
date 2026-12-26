using System.Collections;
using TMPro;
using UnityEngine;

namespace TetrisLeaderboard.UI
{
    /// <summary>
    /// Reusable TextMeshPro numeric counter that smoothly animates score changes using EaseOutCubic.
    /// Works seamlessly with both 3D TextMeshPro and UI TextMeshProUGUI (via TMP_Text base class).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class AnimatedCounterText : MonoBehaviour
    {
        [SerializeField] private string format = "N0";
        [SerializeField] private string prefix = "";
        [SerializeField] private string suffix = "";

        private TMP_Text label;
        private int currentValue = 0;
        private Coroutine countRoutine;

        private void Awake()
        {
            label = GetComponent<TMP_Text>();
        }

        public void SetFormat(string prefixText, string suffixText, string numericFormat)
        {
            prefix = prefixText ?? "";
            suffix = suffixText ?? "";
            format = string.IsNullOrEmpty(numericFormat) ? "N0" : numericFormat;
        }

        public void SetImmediate(string rawText)
        {
            if (countRoutine != null)
            {
                StopCoroutine(countRoutine);
                countRoutine = null;
            }
            if (label == null) label = GetComponent<TMP_Text>();
            if (label != null) label.text = rawText;
        }

        public void SetImmediateInt(int value)
        {
            if (countRoutine != null)
            {
                StopCoroutine(countRoutine);
                countRoutine = null;
            }
            currentValue = value;
            Render(value);
        }

        public void AnimateTo(int targetValue, float duration = 0.65f)
        {
            if (label == null) label = GetComponent<TMP_Text>();
            if (countRoutine != null) StopCoroutine(countRoutine);
            if (!gameObject.activeInHierarchy || duration <= 0.01f)
            {
                currentValue = targetValue;
                Render(targetValue);
                return;
            }
            countRoutine = StartCoroutine(CountRoutine(currentValue, targetValue, duration));
        }

        private IEnumerator CountRoutine(int from, int to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                currentValue = Mathf.RoundToInt(Mathf.Lerp(from, to, eased));
                Render(currentValue);
                yield return null;
            }
            currentValue = to;
            Render(to);
            countRoutine = null;
        }

        private void Render(int value)
        {
            if (label != null)
            {
                label.text = prefix + value.ToString(format) + suffix;
            }
        }
    }
}
