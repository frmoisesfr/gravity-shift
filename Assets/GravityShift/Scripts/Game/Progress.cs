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
        }

        static Data data;
        static Data D => data ?? (data = Load());

        static Data Load()
        {
            try { return JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key, "{}")) ?? new Data(); }
            catch (ArgumentException) { return new Data(); }
        }

        /// <summary>Empieza de cero y no guarda nada en el dispositivo (para las pruebas).</summary>
        public static bool InMemory
        {
            get => inMemory;
            set { inMemory = value; data = value ? new Data() : null; }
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

        public static int Skin { get => D.skin; set { D.skin = value; Save(); } }
        public static bool Sound { get => D.sound; set { D.sound = value; Save(); } }
        public static bool Music { get => D.music; set { D.music = value; Save(); } }
        public static bool Effects { get => D.effects; set { D.effects = value; Save(); } }

        public static void Erase() { data = new Data(); Save(); }
    }
}
