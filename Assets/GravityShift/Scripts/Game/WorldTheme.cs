using UnityEngine;

namespace GravityShift
{
    /// <summary>Aspecto de un mundo: cielo, capas de parallax, terreno, decorado y música.</summary>
    [CreateAssetMenu(menuName = "Gravity Shift/Tema de mundo")]
    public sealed class WorldTheme : ScriptableObject
    {
        public string title;
        public Color accent = Color.white;

        [Header("Fondo")]
        public Color skyTop = Color.blue;
        public Color skyBottom = Color.cyan;
        [Range(0, 1)] public float rays = 0.35f;
        [Tooltip("De la más lejana a la más cercana")] public Sprite[] layers;

        [Header("Terreno")]
        public Material terrain;
        public Sprite lip;
        public Color outline = Color.black;

        [Header("Decorado")]
        public Sprite[] decor;
        [Range(0, 1)] public float decorDensity = 0.5f;

        [Header("Ambiente")]
        public Sprite dust;
        public Color dustColor = Color.white;
        public AudioClip music;
    }
}
