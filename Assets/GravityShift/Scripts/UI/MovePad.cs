using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace GravityShift
{
    /// <summary>
    /// Palanca invisible: aparece donde se apoya el dedo y mueve al robot al deslizarlo. La base
    /// sigue al dedo, así que basta un gesto corto para cambiar de sentido.
    /// </summary>
    public sealed class MovePad : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
    {
        [Tooltip("Recorrido mínimo antes de moverse, en unidades del lienzo")] [SerializeField] float deadZone = 14;
        [Tooltip("Recorrido para ir a toda velocidad")] [SerializeField] float fullZone = 60;
        [Tooltip("Distancia máxima entre el dedo y la base")] [SerializeField] float reach = 96;
        [SerializeField, Range(0, 1)] float slowest = 0.4f;
        [SerializeField] RectTransform stick, knob;
        [SerializeField] CanvasGroup art;
        public UnityEvent<float> onMove = new UnityEvent<float>();

        RectTransform rect;
        int finger;
        bool held;
        float origin, value;

        void Awake() { rect = (RectTransform)transform; art.alpha = 0; }

        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 p);
            return p;
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (held) return; // manda el primer dedo
            held = true;
            finger = e.pointerId;
            Vector2 p = Local(e);
            origin = p.x;
            stick.localPosition = p;
            knob.anchoredPosition = Vector2.zero;
            value = 0;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!held || e.pointerId != finger) return;
            Vector2 p = Local(e);
            origin = Mathf.Clamp(origin, p.x - reach, p.x + reach);
            float d = p.x - origin, size = Mathf.Abs(d);
            value = size < deadZone ? 0 : Mathf.Sign(d) * Mathf.Lerp(slowest, 1, Mathf.InverseLerp(deadZone, fullZone, size));
            stick.localPosition = new Vector2(origin, stick.localPosition.y);
            knob.anchoredPosition = new Vector2(d, 0);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (held && e.pointerId == finger) Release();
        }

        void OnDisable() { Release(); art.alpha = 0; }

        void Release()
        {
            held = false;
            value = 0;
            onMove.Invoke(0);
        }

        void Update()
        {
            // Se envía siempre: tras un reinicio el dedo apoyado sigue contando.
            if (held) onMove.Invoke(value);
            art.alpha = Mathf.MoveTowards(art.alpha, held ? 1 : 0, Time.unscaledDeltaTime * 7);
        }
    }
}
