using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Rebote y sonido para los botones normales.</summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] bool breathe;
        Selectable selectable;
        float goal = 1, scale = 1, velocity;

        void Awake() => selectable = GetComponent<Selectable>();
        void OnEnable() { goal = scale = 1; velocity = 0; }

        public void OnPointerDown(PointerEventData e)
        {
            if (selectable != null && !selectable.interactable) return;
            goal = 0.9f;
            Sfx.Play(Sound.Click);
        }

        public void OnPointerUp(PointerEventData e) => goal = 1;

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            Ease.Spring(ref scale, ref velocity, 420, 20, 420 * goal, dt);
            float b = breathe ? Mathf.Sin(Time.unscaledTime * 3) * 0.02f : 0;
            transform.localScale = new Vector3(scale + b, scale - b, 1);
        }
    }
}
