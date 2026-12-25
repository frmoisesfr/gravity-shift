using UnityEngine;

namespace GravityShift
{
    /// <summary>Cielo, tres capas de parallax infinitas y polvo ambiental que cae según la gravedad.</summary>
    public sealed class ParallaxBackground : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] SpriteRenderer sky;
        [SerializeField] SpriteRenderer[] layers;
        [Tooltip("0 = se mueve con el nivel, 1 = quieto respecto a la cámara")]
        [SerializeField] float[] depth = { 0.88f, 0.68f, 0.42f };
        [SerializeField] float[] drift = { 0.15f, 0, 0 };
        [SerializeField] ParticleSystem dust;

        const float LayerWidth = 16;
        MaterialPropertyBlock block;
        float sign = -1;

        public WorldTheme Theme { get; private set; }

        public void SetTheme(WorldTheme theme)
        {
            Theme = theme;
            block = block ?? new MaterialPropertyBlock();
            sky.material.SetColor("_Top", theme.skyTop);
            sky.material.SetColor("_Bottom", theme.skyBottom);
            sky.material.SetFloat("_Rays", theme.rays);
            cam.backgroundColor = theme.skyBottom;
            for (int i = 0; i < layers.Length; i++) layers[i].sprite = theme.layers[i];
            ParticleSystem.MainModule main = dust.main;
            Color c = theme.dustColor;
            main.startColor = new ParticleSystem.MinMaxGradient(c, new Color(c.r, c.g, c.b, c.a * 0.4f));
            ParticleSystem.TextureSheetAnimationModule sheet = dust.textureSheetAnimation;
            sheet.SetSprite(0, theme.dust);
            dust.Clear();
            dust.Play();
        }

        public void SetGravity(float value) => sign = value;

        void LateUpdate()
        {
            Vector3 c = cam.transform.position;
            float h = cam.orthographicSize * 2, w = h * cam.aspect;
            sky.transform.position = new Vector3(c.x, 5.5f, 0);
            sky.transform.localScale = new Vector3(w * 1.25f, 10, 1);
            float width = Mathf.Ceil(w * 1.3f / LayerWidth + 2) * LayerWidth;
            for (int i = 0; i < layers.Length; i++)
            {
                float offset = Mathf.Repeat(c.x * depth[i] + Time.time * drift[i], LayerWidth);
                float baseX = Mathf.Round((c.x - offset) / LayerWidth) * LayerWidth;
                layers[i].transform.position = new Vector3(baseX + offset, 1.9f - i * 0.12f, 0);
                if (!Mathf.Approximately(layers[i].size.x, width)) layers[i].size = new Vector2(width, 7);
            }

            dust.transform.position = new Vector3(c.x, 5.5f, 0);
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.scale = new Vector3(w + 4, 7, 1);
            ParticleSystem.VelocityOverLifetimeModule v = dust.velocityOverLifetime;
            v.y = Mathf.Lerp(v.y.constant, sign * 0.9f, Time.deltaTime * 3);
        }
    }
}
