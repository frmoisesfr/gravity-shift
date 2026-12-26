using UnityEngine;

namespace GravityShift
{
    /// <summary>Dos colocaciones para un mismo elemento: pantalla vertical y horizontal.</summary>
    [ExecuteAlways]
    public sealed class AdaptiveRect : MonoBehaviour
    {
        [System.Serializable]
        public struct Pose
        {
            public Vector2 anchorMin, anchorMax, pivot, position, size;
            public float scale;
        }

        /// <summary>Proporción a partir de la cual la colocación horizontal se ve a tamaño completo.</summary>
        const float FullAspect = 1.7f;

        public Pose portrait, landscape;
        [Tooltip("No reducir en pantallas casi cuadradas")] public bool keepSize;
        int width, height;

        void OnEnable() => width = 0;

        void Update()
        {
            if (Screen.width == width && Screen.height == height) return;
            width = Screen.width;
            height = Screen.height;
            bool wide = width > height;
            Pose p = wide ? landscape : portrait;
            // En tabletas y ventanas casi cuadradas se reduce para que nada se pise.
            float fit = wide && !keepSize ? Mathf.Min(1, width / (height * FullAspect)) : 1;
            var rt = (RectTransform)transform;
            rt.anchorMin = p.anchorMin;
            rt.anchorMax = p.anchorMax;
            rt.pivot = p.pivot;
            rt.anchoredPosition = p.position * fit;
            rt.sizeDelta = p.size;
            rt.localScale = Vector3.one * (p.scale <= 0 ? 1 : p.scale) * fit;
        }
    }
}
