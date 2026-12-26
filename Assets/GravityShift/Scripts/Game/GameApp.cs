using System;
using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    public enum GameMode { Campaign, Endless, Daily }

    /// <summary>Flujo general: portada, mapa, niveles, resultados y modos de juego.</summary>
    public sealed class GameApp : MonoBehaviour
    {
        [Header("Datos")]
        [SerializeField] GameSettings settings;
        [SerializeField] LevelCatalog catalog;
        [SerializeField] LevelKit kit;

        [Header("Mundo")]
        [SerializeField] Transform levelRoot;
        [SerializeField] LevelSession session;
        [SerializeField] Robot robot;
        [SerializeField] LevelCamera cam;
        [SerializeField] ParallaxBackground background;
        [SerializeField] HomeStage stage;
        [SerializeField] GameInput input;

        [Header("Interfaz")]
        [SerializeField] ScreenTransition transition;
        [SerializeField] HomeScreen home;
        [SerializeField] MapScreen map;
        [SerializeField] Hud hud;
        [SerializeField] PausePanel pause;
        [SerializeField] ResultPanel result;
        [SerializeField] OptionsPanel options;
        [SerializeField] WardrobePanel robots;
        [SerializeField] Toast toast;

        [Header("Ranking mundial")]
        [SerializeField] Ranking ranking;
        [SerializeField] RankingPanel rankingPanel;
        [SerializeField] NicknamePanel nickname;
        [SerializeField] NoticePanel notice;

        LevelSpec generated;
        Level level;
        int levelIndex, depth, lives, points, attempts, dailyDay;
        bool paused;

        public GameSettings Settings => settings;
        public LevelCatalog Catalog => catalog;
        public GameMode Mode { get; private set; }
        public int LevelIndex => levelIndex;
        public int Depth => depth;
        public int Lives => lives;
        public int Points => points;
        public LevelSession Session => session;
        public Robot Robot => robot;
        public GameInput Input => input;
        public HomeStage Stage => stage;
        public Ranking Ranking => ranking;
        public bool Busy => transition.Busy;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60f;
            Physics2D.simulationMode = SimulationMode2D.Script; // el robot se mueve con barridos propios
            session.Won += OnWon;
            session.Lost += OnLost;
            session.Message += toast.Show;
            session.Stuck += () => { toast.Show("Sin cambios suficientes: reinicia"); hud.PulseRestart(); };
            input.Restart += () => { if (session.Running && !paused) RestartLevel(); };
            input.Pause += TogglePause;
            input.Map += ToggleMap;
            ranking.Notice += notice.Open;
        }

        void Start()
        {
            ApplySkin();
            hud.Bind(this);
            ApplyControls();
            ShowHome();
            transition.OpenFromBlack();
            ranking.Sync();
        }

        void OnApplicationPause(bool lost) { if (lost && session.Running && !paused) TogglePause(); }

        /// <summary>Viste a los dos robots, el de la partida y el de la portada.</summary>
        public void ApplySkin()
        {
            Look look = settings.wardrobe.Current();
            robot.View.Dress(look);
            stage.Puppet.Dress(look);
        }

        /// <summary>Cambia entre gestos y botones en pantalla.</summary>
        public void ApplyControls()
        {
            input.ReleaseAll();
            cam.Gestures = !Progress.Buttons;
            hud.SetButtons(Progress.Buttons);
        }

        // ---------- Progreso ----------

        public bool WorldOpen(int world) =>
            Progress.TotalStars >= settings.worldStars[Mathf.Min(world, settings.worldStars.Length - 1)];

        public bool LevelOpen(int index)
        {
            catalog.Get(index, out _, out int world);
            return WorldOpen(world) && (index == catalog.FirstLevelOf(world) || Progress.Stars(index - 1) > 0);
        }

        /// <summary>Primer nivel abierto sin completar, o el último.</summary>
        public int NextPending()
        {
            for (int i = 0; i < catalog.LevelCount; i++) if (Progress.Stars(i) == 0 && LevelOpen(i)) return i;
            for (int i = 0; i < catalog.LevelCount; i++) if (Progress.Stars(i) < 3 && LevelOpen(i)) return i;
            return 0;
        }

        // ---------- Pantallas ----------

        public void GoHome() => transition.Play(ShowHome);
        public void GoMap() => transition.Play(() => { CloseLevel(); stage.Show(); map.Open(this); });

        void ShowHome()
        {
            CloseLevel();
            stage.Show();
            home.Open(this);
        }

        public void OpenOptions() => options.Open(this);
        public void OpenRanking(string board) => rankingPanel.Open(this, board);
        public void AskNickname(Action done) => nickname.Open(this, done);

        bool asked;

        /// <summary>Antes de la primera partida pide un apodo, para que todas las marcas se guarden solas.</summary>
        void Named(Action play)
        {
            if (asked || ranking.Joined || !ranking.Available) { play(); return; }
            asked = true;
            nickname.Open(this, play, play);
        }

        public void OpenRobots()
        {
            home.Hide();
            stage.Showcase = true;
            robots.Open(this);
        }

        public void CloseRobots()
        {
            robots.Hide();
            stage.Showcase = false;
            ApplySkin();
            home.Open(this);
        }

        void CloseLevel()
        {
            Pause(false);
            session.Unload();
            if (level != null) Destroy(level.gameObject);
            level = null;
            hud.Hide();
            result.Hide();
            pause.Hide();
            map.Hide();
            home.Hide();
        }

        // ---------- Partidas ----------

        public void PlayNext() => PlayCampaign(NextPending());

        public void PlayCampaign(int index) => Named(() => transition.Play(() =>
        {
            Mode = GameMode.Campaign;
            levelIndex = index;
            attempts = 0;
            Level prefab = catalog.Get(index, out LevelCatalog.World world, out _);
            StartLevel(world.theme, () => Instantiate(prefab, levelRoot));
        }));

        public void PlayEndless() => Named(() => transition.Play(() =>
        {
            Mode = GameMode.Endless;
            depth = 1;
            points = 0;
            lives = settings.endlessLives;
            endlessSeed = Environment.TickCount & 0xFFFF;
            StartGenerated(LevelGenerator.Generate(endlessSeed, depth), depth - 1);
        }));

        int endlessSeed;

        public void PlayDaily() => Named(() => transition.Play(() =>
        {
            Mode = GameMode.Daily;
            attempts = 0;
            dailyDay = Progress.TodaySeed;
            StartGenerated(RunRules.Daily(dailyDay), dailyDay);
        }));

        void StartGenerated(LevelSpec spec, int themeIndex)
        {
            generated = spec;
            WorldTheme theme = catalog.worlds[(themeIndex & 0x7FFFFFFF) % catalog.worlds.Length].theme;
            StartLevel(theme, () => kit.Build(generated, theme, levelRoot));
        }

        void StartLevel(WorldTheme theme, Func<Level> create)
        {
            CloseLevel();
            stage.Hide();
            level = create();
            background.SetTheme(theme);
            Sfx.PlayMusic(theme.music);
            WorldFx.SetRoom(2, level.height - 2);
            session.Load(level);
            cam.Frame(level, robot.Motor);
            hud.Open(theme);
            // Primero se enseña el camino desde la salida; un toque lo salta.
            float distance = Mathf.Abs(level.Exit.transform.position.x - level.Spawn.transform.position.x);
            cam.Intro(level.Exit.transform.position.x, Mathf.Clamp(distance / 16f, 1f, 2.6f), () =>
            {
                session.Begin();
                if (!string.IsNullOrEmpty(level.hint)) toast.ShowHint(level.hint);
                else if (level.timeLimit > 0) toast.Show("¡Contrarreloj!");
            });
            hud.Banner(Mode == GameMode.Campaign ? $"{theme.title}  {levelIndex - WorldStart() + 1}" : ModeTitle(), level.title);
        }

        string ModeTitle() => Mode == GameMode.Endless ? "Sin fin" : DateTime.UtcNow.ToString("dd/MM/yyyy");

        int WorldStart()
        {
            catalog.Get(levelIndex, out _, out int world);
            return catalog.FirstLevelOf(world);
        }

        public void SkipIntro() => cam.SkipIntro();

        public void RestartLevel()
        {
            if (level == null || cam.InIntro) return;
            if (cam.MapView) ToggleMap();
            Pause(false);
            pause.Hide();
            result.Hide();
            attempts++;
            session.Restart();
        }

        public void NextLevel()
        {
            if (Mode == GameMode.Endless)
            {
                transition.Play(() => { depth++; StartGenerated(LevelGenerator.Generate(endlessSeed + depth * 31, depth), depth - 1); });
                return;
            }
            if (Mode == GameMode.Daily) { GoHome(); return; }
            int next = levelIndex + 1;
            if (next < catalog.LevelCount && LevelOpen(next)) PlayCampaign(next);
            else GoMap();
        }

        void OnWon()
        {
            float time = session.Elapsed;
            int flips = robot.Gravity.FlipsUsed;
            int stars = ScoreRules.Stars(flips, time, level.parFlips, level.parTime, out bool saver, out bool fast);
            bool record = false;
            if (Mode == GameMode.Campaign) record = Progress.Complete(levelIndex, stars, time);
            else if (Mode == GameMode.Daily) record = Progress.CompleteDaily(dailyDay, time);
            else points += ScoreRules.EndlessPoints(depth, stars);
            int crystals = session.Crystals * (Mode == GameMode.Daily ? settings.dailyCrystals : 1);
            Progress.Earn(crystals);
            result.ShowWin(this, level, stars, saver, fast, flips, time, record, crystals);
        }

        void OnLost(bool byTime)
        {
            if (byTime) toast.Show("¡Se acabó el tiempo!");
            if (Mode == GameMode.Endless)
            {
                lives--;
                hud.Refresh();
                if (lives <= 0)
                {
                    bool record = Progress.SubmitEndless(points, depth);
                    result.ShowGameOver(this, points, depth, record);
                    return;
                }
            }
            RestartLevel();
        }

        // ---------- Pausa y mapa ----------

        public void TogglePause()
        {
            if (level == null || Busy || result.Visible || cam.InIntro) return;
            if (paused) { pause.Hide(); Pause(false); }
            else { Pause(true); pause.Open(this); }
        }

        void Pause(bool value)
        {
            paused = value;
            WorldFx.Paused = value || cam.MapView;
            input.ReleaseAll();
        }

        public void ToggleMap()
        {
            if (level == null || paused || result.Visible || cam.InIntro) return;
            cam.MapView = !cam.MapView;
            WorldFx.Paused = cam.MapView;
            hud.SetMapMode(cam.MapView);
        }

        void Update() => cam.MapPan = cam.MapView ? input.Move : 0;
    }
}
