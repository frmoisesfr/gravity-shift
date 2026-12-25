using UnityEngine;

namespace GravityShift
{
    /// <summary>Base de pantallas y ventanas: aparece con rebote y desaparece con fundido.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIPanel : MonoBehaviour
    {
        [SerializeField] protected RectTransform content;
        CanvasGroup group;
        CanvasGroup Group => group != null ? group : group = GetComponent<CanvasGroup>();

        public bool Visible { get; private set; }

        protected void Show()
        {
            Visible = true;
            gameObject.SetActive(true);
            StopAllCoroutines();
            Group.interactable = Group.blocksRaycasts = true;
            Tween.Run(this, 0.18f, t => Group.alpha = t);
            if (content != null) Tween.Run(this, 0.45f, t => content.localScale = Vector3.one * Mathf.LerpUnclamped(0.75f, 1, t), Ease.OutBack);
        }

        public void Hide()
        {
            if (!Visible) { gameObject.SetActive(false); return; }
            Visible = false;
            Group.interactable = Group.blocksRaycasts = false;
            StopAllCoroutines();
            Tween.Run(this, 0.14f, t => Group.alpha = 1 - t, null, 0, () => gameObject.SetActive(false));
        }
    }
}
