using System;
using System.Collections.Generic;

namespace GravityShift.Core
{
    /// <summary>
    /// Genera laboratorios encadenando tramos y solo acepta los que el analizador puede resolver.
    /// La misma semilla y dificultad producen siempre el mismo nivel.
    /// </summary>
    public static class LevelGenerator
    {
        const int Floor = 2, Ceiling = LevelSpec.RoomHeight - 3;

        /// <param name="depth">Profundidad 1, 2, 3… Más profundidad: más tramos, peligros y menos margen.</param>
        public static LevelSpec Generate(int seed, int depth, bool timed = false)
        {
            depth = Math.Max(1, depth);
            int minFlips = Math.Min(2 + depth / 2, 8);
            int maxFlips = Math.Min(4 + depth, 13);
            LevelSpec fallback = null;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                var rng = new Rng(unchecked((uint)(seed * 73856093) ^ (uint)(depth * 19349663) ^ (uint)(attempt * 83492791)));
                LevelSpec level = Compose(rng, depth);
                int slack = depth < 4 ? 2 : 1;
                bool withClock = timed || depth % 4 == 0;
                float margin = Math.Max(1.7f, 2.4f - depth * 0.05f);
                if (!LevelText.Finish(level, slack, -1, withClock ? margin : 0)) continue;
                level.Name = "Sector " + depth;
                if (level.ParFlips >= minFlips && level.ParFlips <= maxFlips) return level;
                fallback = fallback ?? level;
            }
            return fallback ?? Simple(depth);
        }

        static LevelSpec Compose(Rng rng, int depth)
        {
            int segments = Math.Min(4 + depth / 2, 9);
            var columns = new List<Action<LevelSpec, int>>();
            var widths = new List<int>();
            bool lastOnFloor = rng.Chance(0.5f);
            int lastKind = -1;

            for (int i = 0; i < segments; i++)
            {
                int kinds = depth < 2 ? 3 : depth < 3 ? 5 : depth < 5 ? 7 : 8;
                int kind;
                do kind = rng.Range(0, kinds); while (kind == lastKind && kind > 1);
                lastKind = kind;
                bool onFloor = lastOnFloor = !lastOnFloor;
                int a = rng.Range(0, 1000), size = rng.Range(1, 3);
                switch (kind)
                {
                    case 0: case 1: Add(size + 4, (l, x) => Spikes(l, x + 2, size, onFloor, 1)); break;
                    case 2: Add(6, (l, x) => Wall(l, x + 2, 2, onFloor, 2 + a % 3)); break;
                    case 3: Add(10, (l, x) => { Zone(l, ZoneKind.Inverse, x + 1, 8); Spikes(l, x + 5, 1, onFloor, 1); }); break;
                    case 4: Add(10, (l, x) => Shelf(l, x + 1, 8, onFloor)); break;
                    case 5: Add(9, (l, x) => Pit(l, x + 1, 7, onFloor)); break;
                    case 6: Add(5, (l, x) => LevelText.AddLaser(l, x + 2, (a % 4) * 0.25f)); break;
                    default:
                        ZoneKind zone = a % 3 == 0 ? ZoneKind.Low : a % 3 == 1 ? ZoneKind.High : ZoneKind.Locked;
                        Add(9, (l, x) => { Zone(l, zone, x + 1, 7); Spikes(l, x + 4, 1, onFloor, 1); });
                        break;
                }
            }

            int width = 6;
            foreach (int w in widths) width += w;
            var level = new LevelSpec(width + 5);
            level.Map[2, Floor] = LevelSpec.Spawn;
            int at = 5;
            var starts = new List<int>();
            for (int i = 0; i < columns.Count; i++) { starts.Add(at); columns[i](level, at); at += widths[i]; }
            bool exitUp = depth > 2 && rng.Chance(0.35f);
            level.Map[level.Width - 3, exitUp ? Ceiling : Floor] = exitUp ? LevelSpec.ExitCeiling : LevelSpec.ExitFloor;

            int crystals = Math.Min(3 + depth / 4, 5);
            Scatter(level, rng, LevelSpec.Crystal, crystals);
            if (depth > 3 && rng.Chance(0.6f)) Scatter(level, rng, LevelSpec.Cell, 1);
            if (rng.Chance(0.45f)) PlaceVortex(level, rng);
            return level;

            void Add(int w, Action<LevelSpec, int> build) { widths.Add(w); columns.Add(build); }
        }

        static void Scatter(LevelSpec level, Rng rng, char what, int count)
        {
            int span = level.Width - 10;
            for (int i = 0; i < count; i++)
                for (int tries = 0; tries < 40; tries++)
                {
                    int x = 5 + span * i / count + rng.Range(0, Math.Max(1, span / count));
                    int roll = rng.Range(0, 5);
                    int y = roll < 2 ? Floor : roll < 4 ? Ceiling : rng.Range(4, 7);
                    if (level.At(x, y) != LevelSpec.Empty || Danger(level, x, y)) continue;
                    level.Map[x, y] = what;
                    break;
                }
        }

        static void PlaceVortex(LevelSpec level, Rng rng)
        {
            int x = level.Width / 3 + rng.Range(0, level.Width / 3);
            if (level.At(x, 6) == LevelSpec.Empty) level.Map[x, 6] = LevelSpec.Vortex;
        }

        static bool Danger(LevelSpec l, int x, int y) =>
            l.At(x, y - 1) == LevelSpec.SpikeUp || l.At(x, y + 1) == LevelSpec.SpikeDown ||
            l.At(x, y) == LevelSpec.FloorSpikes || l.At(x, y) == LevelSpec.CeilingSpikes || HasLaser(l, x);

        static bool HasLaser(LevelSpec l, int x)
        {
            foreach (LaserSpec s in l.Lasers) if (s.X == x) return true;
            return false;
        }

        static void Spikes(LevelSpec l, int x, int width, bool onFloor, int height)
        {
            for (int i = 0; i < width; i++) l.Map[x + i, onFloor ? Floor : Ceiling] = onFloor ? LevelSpec.SpikeUp : LevelSpec.SpikeDown;
        }

        static void Wall(LevelSpec l, int x, int width, bool onFloor, int height)
        {
            for (int i = 0; i < width; i++)
                for (int j = 0; j < height; j++)
                    l.Map[x + i, onFloor ? Floor + j : Ceiling - j] = LevelSpec.Solid;
        }

        static void Shelf(LevelSpec l, int x, int width, bool onFloor)
        {
            for (int i = 0; i < width; i++) l.Map[x + i, 5] = LevelSpec.Solid;
            Spikes(l, x + width / 2, 1, onFloor, 1);
        }

        static void Pit(LevelSpec l, int x, int width, bool onFloor)
        {
            int row = onFloor ? 1 : LevelSpec.RoomHeight - 2;
            for (int i = 0; i < width; i++)
            {
                l.Map[x + i, row] = onFloor ? LevelSpec.FloorSpikes : LevelSpec.CeilingSpikes;
                l.Map[x + i, onFloor ? Ceiling : Floor] = onFloor ? LevelSpec.CeilingSpikes : LevelSpec.FloorSpikes;
            }
            l.Movers.Add(new MoverSpec { X = x, Y = row, Width = 2, Dx = width - 2, Speed = 2.4f });
        }

        static void Zone(LevelSpec l, ZoneKind kind, int x, int width) =>
            l.Zones.Add(new ZoneSpec { Kind = kind, X = x, Y = 1, Width = width, Height = l.Height - 2 });

        static LevelSpec Simple(int depth)
        {
            var level = new LevelSpec(26) { Name = "Sector " + depth };
            level.Map[2, Floor] = LevelSpec.Spawn;
            level.Map[10, Floor] = LevelSpec.SpikeUp;
            level.Map[14, Ceiling] = LevelSpec.Crystal;
            level.Map[17, Ceiling] = LevelSpec.SpikeDown;
            level.Map[23, Floor] = LevelSpec.ExitFloor;
            LevelText.Finish(level, 1);
            return level;
        }
    }

    /// <summary>Aleatorio propio: idéntico en móvil, web y editor.</summary>
    public sealed class Rng
    {
        uint state;
        public Rng(uint seed) { state = seed == 0 ? 2463534242u : seed; for (int i = 0; i < 8; i++) Next(); }
        public uint Next() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state; }
        /// <summary>Entero en [min, max).</summary>
        public int Range(int min, int max) => max <= min ? min : min + (int)(Next() % (uint)(max - min));
        public bool Chance(float p) => Next() % 10000 < p * 10000;
    }
}
