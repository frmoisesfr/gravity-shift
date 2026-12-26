using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Tarjeta de un artículo del vestuario: retrato, precio o marca de puesto.</summary>
    public sealed class WardrobeCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image frame, inner;
        [SerializeField] RawImage portrait;
        [SerializeField] GameObject trailArt;
        [SerializeField] Image[] trailSprites;
        [SerializeField] TMP_Text title;
        [SerializeField] GameObject price, stars, worn;
        [SerializeField] TMP_Text priceText, starsText;
        [SerializeField] Color plain = new Color(0.36f, 0.31f, 0.72f), picked = new Color(1, 0.82f, 0.25f);

        public Cosmetic Item { get; private set; }

        public void Set(Cosmetic item, Look look, RobotStudio studio, UnityEngine.Events.UnityAction pick)
        {
            Item = item;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(pick);
            title.text = item.name;
            var trail = item as TrailStyle;
            portrait.gameObject.SetActive(trail == null);
            trailArt.SetActive(trail != null);
            if (trail == null) { portrait.texture = studio.Shoot(look); return; }
            for (int i = 0; i < trailSprites.Length; i++)
            {
                float k = i / (trailSprites.Length - 1f);
                Color c = trail.suitColors ? Color.Lerp(look.suit.light, look.suit.color, k) : trail.gradient.Evaluate(k * 0.75f);
                c.a = 1 - k * 0.55f;
                trailSprites[i].color = i == 0 && trail.particle != null ? trail.particleColor : c;
                if (i == 0 && trail.particle != null) trailSprites[i].sprite = trail.particle;
            }
        }

        public void Mark(bool isPicked, bool isWorn)
        {
            bool open = Progress.Unlocked(Item);
            frame.color = isPicked ? picked : plain;
            inner.color = open ? new Color(0.27f, 0.22f, 0.58f) : new Color(0.17f, 0.13f, 0.38f);
            worn.SetActive(isWorn);
            price.SetActive(!open && Item.price > 0);
            stars.SetActive(!open && Item.price <= 0);
            priceText.text = Item.price.ToString();
            starsText.text = Item.stars.ToString();
        }
    }
}
