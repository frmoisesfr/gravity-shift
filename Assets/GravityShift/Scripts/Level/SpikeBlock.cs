using UnityEngine;

namespace GravityShift
{
    /// <summary>Bloque gruñón con pinchos arriba (o abajo). Sin cuerpo es una tira de pinchos.</summary>
    [ExecuteAlways]
    public sealed class SpikeBlock : MonoBehaviour
    {
        public Vector2Int size = Vector2Int.one;
        public bool pointsDown;
        public bool hasBody = true;

        [SerializeField] Transform flip;
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer face;
        [SerializeField] SpriteRenderer spikes;
        [SerializeField] BoxCollider2D solid;
        [SerializeField] BoxCollider2D lethal;
        [SerializeField] Sprite faceOpen, faceBlink;

        public const float SpikeHeight = 0.45f;
        float blinkAt;

        public void Configure(Vector2Int newSize, bool down, bool withBody)
        {
            size = newSize;
            pointsDown = down;
            hasBody = withBody;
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
            if (flip == null) return;
            size = Vector2Int.Max(size, Vector2Int.one);
            float w = size.x, h = hasBody ? size.y : 0;
            // Todo cuelga de "flip", que se voltea para los pinchos del techo.
            flip.localPosition = new Vector3(0, pointsDown ? size.y : 0, 0);
            flip.localScale = new Vector3(1, pointsDown ? -1 : 1, 1);
            body.enabled = face.enabled = solid.enabled = hasBody;
            body.transform.localPosition = new Vector3(w * 0.5f, h * 0.5f, 0);
            body.size = new Vector2(w, Mathf.Max(h, 0.1f));
            solid.offset = new Vector2(w * 0.5f, h * 0.5f);
            solid.size = new Vector2(w, Mathf.Max(h, 0.1f));
            face.transform.localPosition = new Vector3(w * 0.5f, h * 0.5f, 0);
            face.flipY = pointsDown;
            spikes.transform.localPosition = new Vector3(w * 0.5f, h - 0.03f, 0);
            spikes.size = new Vector2(w, SpikeHeight);
            // Zona letal algo menor que el dibujo para que sea justa.
            lethal.offset = new Vector2(w * 0.5f, h + SpikeHeight * 0.35f);
            lethal.size = new Vector2(w - 0.24f, SpikeHeight * 0.7f);
        }

        void Start() => blinkAt = Time.time + Random.Range(1f, 4f);

        void Update()
        {
            if (!Application.isPlaying || !hasBody) return;
            bool blink = Time.time > blinkAt;
            face.sprite = blink ? faceBlink : faceOpen;
            if (Time.time > blinkAt + 0.14f) blinkAt = Time.time + Random.Range(1.5f, 4.5f);
            float s = 1 + Mathf.Sin(Time.time * 3 + transform.position.x) * 0.03f;
            spikes.transform.localScale = new Vector3(1, s * (1 + WorldFx.Vortex * 0.15f * Mathf.Sin(Time.time * 12)), 1);
        }
    }
}
