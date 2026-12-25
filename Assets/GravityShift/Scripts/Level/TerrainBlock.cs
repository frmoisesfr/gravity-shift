using UnityEngine;

namespace GravityShift
{
    /// <summary>
    /// Bloque de terreno redimensionable. Cambia "size" en el inspector y se ajustan solos
    /// el relleno, los bordes y el colisionador. El origen es su esquina inferior izquierda.
    /// </summary>
    [ExecuteAlways]
    public sealed class TerrainBlock : MonoBehaviour
    {
        public Vector2 size = new Vector2(4, 1);
        public bool top = true, bottom = true, left = true, right = true;

        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer topLip, bottomLip;
        [SerializeField] SpriteRenderer leftLine, rightLine;
        [SerializeField] BoxCollider2D box;

        const float Line = 0.07f;

        public Rect WorldRect => new Rect(transform.position, size);

        public void Configure(Vector2 newSize, bool t, bool b, bool l, bool r)
        {
            size = newSize;
            top = t; bottom = b; left = l; right = r;
            Apply();
        }

        public void SetTheme(WorldTheme theme)
        {
            if (theme == null) return;
            body.sharedMaterial = theme.terrain;
            topLip.sprite = bottomLip.sprite = theme.lip;
            leftLine.color = rightLine.color = theme.outline;
        }

        void OnValidate()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
#endif
        }

        public void Apply()
        {
            if (body == null || box == null) return;
            size = Vector2.Max(size, Vector2.one * 0.25f);
            body.transform.localPosition = size * 0.5f;
            body.transform.localScale = new Vector3(size.x, size.y, 1);
            box.offset = size * 0.5f;
            box.size = size;
            // El borde se adapta a bloques finos para no taparlos.
            float lip = Mathf.Min(1, size.y * 0.75f);
            Lip(topLip, top, size.y, lip);
            Lip(bottomLip, bottom, 0, -lip);
            Side(leftLine, left, 0);
            Side(rightLine, right, size.x - Line);
        }

        void Lip(SpriteRenderer r, bool on, float y, float scaleY)
        {
            r.enabled = on;
            r.transform.localPosition = new Vector3(size.x * 0.5f, y, 0);
            r.transform.localScale = new Vector3(1, scaleY, 1);
            r.size = new Vector2(size.x, 1);
        }

        void Side(SpriteRenderer r, bool on, float x)
        {
            r.enabled = on;
            r.transform.localPosition = new Vector3(x + Line * 0.5f, size.y * 0.5f, 0);
            r.transform.localScale = new Vector3(Line, size.y, 1);
        }
    }
}
