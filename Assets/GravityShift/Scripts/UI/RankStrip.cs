using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Puesto en el ranking al terminar un nivel, con el rival que va justo delante.</summary>
    public sealed class RankStrip : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text title, detail;
        [SerializeField] Image face;
        [SerializeField] Color plain = new Color(0.2f, 0.16f, 0.49f), invite = new Color(0.94f, 0.33f, 0.62f), top = new Color(0.91f, 0.54f, 0.07f);
        GameApp app;
        string board;
        int ticket;

        void Awake() => button.onClick.AddListener(() =>
        {
            if (app.Ranking.Joined) app.OpenRanking(board);
            else app.AskNickname(Load);
        });

        void OnDisable() => ticket++;

        public void Hide() => gameObject.SetActive(false);

        public void Show(GameApp owner, string table)
        {
            app = owner;
            board = table;
            gameObject.SetActive(app.Ranking != null && app.Ranking.Available);
            if (!gameObject.activeSelf) return;
            if (app.Ranking.Joined) Load();
            else Write("Entra en el ranking mundial", "Elige un apodo y compara tu marca", invite);
        }

        async void Load()
        {
            int mine = ++ticket;
            Write("Buscando tu puesto…", $"Tu mejor marca: {Ranking.Clock(Progress.BestMs(board))}", plain);
            try
            {
                Standing s = await app.Ranking.Send(board);
                if (this == null || mine != ticket) return;
                if (!s.Accepted) Write("Ranking mundial", board == RunRules.DailyBoard ? "Este reto ya ha terminado" : "No se ha podido validar la marca", plain);
                else Write($"Puesto {s.Rank} de {s.Total}", Ranking.Describe(s), s.Rank <= 3 ? top : plain);
                if (s.Accepted) Tween.Run(this, 0.4f, t => transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1, t), Ease.OutBack);
            }
            catch (Exception e)
            {
                Debug.Log("Ranking: " + e.Message);
                if (this != null && mine == ticket) Write("Sin conexión con el ranking", "Tu marca se enviará más tarde", plain);
            }
        }

        void Write(string a, string b, Color c)
        {
            title.text = a;
            detail.text = b;
            face.color = c;
        }
    }
}
