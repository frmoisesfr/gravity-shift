using System;
using System.Collections.Generic;
using System.Globalization;

namespace GravityShift.Core
{
    /// <summary>
    /// Lee niveles en texto. Cada nivel empieza con "@ Nombre". Las filas son "y|contenido"
    /// (y = 1..9, sin las paredes laterales). "z|" marca zonas por columna (i, l, h, k),
    /// "l|" marca láseres (L, M) y "clave valor" fija opciones (hint, energy, time, slack).
    /// </summary>
    public static class LevelText
    {
        const float MoverSpeed = 2.4f;

        public static List<LevelSpec> ParseAll(string text)
        {
            var levels = new List<LevelSpec>();
            List<string> block = null;
            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                string line = raw.TrimEnd();
                if (line.Length == 0 || line.StartsWith("//")) continue;
                if (line[0] == '@')
                {
                    if (block != null) levels.Add(Parse(block));
                    block = new List<string>();
                }
                block?.Add(line);
            }
            if (block != null) levels.Add(Parse(block));
            return levels;
        }

        static LevelSpec Parse(List<string> lines)
        {
            int width = 0;
            foreach (string l in lines)
                if (l.Length > 2 && l[1] == '|') width = Math.Max(width, l.Length - 2);

            var level = new LevelSpec(width + 2) { Name = lines[0].Substring(1).Trim() };
            string zones = null, lasers = null;
            int slack = 1, energy = -1;
            float timeFactor = 0;

            foreach (string l in lines)
            {
                if (l[0] == '@') continue;
                if (l.Length > 1 && l[1] == '|')
                {
                    string row = l.Substring(2);
                    if (l[0] == 'z') { zones = row; continue; }
                    if (l[0] == 'l') { lasers = row; continue; }
                    int y = l[0] - '0';
                    if (y < 1 || y > 9) throw new FormatException($"Fila no válida en «{level.Name}»: {l}");
                    for (int i = 0; i < row.Length; i++) level.Map[i + 1, y] = row[i];
                    continue;
                }
                int space = l.IndexOf(' ');
                string key = space < 0 ? l : l.Substring(0, space);
                string value = space < 0 ? "" : l.Substring(space + 1).Trim();
                switch (key)
                {
                    case "hint": level.Hint = value; break;
                    case "slack": slack = int.Parse(value); break;
                    case "energy": energy = int.Parse(value); break;
                    case "time": timeFactor = float.Parse(value, CultureInfo.InvariantCulture); break;
                    default: throw new FormatException($"Opción desconocida en «{level.Name}»: {l}");
                }
            }

            ReadMovers(level);
            if (zones != null) ReadZones(level, zones);
            if (lasers != null) ReadLasers(level, lasers);
            Finish(level, slack, energy, timeFactor);
            return level;
        }

        /// <summary>Calcula solución mínima, energía inicial y tiempos de referencia.</summary>
        public static bool Finish(LevelSpec level, int slack, int energy = -1, float timeFactor = 0)
        {
            var best = LevelSolver.Solve(level, 40);
            if (!best.Solved) return false;
            level.ParFlips = best.Flips;
            // El analizador no cuenta la espera a las plataformas: se añade un viaje y medio por cada una.
            float wait = 0;
            foreach (MoverSpec m in level.Movers) wait += 1.5f * (Math.Max(Math.Abs(m.Dx), Math.Abs(m.Dy)) / m.Speed + 0.6f);
            level.ParTime = (float)Math.Ceiling(best.Seconds * 1.35f + 3f + wait);
            level.TimeLimit = timeFactor > 0 ? (float)Math.Ceiling(best.Seconds * timeFactor + 4f + wait) : 0;
            level.Energy = energy >= 0 ? energy : Math.Max(1, best.Flips + slack - level.Count(LevelSpec.Cell));
            // Con celdas obligatorias la energía inicial puede quedarse corta según el orden.
            while (!LevelSolver.Solve(level, level.Energy).Solved) level.Energy++;
            level.ParFlips = LevelSolver.Solve(level, level.Energy).Flips;
            return true;
        }

        static void ReadMovers(LevelSpec level)
        {
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    if (level.Map[x, y] != '=') continue;
                    int w = 0;
                    while (level.At(x + w, y) == '=') w++;
                    var m = new MoverSpec { X = x, Y = y, Width = w, Speed = MoverSpeed };
                    while (level.At(x + w + m.Dx, y) == '-') m.Dx++;
                    if (m.Dx == 0) while (level.At(x - 1 + m.Dx, y) == '-') m.Dx--;
                    while (level.At(x, y + 1 + m.Dy) == '|') m.Dy++;
                    if (m.Dy == 0) while (level.At(x, y - 1 + m.Dy) == '|') m.Dy--;
                    level.Movers.Add(m);

                    // Un hueco abierto en suelo o techo tiene pinchos en el fondo.
                    char fill = y <= 1 ? LevelSpec.FloorSpikes : y >= level.Height - 2 ? LevelSpec.CeilingSpikes : LevelSpec.Empty;
                    int x0 = Math.Min(x, x + m.Dx), x1 = Math.Max(x + w, x + w + m.Dx);
                    for (int i = x0; i < x1; i++) level.Map[i, y] = fill;
                    for (int j = Math.Min(0, m.Dy); j <= Math.Max(0, m.Dy); j++)
                        if (j != 0) level.Map[x, y + j] = LevelSpec.Empty;
                }
        }

        static void ReadZones(LevelSpec level, string row)
        {
            for (int i = 0; i < row.Length; i++)
            {
                int kind = "ilhk".IndexOf(row[i]);
                if (kind < 0) continue;
                int start = i;
                while (i + 1 < row.Length && row[i + 1] == row[start]) i++;
                level.Zones.Add(new ZoneSpec
                {
                    Kind = (ZoneKind)kind, X = start + 1, Y = 1, Width = i - start + 1, Height = level.Height - 2
                });
            }
        }

        static void ReadLasers(LevelSpec level, string row)
        {
            for (int i = 0; i < row.Length; i++)
            {
                if (row[i] != 'L' && row[i] != 'M') continue;
                AddLaser(level, i + 1, row[i] == 'M' ? 0.5f : 0f);
            }
        }

        public static void AddLaser(LevelSpec level, int x, float phase, float on = 1.1f, float off = 1.5f)
        {
            int y0 = 2, y1 = level.Height - 3;
            level.Lasers.Add(new LaserSpec { X = x, Y0 = y0, Y1 = y1, On = on, Off = off, Phase = phase });
        }
    }
}
