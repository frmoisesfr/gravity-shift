using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Progreso guardado en el dispositivo.</summary>
    [AutoStaticsCleanup]
    public static partial class Progress
    {
        const string Key = "gravityshift.save.v1";

        [Serializable]
        sealed class Data
        {
            public List<int> stars = new List<int>();
            public List<float> times = new List<float>();
            public int skin;
            public int endlessBest, endlessDepth;
            public string dailyDone = "";
            public int dailyStreak;
            public bool sound = true, music = true, effects = true;
            public int crystals;
            public bool crystalsCounted;
            public List<string> owned = new List<string>();
            public List<string> upgrades = new List<string>(); // el traje aparece una vez por mejora
            public List<string> worn = new List<string>();     // un id por CosmeticKind
            public bool buttons, knowsMove, knowsFlip;
            public string nickname = "";
            public List<int> sent = new List<int>(); // última marca enviada de cada nivel
            public int dailyDay, dailyMs, dailySent;
            public long noticeRead;
            public bool nameWaiting;   // apodo elegido sin conexión
            public string lastBoard = "";
        }

        static Data data;
        static Data D => data ?? (data = Load());

        static Data Load()
        {
            Data d;
            try { d = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key, "{}")) ?? new Data(); }
            catch (ArgumentException) { d = new Data(); }
            if (!d.crystalsCounted)
            {
                // Partidas anteriores al vestuario: reciben los cristales de los niveles ya superados.
                foreach (int s in d.stars) if (s > 0) d.crystals += 3;
                d.crystalsCounted = true;
            }
            return d;
        }

        /// <summary>Empieza de cero y no guarda nada en el dispositivo (para las pruebas).</summary>
        public static bool InMemory
        {
            get => inMemory;
            set { inMemory = value; data = value ? new Data { crystalsCounted = true } : null; }
        }
        static bool inMemory;

        static void Save()
        {
            if (inMemory) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static int Stars(int level) => level < D.stars.Count ? D.stars[level] : 0;
        public static float BestTime(int level) => level >= 0 && level < D.times.Count ? D.times[level] : 0;

        public static int TotalStars
        {
            get { int n = 0; foreach (int s in D.stars) n += s; return n; }
        }

        /// <summary>Guarda el resultado si mejora. Devuelve true si hay récord de tiempo.</summary>
        public static bool Complete(int level, int stars, float time)
        {
            while (D.stars.Count <= level) D.stars.Add(0);
            while (D.times.Count <= level) D.times.Add(0);
            bool record = D.times[level] > 0 && time < D.times[level];
            D.stars[level] = Mathf.Max(D.stars[level], stars);
            if (D.times[level] <= 0 || time < D.times[level]) D.times[level] = time;
            D.lastBoard = RunRules.LevelBoard(level);
            Save();
            return record;
        }

        public static int EndlessBest => D.endlessBest;
        public static int EndlessDepth => D.endlessDepth;

        public static bool SubmitEndless(int points, int depth)
        {
            bool record = points > D.endlessBest;
            D.endlessBest = Mathf.Max(points, D.endlessBest);
            D.endlessDepth = Mathf.Max(depth, D.endlessDepth);
            Save();
            return record;
        }

        // El día cambia a medianoche en hora universal para que todo el mundo juegue el mismo reto.
        static string Day(DateTime d) => RunRules.Day(d).ToString();
        public static int TodaySeed => RunRules.Day(DateTime.UtcNow);
        public static bool DailyDone => D.dailyDone == Day(DateTime.UtcNow);
        /// <summary>Días seguidos completados; se pierde si se salta un día.</summary>
        public static int DailyStreak => DailyDone || D.dailyDone == Day(DateTime.UtcNow.AddDays(-1)) ? D.dailyStreak : 0;
        /// <summary>Día al que corresponde la mejor marca guardada del reto.</summary>
        public static int DailyDay => D.dailyDay;

        /// <summary>Guarda la marca del reto. Devuelve true si mejora otra del mismo día.</summary>
        public static bool CompleteDaily(int day, float time)
        {
            int ms = Mathf.RoundToInt(time * 1000);
            bool again = D.dailyDay == day, record = again && ms < D.dailyMs;
            if (!again) { D.dailyDay = day; D.dailySent = 0; }
            if (!again || record) D.dailyMs = ms;
            if (!DailyDone && day == TodaySeed)
            {
                D.dailyStreak = DailyStreak + 1;
                D.dailyDone = Day(DateTime.UtcNow);
            }
            D.lastBoard = RunRules.DailyBoard;
            Save();
            return record;
        }

        // ---------- Ranking ----------

        /// <summary>Apodo del ranking; vacío si no participa.</summary>
        public static string Nickname { get => D.nickname ?? ""; set { D.nickname = value; Save(); } }
        /// <summary>Fecha del último aviso del servicio que se ha mostrado.</summary>
        public static long NoticeRead { get => D.noticeRead; set { D.noticeRead = value; Save(); } }

        /// <summary>Mejor marca de una tabla en milisegundos, o 0.</summary>
        public static int BestMs(string board) =>
            board == RunRules.DailyBoard ? D.dailyMs : Mathf.RoundToInt(BestTime(RunRules.LevelOf(board)) * 1000);

        /// <summary>El apodo todavía no ha llegado al servicio.</summary>
        public static bool NameWaiting { get => D.nameWaiting; set { D.nameWaiting = value; Save(); } }

        /// <summary>Último nivel con marca, o -1.</summary>
        public static int LastLevel
        {
            get
            {
                if (!string.IsNullOrEmpty(D.lastBoard) && D.lastBoard != RunRules.DailyBoard) return RunRules.LevelOf(D.lastBoard);
                for (int i = D.times.Count - 1; i >= 0; i--) if (D.times[i] > 0) return i;
                return -1;
            }
        }

        /// <summary>Tabla en la que el jugador tiene su marca más reciente; si no hay ninguna, el reto de hoy.</summary>
        public static string LatestBoard =>
            LastLevel < 0 || (D.lastBoard == RunRules.DailyBoard && DailyDone) ? RunRules.DailyBoard : RunRules.LevelBoard(LastLevel);

        public static void MarkSent(string board, int ms)
        {
            if (board == RunRules.DailyBoard) D.dailySent = ms;
            else
            {
                int level = RunRules.LevelOf(board);
                while (D.sent.Count <= level) D.sent.Add(0);
                D.sent[level] = ms;
            }
            Save();
        }

        /// <summary>Tablas con una marca mejor que la última enviada.</summary>
        public static List<string> Unsent()
        {
            var list = new List<string>();
            if (D.dailyMs > 0 && D.dailyDay == TodaySeed && (D.dailySent == 0 || D.dailyMs < D.dailySent)) list.Add(RunRules.DailyBoard);
            for (int i = 0; i < D.times.Count; i++)
            {
                int best = BestMs(RunRules.LevelBoard(i)), sent = i < D.sent.Count ? D.sent[i] : 0;
                if (best > 0 && (sent == 0 || best < sent)) list.Add(RunRules.LevelBoard(i));
            }
            return list;
        }

        // ---------- Vestuario ----------

        // Los seis robots de la primera versión se guardaban por posición.
        static readonly string[] OldSkins = { "chispa", "menta", "coral", "uva", "limon", "nebula" };

        public static int Crystals => D.crystals;
        public static void Earn(int amount) { D.crystals += amount; Save(); }

        public static bool Unlocked(Cosmetic item) =>
            item.price > 0 ? D.owned.Contains(item.id) : TotalStars >= item.stars;

        public static bool Buy(Cosmetic item)
        {
            if (Unlocked(item) || item.price <= 0 || D.crystals < item.price) return false;
            D.crystals -= item.price;
            D.owned.Add(item.id);
            Save();
            return true;
        }

        public static int SuitLevel(string suit)
        {
            int n = 0;
            foreach (string s in D.upgrades) if (s == suit) n++;
            return Mathf.Min(n, Wardrobe.MaxLevel);
        }

        public static bool Upgrade(string suit, int price)
        {
            if (SuitLevel(suit) >= Wardrobe.MaxLevel || D.crystals < price) return false;
            D.crystals -= price;
            D.upgrades.Add(suit);
            Save();
            return true;
        }

        public static string Worn(CosmeticKind kind)
        {
            int i = (int)kind;
            if (i < D.worn.Count && !string.IsNullOrEmpty(D.worn[i])) return D.worn[i];
            return kind == CosmeticKind.Suit ? OldSkins[Mathf.Clamp(D.skin, 0, OldSkins.Length - 1)] : "";
        }

        public static void Wear(CosmeticKind kind, string id)
        {
            while (D.worn.Count <= (int)kind) D.worn.Add("");
            D.worn[(int)kind] = id;
            Save();
        }

        // ---------- Ajustes ----------

        /// <summary>Muestra flechas y botón de gravedad en lugar de los gestos.</summary>
        public static bool Buttons { get => D.buttons; set { D.buttons = value; Save(); } }
        public static bool KnowsMove { get => D.knowsMove; set { D.knowsMove = value; Save(); } }
        public static bool KnowsFlip { get => D.knowsFlip; set { D.knowsFlip = value; Save(); } }
        public static bool Sound { get => D.sound; set { D.sound = value; Save(); } }
        public static bool Music { get => D.music; set { D.music = value; Save(); } }
        public static bool Effects { get => D.effects; set { D.effects = value; Save(); } }

        public static void Erase() { data = new Data { crystalsCounted = true }; Save(); }
    }
}
