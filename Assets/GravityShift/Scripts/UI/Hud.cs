using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Marcadores y mandos durante la partida.</summary>
    public sealed class Hud : UIPanel
    {
        [Header("Marcadores")]
        [SerializeField] TMP_Text crystals;
        [SerializeField] TMP_Text energy;
        [SerializeField] TMP_Text time;
        [SerializeField] TMP_Text lives;
        [SerializeField] RectTransform crystalChip, energyChip, timeChip, livesChip, gravityArrow;
        [SerializeField] Image energyFill, timeFill, vortexFill;
        [SerializeField] RectTransform restart;
        [SerializeField] Button skipIntro;
        [SerializeField] GameObject playControls, flipControl, mapBadge;
        [SerializeField] CanvasGroup gestures;
        [SerializeField] GestureGuide guide;
        FlipPad flipPad;
        [SerializeField] Image vortexBar;

        [Header("Cartel del nivel")]
        [SerializeField] RectTransform banner;
        [SerializeField] CanvasGroup bannerGroup;
        [SerializeField] TMP_Text bannerSmall, bannerBig;

        GameApp app;
        int shownCrystals = -1, shownEnergy = -1, shownTime = -1;
        float arrow, pulse;
        Color energyColor;
        bool buttons, mapMode;

        public void Bind(GameApp owner)
        {
            app = owner;
            energyColor = energyFill.color;
            app.Session.Changed += Refresh;
            app.Session.Restarted += () => { pulse = 0; Refresh(); };
            app.Robot.Gravity.EnergyChanged += Refresh;
            app.Robot.Gravity.Denied += _ => Pop(energyChip, 1.35f);
            guide.Bind(app.Input, app.Robot.Gravity);
            skipIntro.onClick.AddListener(app.SkipIntro);
            flipPad = gestures.GetComponentInChildren<FlipPad>(true);
        }

        public void Open(WorldTheme theme)
        {
            Show();
            shownCrystals = shownEnergy = shownTime = -1;
            pulse = 0;
            SetMapMode(false);
            Refresh();
        }

        public void SetMapMode(bool on)
        {
            mapMode = on;
            mapBadge.SetActive(on);
            ShowControls();
        }

        /// <summary>Con botones se ven las flechas; sin ellos se juega con gestos.</summary>
        public void SetButtons(bool on)
        {
            buttons = on;
            ShowControls();
        }

        void ShowControls()
        {
            playControls.SetActive(buttons);
            flipControl.SetActive(buttons && !mapMode);
            gestures.gameObject.SetActive(!buttons);
        }

        public void PulseRestart() => pulse = 6;

        public void Refresh()
        {
            Level level = app.Session.Level;
            if (level == null) return;
            if (shownCrystals != app.Session.Crystals)
            {
                if (app.Session.Crystals > 0) Pop(crystalChip, 1.3f);
                shownCrystals = app.Session.Crystals;
                crystals.text = $"{shownCrystals}/{level.CrystalCount}";
            }
            int e = app.Robot.Gravity.Energy;
            if (shownEnergy != e)
            {
                if (shownEnergy >= 0) Pop(energyChip, 1.2f);
                shownEnergy = e;
                energy.text = e.ToString();
                energyFill.color = e == 0 ? new Color(0.95f, 0.25f, 0.35f) : energyColor;
            }
            bool endless = app.Mode == GameMode.Endless;
            livesChip.gameObject.SetActive(endless);
            if (endless) lives.text = app.Lives.ToString();
        }

        void Pop(RectTransform chip, float amount) =>
            Tween.Run(this, 0.4f, t => chip.localScale = Vector3.one * Mathf.LerpUnclamped(amount, 1, t), Ease.OutElastic);

        public void Banner(string small, string big)
        {
            bannerSmall.text = small;
            bannerBig.text = big;
            banner.gameObject.SetActive(true);
            Tween.Run(this, 0.5f, t => { banner.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1, t); bannerGroup.alpha = Mathf.Clamp01(t * 1.5f); }, Ease.OutBack, 0.35f);
            Tween.Run(this, 0.3f, t => bannerGroup.alpha = Mathf.Min(bannerGroup.alpha, 1 - t), Ease.Linear, 2.4f, () => banner.gameObject.SetActive(false));
        }

        void Update()
        {
            Level level = app.Session.Level;
            if (level == null) return;
            skipIntro.gameObject.SetActive(!app.Session.Running && Visible && app.Session.Elapsed <= 0);

            // Durante la presentación, el toque la salta en lugar de jugar.
            gestures.blocksRaycasts = !skipIntro.gameObject.activeSelf;
            // Un toque tardío para saltarla no debe gastar un cambio de gravedad.
            flipPad.enabled = app.Session.Elapsed > 0.35f;
            guide.Visible = !buttons && !mapMode && app.Session.Running;

            bool timed = level.timeLimit > 0;
            float value = timed ? app.Session.TimeLeft : app.Session.Elapsed;
            int tenths = timed ? Mathf.CeilToInt(value) : Mathf.FloorToInt(value);
            if (tenths != shownTime)
            {
                shownTime = tenths;
                time.SetText("{0}:{1:00}", (float)(tenths / 60), (float)(tenths % 60));
                if (timed && tenths <= 5 && app.Session.Running) Pop(timeChip, 1.3f);
            }
            timeFill.color = timed ? (value <= 5 ? new Color(0.95f, 0.25f, 0.35f) : new Color(1, 0.62f, 0.18f)) : new Color(0.36f, 0.32f, 0.7f);

            arrow = Mathf.MoveTowardsAngle(arrow, app.Robot.Gravity.EffectiveSign > 0 ? 180 : 0, Time.unscaledDeltaTime * 900);
            gravityArrow.localRotation = Quaternion.Euler(0, 0, arrow);
            vortexFill.fillAmount = vortexBar.fillAmount = app.Session.VortexLeft / app.Settings.vortexSeconds;

            pulse = Mathf.Max(0, pulse - Time.unscaledDeltaTime);
            restart.localScale = Vector3.one * (1 + (pulse > 0 ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6)) * 0.22f : 0));
        }
    }
}
