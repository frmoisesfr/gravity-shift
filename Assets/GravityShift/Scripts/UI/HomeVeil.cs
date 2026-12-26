using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>
    /// Velo de la portada: atenúa el paisaje animado detrás del logotipo y los botones y lo deja ver
    /// en el centro. En vertical el degradado va de arriba abajo; en horizontal, de lado a lado.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HomeVeil : MaskableGraphic
    {
        [Tooltip("Opacidad de arriba (0) a abajo (1) con la pantalla vertical")]
        [SerializeField] AnimationCurve portrait = AnimationCurve.Linear(0, 0.7f, 1, 0.7f);
        [Tooltip("Opacidad de izquierda (0) a derecha (1) con la pantalla horizontal")]
        [SerializeField] AnimationCurve landscape = AnimationCurve.Linear(0, 0.7f, 1, 0.7f);

        const int Steps = 32;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            bool tall = r.height > r.width;
            for (int i = 0; i <= Steps; i++)
            {
                float k = i / (float)Steps;
                Color c = color;
                c.a *= Mathf.Clamp01((tall ? portrait : landscape).Evaluate(k));
                if (tall)
                {
                    float y = Mathf.Lerp(r.yMax, r.yMin, k);
                    mesh.AddVert(new Vector3(r.xMin, y), c, Vector2.zero);
                    mesh.AddVert(new Vector3(r.xMax, y), c, Vector2.zero);
                }
                else
                {
                    float x = Mathf.Lerp(r.xMin, r.xMax, k);
                    mesh.AddVert(new Vector3(x, r.yMin), c, Vector2.zero);
                    mesh.AddVert(new Vector3(x, r.yMax), c, Vector2.zero);
                }
                if (i == 0) continue;
                int v = i * 2;
                mesh.AddTriangle(v - 2, v - 1, v);
                mesh.AddTriangle(v, v - 1, v + 1);
            }
        }
    }
}
