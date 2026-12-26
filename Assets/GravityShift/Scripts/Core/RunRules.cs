using System;

namespace GravityShift.Core
{
    /// <summary>
    /// Reglas del ranking mundial. Las comparten el juego y el servidor, que rechaza las marcas
    /// que nadie podría conseguir aunque caminara siempre a la velocidad máxima.
    /// </summary>
    public static class RunRules
    {
        public const string DailyBoard = "reto_diario";
        const string LevelPrefix = "nivel_";

        /// <summary>Una marca de más de una hora no dice nada del jugador.</summary>
        public const int SlowestMs = 3600000;

        /// <summary>Celdas que se perdonan por el tamaño del robot y de los objetos.</summary>
        const float Reach = 3;

        public static string LevelBoard(int index) => LevelPrefix + (index + 1).ToString("00");

        /// <summary>Posición del nivel en la campaña, o -1 si la tabla no es de un nivel.</summary>
        public static int LevelOf(string board)
        {
            if (board == null || !board.StartsWith(LevelPrefix, StringComparison.Ordinal)) return -1;
            return int.TryParse(board.Substring(LevelPrefix.Length), out int n) && LevelBoard(n - 1) == board ? n - 1 : -1;
        }

        /// <summary>Día del reto (aaaammdd) en hora universal: cambia a la vez en todo el mundo.</summary>
        public static int Day(DateTime utc) => utc.Year * 10000 + utc.Month * 100 + utc.Day;

        public static LevelSpec Daily(int day)
        {
            LevelSpec spec = LevelGenerator.Generate(day, 5 + day % 4, true);
            spec.Name = "Reto diario";
            return spec;
        }

        /// <summary>Milisegundos que harían falta como mínimo para tocar todos los cristales y salir.</summary>
        public static int FastestMs(LevelSpec level)
        {
            int start = 0, exit = 0, min = int.MaxValue, max = int.MinValue;
            for (int x = 0; x < level.Width; x++)
                for (int y = 0; y < level.Height; y++)
                    switch (level.Map[x, y])
                    {
                        case LevelSpec.Spawn: start = x; break;
                        case LevelSpec.ExitFloor: case LevelSpec.ExitCeiling: exit = x; break;
                        case LevelSpec.Crystal: min = Math.Min(min, x); max = Math.Max(max, x); break;
                    }
            if (min > max) min = max = start;
            int left = Math.Abs(start - min) + (max - min) + Math.Abs(max - exit);
            int right = Math.Abs(start - max) + (max - min) + Math.Abs(min - exit);
            float speed = LevelSolver.WalkSpeed, carry = 0;
            foreach (MoverSpec m in level.Movers) if (m.Dx != 0) carry = Math.Max(carry, m.Speed);
            return (int)(1000 * Math.Max(0, Math.Min(left, right) - Reach) / (speed + carry));
        }

        /// <summary>Comprueba una marca antes de guardarla.</summary>
        /// <param name="day">Día del reto jugado; se ignora en los niveles.</param>
        /// <param name="fastestDaily">Mínimo del reto de hoy; se calcula si vale 0.</param>
        public static bool Valid(string board, int ms, int day, DateTime utc, int fastestDaily = 0)
        {
            if (ms <= 0 || ms > SlowestMs) return false;
            if (board == DailyBoard)
                return day == Day(utc) && ms >= (fastestDaily > 0 ? fastestDaily : FastestMs(Daily(day)));
            int level = LevelOf(board);
            return level >= 0 && level < CampaignLimits.FastestMs.Length && ms >= CampaignLimits.FastestMs[level];
        }
    }
}
