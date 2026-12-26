using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Portada.</summary>
    public sealed class HomeScreen : UIPanel
    {
        [SerializeField] RectTransform logo;
        [SerializeField] Button play, map, endless, daily, robots, options, ranking;
        [SerializeField] TMP_Text playDetail, endlessDetail, dailyDetail, rankingDetail, stars;
        GameApp app;

        void Awake()
        {
            play.onClick.AddListener(() => app.PlayNext());
            map.onClick.AddListener(() => app.GoMap());
            endless.onClick.AddListener(() => app.PlayEndless());
            daily.onClick.AddListener(() => app.PlayDaily());
            robots.onClick.AddListener(() => app.OpenRobots());
            options.onClick.AddListener(() => app.OpenOptions());
            ranking.onClick.AddListener(() => app.OpenRanking(Progress.LatestBoard));
        }

        public void Open(GameApp owner)
        {
            app = owner;
            Show();
            Refresh();
        }

        public void Refresh()
        {
            app.Catalog.Get(app.NextPending(), out LevelCatalog.World w, out int world);
            playDetail.text = $"Mundo {world + 1} · {w.theme.title}";
            endlessDetail.text = Progress.EndlessBest > 0 ? $"Récord {Progress.EndlessBest}" : "Niveles infinitos";
            int streak = Progress.DailyStreak;
            dailyDetail.text = Progress.DailyDone ? $"¡Hecho! Racha {streak}" : streak > 0 ? $"Racha {streak}" : "Uno nuevo cada día";
            ranking.interactable = app.Ranking.Available;
            rankingDetail.text = app.Ranking.Joined ? Progress.Nickname : "Todo el mundo";
            stars.text = $"{Progress.TotalStars}/{app.Catalog.LevelCount * 3}";
        }

        void Update()
        {
            float t = Time.unscaledTime;
            logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 1.6f);
            logo.anchoredPosition = new Vector2(0, Mathf.Sin(t * 1.9f) * 12);
        }
    }
}
