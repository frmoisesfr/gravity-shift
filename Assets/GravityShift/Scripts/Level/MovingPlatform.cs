using UnityEngine;

namespace GravityShift
{
    /// <summary>Plataforma que va y vuelve. Su posición depende solo del reloj del nivel.</summary>
    [ExecuteAlways]
    public sealed class MovingPlatform : MonoBehaviour
    {
        public int width = 2;
        public Vector2 travel = new Vector2(4, 0);
        public float speed = 2.4f;
        public float wait = 0.6f;
        [Tooltip("Colgada del techo: la superficie útil es la de abajo")] public bool hanging;

        [SerializeField] SpriteRenderer deck;
        [SerializeField] Transform art;
        [SerializeField] Transform[] jets;
        [SerializeField] BoxCollider2D box;

        public const float Thickness = 0.5f;
        Vector3 origin;
        Vector2 previous, current;
        bool ready;

        public Vector2 Delta { get; private set; }
        public Vector3 Origin => ready ? origin : transform.localPosition;
        public Vector2 Center => (Vector2)transform.position + new Vector2(width * 0.5f, 0);
        /// <summary>Posición base (esquina izquierda) en este instante.</summary>
        public float CurrentX => transform.position.x;

        public void Configure(int newWidth, Vector2 newTravel, float newSpeed, bool isHanging)
        {
            width = newWidth;
            travel = newTravel;
            speed = newSpeed;
            hanging = isHanging;
            Apply();
        }

        void OnValidate()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
#endif
        }

        public void Apply()
        {
            if (deck == null) return;
            width = Mathf.Max(1, width);
            // El origen es la superficie útil, a la izquierda.
            float y = hanging ? Thickness * 0.5f : -Thickness * 0.5f;
            art.localPosition = new Vector3(width * 0.5f, y, 0);
            art.localScale = new Vector3(1, hanging ? -1 : 1, 1);
            deck.size = new Vector2(width, 0.875f);
            box.offset = new Vector2(width * 0.5f, y);
            box.size = new Vector2(width - 0.06f, Thickness);
            for (int i = 0; i < jets.Length; i++) jets[i].localPosition = new Vector3((i * 2 - 1) * (width * 0.5f - 0.45f), -0.35f, 0);
        }

        public void ResetPlatform()
        {
            if (!ready) { origin = transform.localPosition; ready = true; }
            transform.localPosition = origin;
            previous = current = origin;
            Delta = Vector2.zero;
        }

        public void Tick(float clock)
        {
            float distance = travel.magnitude;
            if (distance < 0.01f) return;
            float leg = distance / speed, cycle = (leg + wait) * 2;
            float t = Mathf.Repeat(clock, cycle);
            float k = t < wait ? 0 : t < wait + leg ? (t - wait) / leg : t < wait * 2 + leg ? 1 : 1 - (t - wait * 2 - leg) / leg;
            previous = current;
            current = (Vector2)origin + travel * Ease.InOut(k);
            Delta = current - previous;
            transform.localPosition = current;
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !ready) return;
            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            Vector2 offset = Vector2.Lerp(previous, current, alpha) - current;
            float y = hanging ? Thickness * 0.5f : -Thickness * 0.5f;
            art.localPosition = new Vector3(width * 0.5f + offset.x, y + offset.y, 0);
            art.localRotation = Quaternion.Euler(0, 0, -Delta.x * 40);
            for (int i = 0; i < jets.Length; i++) jets[i].localScale = new Vector3(1, 0.8f + Mathf.Sin(Time.time * 30 + i * 2) * 0.2f, 1);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 a = transform.position + new Vector3(width * 0.5f, 0);
            Gizmos.DrawLine(a, a + (Vector3)travel);
            Gizmos.DrawWireCube(a + (Vector3)travel, new Vector3(width, Thickness, 0));
        }
    }
}
