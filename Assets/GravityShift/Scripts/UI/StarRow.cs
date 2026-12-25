using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Tres estrellas, con animación opcional.</summary>
    public sealed class StarRow : MonoBehaviour
    {
        [SerializeField] Image[] stars;
        [SerializeField] Sprite full, empty;

        public void Set(int count)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].sprite = i < count ? full : empty;
                stars[i].rectTransform.localScale = Vector3.one;
            }
        }

        public void Reveal(int count, float delay)
        {
            Set(0);
            for (int i = 0; i < count; i++)
            {
                Image star = stars[i];
                int k = i;
                float d = delay + i * 0.32f;
                Tween.Run(this, 0.01f, _ => { }, null, d, () =>
                {
                    star.sprite = full;
                    Sfx.Play(Sound.Star, 1 + k * 0.14f);
                });
                Tween.Run(this, 0.6f, t => star.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1, t), Ease.OutElastic, d + 0.02f);
            }
        }
    }
}
