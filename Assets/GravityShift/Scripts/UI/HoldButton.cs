using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace GravityShift
{
    /// <summary>Botón táctil que responde al tocar, sin esperar a soltar. Admite varios dedos.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] RectTransform art;
        public UnityEvent<bool> onHold = new UnityEvent<bool>();
        public UnityEvent onPress = new UnityEvent();

        bool held;
        float scale = 1;

        public void OnPointerDown(PointerEventData e) { Set(true); onPress.Invoke(); }
        public void OnPointerUp(PointerEventData e) => Set(false);
        public void OnPointerExit(PointerEventData e) => Set(false);
        // Deslizar el dedo de una flecha a otra cambia de dirección.
        public void OnPointerEnter(PointerEventData e) { if (e.pointerPress != null && e.eligibleForClick || e.dragging) Set(true); }

        void OnDisable() => Set(false);

        void Set(bool value)
        {
            if (held == value) return;
            held = value;
            onHold.Invoke(value);
        }

        void Update()
        {
            scale = Mathf.Lerp(scale, held ? 0.88f : 1, 1 - Mathf.Exp(-28 * Time.unscaledDeltaTime));
            art.localScale = new Vector3(2 - scale, scale, 1) * (held ? 0.97f : 1);
        }
    }
}
