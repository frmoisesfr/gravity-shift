using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Selección de mundo y nivel.</summary>
    public sealed class MapScreen : UIPanel
    {
        [SerializeField] Button back;
        [SerializeField] TMP_Text stars;
        [SerializeField] ScrollRect scroll;
        [SerializeField] GridLayoutGroup grid;
        [SerializeField] WorldCard cardPrefab;
        WorldCard[] cards;
        GameApp app;

        void Awake() => back.onClick.AddListener(() => app.GoHome());

        public void Open(GameApp owner)
        {
            app = owner;
            Show();
            if (cards == null)
            {
                cards = new WorldCard[app.Catalog.worlds.Length];
                for (int i = 0; i < cards.Length; i++) cards[i] = Instantiate(cardPrefab, grid.transform);
            }
            for (int i = 0; i < cards.Length; i++) cards[i].Set(app, i);
            stars.text = $"{Progress.TotalStars}/{app.Catalog.LevelCount * 3}";
            app.Catalog.Get(app.NextPending(), out _, out int current);
            Canvas.ForceUpdateCanvases();
            Fit();
            scroll.verticalNormalizedPosition = 1 - current / Mathf.Max(1f, cards.Length - 1f);
        }

        void Update() => Fit();

        void Fit()
        {
            float width = ((RectTransform)grid.transform).rect.width;
            int columns = Mathf.Max(1, Mathf.FloorToInt((width + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
            if (grid.constraintCount != columns) grid.constraintCount = columns;
        }
    }
}
