using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Área que invierte, reduce, aumenta o bloquea la gravedad del robot.</summary>
    [ExecuteAlways]
    public sealed class GravityZone : MonoBehaviour
    {
        [SerializeField] ZoneKind kind;
        public Vector2 size = new Vector2(6, 9);
        [SerializeField] SpriteRenderer field;
        [SerializeField] SpriteRenderer icon;
        [SerializeField] BoxCollider2D box;
        [Header("Orden: Inverse, Low, High, Locked")]
        [SerializeField] Material[] materials;
        [SerializeField] Sprite[] icons;

        public ZoneKind Kind => kind;
        public Rect WorldRect => new Rect(transform.position, size);

        public void Configure(ZoneKind newKind, Vector2 newSize)
        {
            kind = newKind;
            size = newSize;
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
            if (field == null) return;
            field.sharedMaterial = materials[(int)kind];
            field.transform.localPosition = size * 0.5f;
            field.transform.localScale = new Vector3(size.x, size.y, 1);
            box.offset = size * 0.5f;
            box.size = size;
            icon.sprite = icons[(int)kind];
            icon.transform.localPosition = size * 0.5f;
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            float s = 1 + Mathf.Sin(Time.time * 2.5f) * 0.08f;
            icon.transform.localScale = Vector3.one * s;
        }
    }
}
