using TMPro;
using UnityEngine;

namespace GravityShift
{
    /// <summary>Avisos breves y consejos del nivel.</summary>
    public sealed class Toast : MonoBehaviour
    {
        [SerializeField] RectTransform box;
        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text label;
        float hideAt;

        void Awake() => group.alpha = 0;

        public void Show(string text) => Pop(text, 1.7f);
        public void ShowHint(string text) => Pop(text, 5.5f);

        void Pop(string text, float seconds)
        {
            label.text = text;
            hideAt = Time.unscaledTime + seconds;
            StopAllCoroutines();
            Tween.Run(this, 0.35f, t => { box.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, t); group.alpha = Mathf.Clamp01(t * 2); }, Ease.OutBack);
        }

        void Update()
        {
            if (Time.unscaledTime > hideAt && group.alpha > 0) group.alpha = Mathf.MoveTowards(group.alpha, 0, Time.unscaledDeltaTime * 5);
        }
    }
}
