using System;
using System.Collections.Generic;

namespace GravityShift.Core
{
    public enum StepKind { Start, Walk, Flip, Ride }

    public struct SolverStep
    {
        public StepKind Kind;
        /// <summary>Celda en la que termina el paso, ya con los pies apoyados.</summary>
        public int X, Y;
        /// <summary>Celda de la columna a la que camina, antes de caer (solo Walk).</summary>
        public int EntryY;
        public int Gravity;
    }

    public sealed class SolverResult
    {
        public bool Solved;
        public int Flips;
        public float Seconds;
        public List<SolverStep> Path = new List<SolverStep>();
    }

    /// <summary>
    /// Busca la solución con menos cambios de gravedad. Es conservador: supone caídas verticales
    /// y cambios solo con los pies apoyados, así que si encuentra camino el jugador también puede.
    /// </summary>
    public static class LevelSolver
    {
        public const float WalkSpeed = 5.5f;
        const int MaxPickups = 10;

        sealed class Grid
        {
            public int W, H;
            public bool[,] Solid, Lethal, Lift, Locked;
            public int[,] Pull;     // +1 normal, -1 invertida
            public int[,] Pickup;   // bit + 1, 0 si no hay
            public bool[,] Exit;
            public int CrystalMask, CellMask;
        }

        struct Node { public int Prev, Flips, Cost; public SolverStep Step; public int Mask; }

        public static SolverResult Solve(LevelSpec level, int energy)
        {
            level.Find(LevelSpec.Spawn, out int sx, out int sy);
            return Solve(level, energy, sx, sy, -1, null);
        }

        /// <param name="gravity">-1 hacia abajo, +1 hacia arriba.</param>
        /// <param name="taken">Celdas (x, y) ya recogidas, o null.</param>
        public static SolverResult Solve(LevelSpec level, int energy, int sx, int sy, int gravity, HashSet<(int, int)> taken)
        {
            var result = new SolverResult();
            Grid g = Build(level, out var bits);
            if (sx < 0) return result;

            int mask = 0;
            if (taken != null)
                foreach (var kv in bits) if (taken.Contains(kv.Key)) mask |= 1 << kv.Value;
            // La energía de las celdas ya recogidas viene incluida en "energy".
            int already = Bits(mask & g.CellMask);

            var nodes = new List<Node>();
            var best = new Dictionary<long, int>();
            var queue = new BucketQueue();

            int y0 = sy;
            if (!Settle(g, sx, ref y0, gravity, ref mask)) return result;
            Push(new SolverStep { Kind = StepKind.Start, X = sx, Y = y0, EntryY = sy, Gravity = gravity }, mask, 0, 0, -1);

            while (queue.Pop(out int id))
            {
                Node n = nodes[id];
                SolverStep s = n.Step;
                if (best[Key(s, n.Mask)] < Score(n.Flips, n.Cost)) continue;

                if (g.Exit[s.X, s.Y] && (n.Mask & g.CrystalMask) == g.CrystalMask)
                {
                    result.Solved = true;
                    result.Flips = n.Flips;
                    result.Seconds = n.Cost / 100f;
                    for (int i = id; i >= 0; i = nodes[i].Prev) result.Path.Add(nodes[i].Step);
                    result.Path.Reverse();
                    return result;
                }

                for (int d = -1; d <= 1; d += 2)
                {
                    int x = s.X + d, y = s.Y, m = n.Mask;
                    if (Blocked(g, x, y) || g.Lethal[x, y]) continue;
                    Take(g, x, y, ref m);
                    // Al cruzar una salida abierta también se termina.
                    if (g.Exit[x, y] && (m & g.CrystalMask) == g.CrystalMask)
                    {
                        Push(new SolverStep { Kind = StepKind.Walk, X = x, Y = y, EntryY = y, Gravity = s.Gravity }, m, n.Flips, n.Cost + 18, id);
                        continue;
                    }
                    if (!Settle(g, x, ref y, s.Gravity, ref m)) continue;
                    Push(new SolverStep { Kind = StepKind.Walk, X = x, Y = y, EntryY = s.Y, Gravity = s.Gravity },
                        m, n.Flips, n.Cost + 18 + FallCost(y - s.Y), id);
                }

                // Subir o bajar con un elevador.
                int pull = s.Gravity * g.Pull[s.X, s.Y];
                if (Lift(g, s.X, s.Y + pull))
                    for (int d = -1; d <= 1; d += 2)
                    {
                        int y = s.Y + d, m = n.Mask;
                        if (!Lift(g, s.X, y + pull) || Blocked(g, s.X, y) || g.Lethal[s.X, y]) continue;
                        Take(g, s.X, y, ref m);
                        Push(new SolverStep { Kind = StepKind.Ride, X = s.X, Y = y, EntryY = y, Gravity = s.Gravity }, m, n.Flips, n.Cost + 60, id);
                    }

                int available = energy + Bits(n.Mask & g.CellMask) - already;
                if (n.Flips < available && !g.Locked[s.X, s.Y])
                {
                    int y = s.Y, m = n.Mask;
                    if (Settle(g, s.X, ref y, -s.Gravity, ref m))
                        Push(new SolverStep { Kind = StepKind.Flip, X = s.X, Y = y, EntryY = s.Y, Gravity = -s.Gravity },
                            m, n.Flips + 1, n.Cost + FallCost(y - s.Y) + 10, id);
                }
            }
            return result;

            void Push(SolverStep step, int m, int flips, int cost, int prev)
            {
                long key = Key(step, m);
                int score = Score(flips, cost);
                if (best.TryGetValue(key, out int old) && old <= score) return;
                best[key] = score;
                nodes.Add(new Node { Prev = prev, Flips = flips, Cost = cost, Step = step, Mask = m });
                queue.Push(flips, cost, nodes.Count - 1);
            }
        }

        static int Score(int flips, int cost) => flips * 1000000 + cost;
        static long Key(SolverStep s, int mask) => ((long)mask << 24) | ((long)s.X << 8) | ((long)s.Y << 1) | (s.Gravity > 0 ? 1L : 0L);
        static int FallCost(int cells) => cells == 0 ? 0 : (int)(100 * Math.Sqrt(2.0 * Math.Abs(cells) / 32.0));
        static bool Blocked(Grid g, int x, int y) => x < 0 || y < 0 || x >= g.W || y >= g.H || g.Solid[x, y];
        static bool Lift(Grid g, int x, int y) => x >= 0 && y >= 0 && x < g.W && y < g.H && g.Lift[x, y];

        static int Bits(int v) { int n = 0; while (v != 0) { v &= v - 1; n++; } return n; }

        static void Take(Grid g, int x, int y, ref int mask)
        {
            if (g.Pickup[x, y] > 0) mask |= 1 << (g.Pickup[x, y] - 1);
        }

        /// <summary>Deja caer al robot hasta que apoya los pies. False si muere o no se detiene.</summary>
        static bool Settle(Grid g, int x, ref int y, int gravity, ref int mask)
        {
            for (int guard = 0; guard < g.H * 2; guard++)
            {
                if (Blocked(g, x, y) || g.Lethal[x, y]) return false;
                Take(g, x, y, ref mask);
                int next = y + gravity * g.Pull[x, y];
                if (Blocked(g, x, next) || Lift(g, x, next)) return true;
                y = next;
            }
            return false;
        }

        static Grid Build(LevelSpec level, out Dictionary<(int, int), int> bits)
        {
            int w = level.Width, h = level.Height;
            var g = new Grid
            {
                W = w, H = h,
                Solid = new bool[w, h], Lethal = new bool[w, h], Lift = new bool[w, h], Locked = new bool[w, h],
                Pull = new int[w, h], Pickup = new int[w, h], Exit = new bool[w, h]
            };
            bits = new Dictionary<(int, int), int>();
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    g.Pull[x, y] = 1;
                    switch (level.Map[x, y])
                    {
                        case LevelSpec.Solid: case LevelSpec.Body: g.Solid[x, y] = true; break;
                        case LevelSpec.SpikeUp: g.Solid[x, y] = true; if (y + 1 < h) g.Lethal[x, y + 1] = true; break;
                        case LevelSpec.SpikeDown: g.Solid[x, y] = true; if (y > 0) g.Lethal[x, y - 1] = true; break;
                        case LevelSpec.FloorSpikes: case LevelSpec.CeilingSpikes: g.Lethal[x, y] = true; break;
                        case LevelSpec.ExitFloor: g.Exit[x, y] = true; if (y + 1 < h) g.Exit[x, y + 1] = true; break;
                        case LevelSpec.ExitCeiling: g.Exit[x, y] = true; if (y > 0) g.Exit[x, y - 1] = true; break;
                        case LevelSpec.Crystal:
                        case LevelSpec.Cell:
                            if (bits.Count >= MaxPickups) throw new InvalidOperationException($"«{level.Name}» supera {MaxPickups} objetos.");
                            int bit = bits.Count;
                            bits[(x, y)] = bit;
                            g.Pickup[x, y] = bit + 1;
                            if (level.Map[x, y] == LevelSpec.Crystal) g.CrystalMask |= 1 << bit; else g.CellMask |= 1 << bit;
                            break;
                    }
                }

            foreach (ZoneSpec z in level.Zones)
                for (int x = Math.Max(0, z.X); x < Math.Min(w, z.X + z.Width); x++)
                    for (int y = Math.Max(0, z.Y); y < Math.Min(h, z.Y + z.Height); y++)
                    {
                        if (z.Kind == ZoneKind.Inverse) g.Pull[x, y] = -1;
                        if (z.Kind == ZoneKind.Locked) g.Locked[x, y] = true;
                    }

            foreach (MoverSpec m in level.Movers)
                for (int i = 0; i < m.Width; i++)
                {
                    // Horizontal: todo su recorrido se puede pisar esperando el momento adecuado.
                    for (int d = Math.Min(0, m.Dx); d <= Math.Max(0, m.Dx); d++)
                        if (m.Dy == 0 && level.Inside(m.X + i + d, m.Y)) g.Solid[m.X + i + d, m.Y] = true;
                    if (m.Dy != 0)
                        for (int d = Math.Min(0, m.Dy); d <= Math.Max(0, m.Dy); d++)
                            if (level.Inside(m.X + i, m.Y + d)) g.Lift[m.X + i, m.Y + d] = true;
                }
            return g;
        }

        /// <summary>Cola de prioridad mínima (cambios, coste).</summary>
        sealed class BucketQueue
        {
            readonly List<(int score, int id)> heap = new List<(int, int)>();

            public void Push(int flips, int cost, int id)
            {
                heap.Add((Score(flips, cost), id));
                int i = heap.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (heap[p].score <= heap[i].score) break;
                    (heap[p], heap[i]) = (heap[i], heap[p]);
                    i = p;
                }
            }

            public bool Pop(out int id)
            {
                id = -1;
                if (heap.Count == 0) return false;
                id = heap[0].id;
                int last = heap.Count - 1;
                heap[0] = heap[last];
                heap.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < last && heap[l].score < heap[m].score) m = l;
                    if (r < last && heap[r].score < heap[m].score) m = r;
                    if (m == i) return true;
                    (heap[m], heap[i]) = (heap[i], heap[m]);
                    i = m;
                }
            }
        }
    }
}
