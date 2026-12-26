using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Resultado del nivel: estrellas, objetivos, récord y confeti.</summary>
    public sealed class ResultPanel : UIPanel
    {
        [SerializeField] TMP_Text title, subtitle;
        [SerializeField] StarRow stars;
        [SerializeField] TMP_Text goalSaver, goalFast;
        [SerializeField] Image checkSaver, checkFast;
        [SerializeField] GameObject goals, points;
        [SerializeField] TMP_Text pointsText;
        [SerializeField] Button next, replay, menu;
        [SerializeField] TMP_Text nextLabel;
        [SerializeField] RectTransform rays;
        [SerializeField] UIConfetti confetti;
        [SerializeField] RankStrip rank;

        static readonly Color On = new Color(0.3f, 0.85f, 0.45f), Off = new Color(0.45f, 0.42f, 0.62f);
        GameApp app;
        bool over;

        void Awake()
        {
            next.onClick.AddListener(() => { if (over) app.PlayEndless(); else app.NextLevel(); });
            replay.onClick.AddListener(() => app.RestartLevel());
            menu.onClick.AddListener(() => { if (app.Mode == GameMode.Campaign) app.GoMap(); else app.GoHome(); });
        }

        static string Clock(float s) => Ranking.Clock(Mathf.RoundToInt(s * 1000));

        public void ShowWin(GameApp owner, Level level, int count, bool saver, bool fast, int flips, float time, bool record, int crystals)
        {
            app = owner;
            over = false;
            Show();
            bool endless = app.Mode == GameMode.Endless;
            title.text = count == 3 ? "¡PERFECTO!" : count == 2 ? "¡GENIAL!" : "¡CONSEGUIDO!";
            subtitle.text = record ? "¡Nuevo récord de tiempo!" : app.Mode == GameMode.Daily ? $"Racha de {Progress.DailyStreak} días" : level.title;
            stars.gameObject.SetActive(true);
            stars.Reveal(count, 0.35f);
            goals.SetActive(true);
            goalSaver.text = $"{flips} {(flips == 1 ? "cambio" : "cambios")}  <color=#8F88B8>máx. {level.parFlips}</color>";
            goalFast.text = $"{Clock(time)}  <color=#8F88B8>máx. {Clock(level.parTime)}</color>";
            checkSaver.color = saver ? On : Off;
            checkFast.color = fast ? On : Off;
            points.SetActive(true);
            pointsText.text = endless ? $"{app.Points} puntos\n<size=60%>+{crystals} cristales</size>" : $"+{crystals} cristales";
            replay.gameObject.SetActive(!endless);
            nextLabel.text = app.Mode == GameMode.Daily ? "Volver" : "Siguiente";
            confetti.Burst(count * 22);
            if (endless) rank.Hide();
            else rank.Show(app, app.Mode == GameMode.Daily ? RunRules.DailyBoard : RunRules.LevelBoard(app.LevelIndex));
        }

        public void ShowGameOver(GameApp owner, int score, int depth, bool record)
        {
            app = owner;
            over = true;
            Show();
            Sfx.Play(Sound.Lose);
            title.text = "FIN DEL VIAJE";
            subtitle.text = $"Llegaste al sector {depth}";
            stars.gameObject.SetActive(false);
            goals.SetActive(false);
            points.SetActive(true);
            pointsText.text = record ? $"{score} puntos\n<size=60%>¡Nuevo récord!</size>" : $"{score} puntos\n<size=60%>Récord {Progress.EndlessBest}</size>";
            rank.Hide();
            replay.gameObject.SetActive(false);
            nextLabel.text = "Otra vez";
            if (record) confetti.Burst(60);
        }

        void Update() => rays.Rotate(0, 0, 20 * Time.unscaledDeltaTime);
    }
}
