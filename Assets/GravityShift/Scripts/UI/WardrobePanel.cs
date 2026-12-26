using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>
    /// Vestuario. El robot de la portada se prueba al momento lo que se toca; lo que ya es del
    /// jugador queda puesto y lo demás se compra con cristales o se abre con estrellas.
    /// </summary>
    public sealed class WardrobePanel : UIPanel
    {
        [SerializeField] WardrobeCard cardPrefab;
        [SerializeField] RobotStudio studio;
        [SerializeField] RectTransform grid;
        [SerializeField] ScrollRect scroll;
        [Tooltip("En el orden de CosmeticKind")] [SerializeField] Button[] tabs;
        [SerializeField] Image[] tabFaces;
        [SerializeField] Button close, buy, upgrade;
        [SerializeField] Image buyFace, upgradeFace;
        [SerializeField] TMP_Text title, status, buyText, upgradeText, wallet, stars;
        [SerializeField] RectTransform walletChip;
        [SerializeField] GameObject levels;
        [SerializeField] Image[] levelPips;
        [SerializeField] Color tabOn = new Color(1, 0.7f, 0.12f), tabOff = new Color(0.42f, 0.36f, 0.78f);
        [SerializeField] Color buyOn = new Color(0.21f, 0.77f, 0.42f), buyOff = new Color(0.45f, 0.42f, 0.62f);

        static readonly string[] LevelNames = { "Básico", "Pulido", "Estelar" };
        readonly List<WardrobeCard> cards = new List<WardrobeCard>();
        GameApp app;
        Look trying;
        CosmeticKind kind;
        Cosmetic picked;

        Wardrobe Wardrobe => app.Settings.wardrobe;

        void Awake()
        {
            close.onClick.AddListener(() => app.CloseRobots());
            buy.onClick.AddListener(Buy);
            upgrade.onClick.AddListener(Upgrade);
            for (int i = 0; i < tabs.Length; i++)
            {
                CosmeticKind k = (CosmeticKind)i;
                tabs[i].onClick.AddListener(() => ShowTab(k));
            }
        }

        public void Open(GameApp owner)
        {
            app = owner;
            Show();
            ShowTab(CosmeticKind.Suit);
        }

        public void ShowTab(CosmeticKind value)
        {
            kind = value;
            trying = Wardrobe.Current(); // lo que solo se estaba probando se devuelve
            picked = Wardrobe.Worn(kind);
            IReadOnlyList<Cosmetic> items = Wardrobe.Items(kind);
            while (cards.Count < items.Count) cards.Add(Instantiate(cardPrefab, grid));
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].gameObject.SetActive(i < items.Count);
                if (i >= items.Count) continue;
                Cosmetic item = items[i];
                Look look = With(item);
                if (kind == CosmeticKind.Suit) look.hat = Wardrobe.hats[0]; // que el gorro no tape el dibujo del traje
                cards[i].Set(item, look, studio, () => Pick(item));
            }
            for (int i = 0; i < tabFaces.Length; i++) tabFaces[i].color = i == (int)kind ? tabOn : tabOff;
            scroll.verticalNormalizedPosition = 1;
            Refresh();
        }

        Look With(Cosmetic item)
        {
            Look l = trying;
            switch (item)
            {
                case Suit s: l.suit = s; l.level = Progress.SuitLevel(s.id); break;
                case Hat h: l.hat = h; break;
                case EyeStyle e: l.eyes = e; break;
                case TrailStyle t: l.trail = t; break;
            }
            return l;
        }

        /// <summary>Se lo prueba y, si ya está disponible, se lo queda puesto.</summary>
        public void Pick(Cosmetic item)
        {
            picked = item;
            trying = With(item);
            if (Progress.Unlocked(item)) Wear(item);
            app.Stage.Puppet.Celebrate();
            Refresh();
        }

        void Wear(Cosmetic item)
        {
            Progress.Wear(kind, item.id);
            app.ApplySkin();
        }

        public void Buy()
        {
            if (!Progress.Buy(picked)) { Deny(); return; }
            Wear(picked);
            Party();
        }

        public void Upgrade()
        {
            int level = Progress.SuitLevel(picked.id);
            if (level >= Wardrobe.MaxLevel) return;
            if (!Progress.Upgrade(picked.id, Wardrobe.upgradePrices[level])) { Deny(); return; }
            trying = With(picked);
            app.ApplySkin();
            Look look = trying;
            look.hat = Wardrobe.hats[0];
            foreach (WardrobeCard c in cards) if (c.Item == picked) c.Set(picked, look, studio, () => Pick(c.Item));
            Party();
        }

        void Party()
        {
            Sfx.Play(Sound.Unlock);
            Vfx.Play(VfxKind.Win, app.Stage.Puppet.transform.position);
            app.Stage.Puppet.Celebrate();
            Refresh();
        }

        void Deny()
        {
            Sfx.Play(Sound.Denied);
            Tween.Run(this, 0.4f, t => walletChip.localScale = Vector3.one * Mathf.LerpUnclamped(1.3f, 1, t), Ease.OutElastic);
        }

        void Refresh()
        {
            app.Stage.Puppet.Dress(trying);
            string worn = Wardrobe.Worn(kind).id;
            foreach (WardrobeCard c in cards) if (c.gameObject.activeSelf) c.Mark(c.Item == picked, c.Item.id == worn);
            wallet.text = Progress.Crystals.ToString();
            stars.text = Progress.TotalStars.ToString();
            title.text = picked.name;

            bool open = Progress.Unlocked(picked), sale = !open && picked.price > 0;
            buy.gameObject.SetActive(sale);
            buyText.text = $"Comprar  {picked.price}";
            buyFace.color = Progress.Crystals >= picked.price ? buyOn : buyOff;

            bool suit = open && kind == CosmeticKind.Suit;
            int level = suit ? Progress.SuitLevel(picked.id) : 0;
            levels.SetActive(suit);
            for (int i = 0; i < levelPips.Length; i++) levelPips[i].color = i <= level ? tabOn : buyOff;
            bool more = suit && level < Wardrobe.MaxLevel;
            upgrade.gameObject.SetActive(more);
            if (more)
            {
                int cost = Wardrobe.upgradePrices[level];
                upgradeText.text = $"Mejorar  {cost}";
                upgradeFace.color = Progress.Crystals >= cost ? buyOn : buyOff;
            }
            status.text =
                sale ? Progress.Crystals >= picked.price ? "Pruébatelo antes de comprar" : $"Te faltan {picked.price - Progress.Crystals} cristales" :
                !open ? $"Consigue {picked.stars} estrellas para abrirlo" :
                suit ? $"Nivel {level + 1} · {LevelNames[level]}" : "Puesto";
        }
    }
}
