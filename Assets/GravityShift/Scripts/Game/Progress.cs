using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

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
        public static float BestTime(int level) => level < D.times.Count ? D.times[level] : 0;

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

        static string Day(DateTime d) => d.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        public static int TodaySeed => int.Parse(Day(DateTime.Now));
        public static bool DailyDone => D.dailyDone == Day(DateTime.Now);
        /// <summary>Días seguidos completados; se pierde si se salta un día.</summary>
        public static int DailyStreak => DailyDone || D.dailyDone == Day(DateTime.Now.AddDays(-1)) ? D.dailyStreak : 0;

        public static void CompleteDaily()
        {
            if (DailyDone) return;
            D.dailyStreak = DailyStreak + 1;
            D.dailyDone = Day(DateTime.Now);
            Save();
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
