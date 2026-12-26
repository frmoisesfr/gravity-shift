using UnityEngine;

namespace GravityShift
{
    /// <summary>
    /// Punta de la bufanda: una cadena de puntos que cae, ondea y se queda atrás al correr. Dibuja
    /// una cinta con grosor alrededor de la cadena.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class Scarf : MonoBehaviour
    {
        [Tooltip("Nudo del que cuelga")] [SerializeField] Transform knot;
        [SerializeField] float length = 0.36f;
        [SerializeField] Vector2 width = new Vector2(0.055f, 0.085f);
        [SerializeField] float thickness = 0.016f;
        [SerializeField] float weight = 7;
        [SerializeField] float drag = 5.5f;
        [SerializeField] float flutter = 5;
        [SerializeField] float offset;

        const int Points = 11, Sides = 10;
        readonly Vector3[] now = new Vector3[Points], before = new Vector3[Points];
        readonly Vector3[] vertices = new Vector3[Points * Sides + 1];
        Mesh mesh;
        bool placed;

        /// <summary>Sentido en el que cae: -1 hacia el suelo de la pantalla, 1 hacia el techo.</summary>
        public float Down { get; set; } = -1;

        /// <summary>Altura del suelo que no atraviesa; null en el aire.</summary>
        public float? Floor { get; set; }

        void Awake() => Build();

        void Build()
        {
            if (mesh != null) return;
            mesh = new Mesh { name = "Bufanda" };
            mesh.MarkDynamic();
            var tris = new int[(Points - 1) * Sides * 6 + Sides * 3];
            int t = 0;
            for (int i = 0; i < Points - 1; i++)
                for (int j = 0; j < Sides; j++)
                {
                    int a = i * Sides + j, b = i * Sides + (j + 1) % Sides;
                    tris[t++] = a; tris[t++] = a + Sides; tris[t++] = b;
                    tris[t++] = b; tris[t++] = a + Sides; tris[t++] = b + Sides;
                }
            for (int j = 0; j < Sides; j++)
            {
                tris[t++] = (Points - 1) * Sides + j; tris[t++] = Points * Sides; tris[t++] = (Points - 1) * Sides + (j + 1) % Sides;
            }
            var white = new Color[vertices.Length];
            for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            mesh.vertices = vertices;
            mesh.triangles = tris;
            mesh.colors = white;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        /// <summary>La recoloca de golpe, sin arrastrarla desde donde estaba.</summary>
        public void Place()
        {
            Vector3 p = knot.position;
            for (int i = 0; i < Points; i++) now[i] = before[i] = p + new Vector3(i * 0.012f, Down * i * length / (Points - 1), 0);
            placed = true;
        }

        public void Tick(float dt)
        {
            Build();
            if (!placed || (knot.position - now[0]).sqrMagnitude > 4) Place();
            float step = Mathf.Min(dt, 0.034f), keep = Mathf.Exp(-drag * step), size = knot.lossyScale.x, link = length / (Points - 1) * size;
            Vector3 pull = (knot.position - now[0]) / Mathf.Max(step, 1e-4f);
            float wind = Mathf.Clamp01(pull.magnitude / 5);
            now[0] = knot.position;
            for (int i = 1; i < Points; i++)
            {
                Vector3 speed = (now[i] - before[i]) * keep;
                before[i] = now[i];
                float wave = Mathf.Sin(Time.time * (6 + 9 * wind) - i * 1.05f + offset);
                Vector3 across = Vector3.Cross(pull.normalized, Vector3.forward);
                now[i] += speed + new Vector3(0, Down * weight * (1 - wind * 0.45f), 0) * step * step * 4 + across * (wave * flutter * wind * step * step * 5);
                now[i].x += Mathf.Sin(Time.time * 1.9f + offset - i * 0.6f) * 0.02f * step * (1 - wind);
            }
            for (int pass = 0; pass < 5; pass++)
                for (int i = 1; i < Points; i++)
                {
                    Vector3 d = now[i] - now[i - 1];
                    float l = Mathf.Max(d.magnitude, 1e-5f);
                    Vector3 fix = d * ((l - link) / l);
                    if (i == 1) now[i] -= fix;
                    else { now[i] -= fix * 0.5f; now[i - 1] += fix * 0.5f; }
                    now[i].z = Mathf.Lerp(now[i].z, knot.position.z, 0.25f);
                    if (Floor.HasValue && (now[i].y - Floor.Value) * Down > 0) now[i].y = Floor.Value;
                }
            Draw(size);
        }

        void Draw(float size)
        {
            Matrix4x4 local = transform.worldToLocalMatrix;
            for (int i = 0; i < Points; i++)
            {
                Vector3 along = (now[Mathf.Min(i + 1, Points - 1)] - now[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(along, Vector3.forward);
                side = side.sqrMagnitude < 1e-6f ? Vector3.right : side.normalized;
                // Se retuerce un poco para que no parezca una cinta plana.
                Vector3 front = Vector3.Cross(side, along);
                float twist = Mathf.Sin(Time.time * 3 + offset - i * 0.7f) * 0.45f;
                Vector3 s = side * Mathf.Cos(twist) + front * Mathf.Sin(twist), f = Vector3.Cross(s, along);
                float k = i / (Points - 1f), w = Mathf.Lerp(width.x, width.y, k) * 0.5f * size, h = thickness * size;
                if (i == Points - 1) { w *= 0.72f; h *= 0.6f; } // punta redondeada
                for (int j = 0; j < Sides; j++)
                {
                    float a = j * 2 * Mathf.PI / Sides;
                    vertices[i * Sides + j] = local.MultiplyPoint3x4(now[i] + s * (Mathf.Cos(a) * w) + f * (Mathf.Sin(a) * h));
                }
            }
            vertices[Points * Sides] = local.MultiplyPoint3x4(now[Points - 1] + (now[Points - 1] - now[Points - 2]).normalized * 0.012f * size);
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
