using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Ranking mundial: reto de hoy y récords de cada nivel.</summary>
    public sealed class RankingPanel : UIPanel
    {
        [SerializeField] Button close, today, levels, previous, next, play, rename, retry;
        [SerializeField] Image todayFace, levelsFace;
        [SerializeField] TMP_Text heading, message, playLabel, renameLabel;
        [SerializeField] ScrollRect scroll;
        [SerializeField] RankingRow rowPrefab;
        [SerializeField] RankingRow me;
        [SerializeField] TMP_Text meHint;
        [SerializeField] Color tabOn = new Color(1, 0.7f, 0.12f), tabOff = new Color(0.42f, 0.36f, 0.78f);

        readonly List<RankingRow> pool = new List<RankingRow>();
        GameApp app;
        bool daily;
        int level, ticket;

        string Board => daily ? RunRules.DailyBoard : RunRules.LevelBoard(level);

        void Awake()
        {
            close.onClick.AddListener(Hide);
            today.onClick.AddListener(() => { daily = true; Load(); });
            levels.onClick.AddListener(() => { daily = false; Load(); });
            previous.onClick.AddListener(() => Step(-1));
            next.onClick.AddListener(() => Step(1));
            retry.onClick.AddListener(Load);
            rename.onClick.AddListener(() => app.AskNickname(Load));
            play.onClick.AddListener(() =>
            {
                Hide();
                if (daily) app.PlayDaily(); else app.PlayCampaign(level);
            });
        }

        void OnDisable() => ticket++;

        public void Open(GameApp owner, string board)
        {
            app = owner;
            daily = board == RunRules.DailyBoard;
            level = daily ? Progress.LastLevel >= 0 ? Progress.LastLevel : app.NextPending() : RunRules.LevelOf(board);
            Show();
            Load();
        }

        void Step(int by)
        {
            level = (level + by + app.Catalog.LevelCount) % app.Catalog.LevelCount;
            Load();
        }

        async void Load()
        {
            int mine = ++ticket;
            todayFace.color = daily ? tabOn : tabOff;
            levelsFace.color = daily ? tabOff : tabOn;
            previous.gameObject.SetActive(!daily);
            next.gameObject.SetActive(!daily);
            bool open = daily || app.LevelOpen(level);
            play.interactable = open;
            playLabel.text = open ? "Jugar" : "Bloqueado";
            renameLabel.text = app.Ranking.Joined ? Progress.Nickname : "Elegir apodo";
            if (!daily)
            {
                Level prefab = app.Catalog.Get(level, out _, out int world);
                heading.text = $"{world + 1}-{level - app.Catalog.FirstLevelOf(world) + 1}  {prefab.title}";
            }
            foreach (RankingRow row in pool) row.gameObject.SetActive(false);
            me.gameObject.SetActive(false);
            meHint.text = "";
            Say("Cargando…", false);
            try
            {
                RankingTable table = await app.Ranking.Read(Board);
                if (this == null || mine != ticket) return;
                Fill(table);
            }
            catch (Exception e)
            {
                Debug.Log("Ranking: " + e.Message);
                if (this != null && mine == ticket) Say("No hay conexión con el ranking", true);
            }
        }

        void Fill(RankingTable table)
        {
            Say(table.Rows.Count == 0 ? daily && Progress.LastLevel >= 0 ? "Nadie ha completado hoy el reto.\nTus récords están en «Niveles»" : "Todavía no hay marcas.\n¡Estrena la tabla!" : "", false);
            while (pool.Count < table.Rows.Count) pool.Add(Instantiate(rowPrefab, scroll.content));
            for (int i = 0; i < table.Rows.Count; i++)
            {
                pool[i].Set(table.Rows[i]);
                pool[i].gameObject.SetActive(true);
            }
            scroll.verticalNormalizedPosition = 1;
            me.gameObject.SetActive(table.Me != null);
            if (table.Me != null) me.Set(table.Me);
            else meHint.text = !app.Ranking.Joined ? "Elige un apodo para aparecer aquí" : daily ? "Completa el reto para aparecer aquí" : "Supera el nivel para aparecer aquí";
        }

        void Say(string text, bool canRetry)
        {
            message.text = text;
            retry.gameObject.SetActive(canRetry);
        }

        void Update()
        {
            if (!daily) return;
            TimeSpan left = DateTime.UtcNow.Date.AddDays(1) - DateTime.UtcNow;
            heading.text = $"Termina en {left.Hours}:{left.Minutes:00}:{left.Seconds:00}";
        }
    }
}
