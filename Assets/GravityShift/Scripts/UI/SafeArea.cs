using UnityEngine;

namespace GravityShift
{
    /// <summary>Mantiene la interfaz fuera de muescas y barras del sistema.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        Rect last;
        Vector2Int screen;

        void OnEnable() => Apply();
        void Update() { if (Screen.safeArea != last || screen.x != Screen.width || screen.y != Screen.height) Apply(); }

        void Apply()
        {
            last = Screen.safeArea;
            screen = new Vector2Int(Screen.width, Screen.height);
            if (screen.x <= 0 || screen.y <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(last.xMin / screen.x, last.yMin / screen.y);
            rt.anchorMax = new Vector2(last.xMax / screen.x, last.yMax / screen.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
