using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace GravityShift
{
    /// <summary>Zona de toque: responde al apoyar el dedo en cualquier punto y dibuja una onda.</summary>
    public sealed class FlipPad : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] RectTransform ripple;
        [SerializeField] CanvasGroup art;
        public UnityEvent onTap = new UnityEvent();
        float age = 1;

        void Awake() => art.alpha = 0;
        void OnDisable() { age = 1; art.alpha = 0; }

        public void OnPointerDown(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out Vector2 p);
            ripple.localPosition = p;
            age = 0;
            onTap.Invoke();
        }

        void Update()
        {
            if (age >= 1) return;
            age = Mathf.Min(1, age + Time.unscaledDeltaTime * 3.2f);
            float k = Ease.OutCubic(age);
            ripple.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.25f, k);
            art.alpha = 1 - k;
        }
    }
}
