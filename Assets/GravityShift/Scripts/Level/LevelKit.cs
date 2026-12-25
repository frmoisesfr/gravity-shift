using System;
using System.Collections.Generic;
using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>
    /// Juego de prefabs con el que se montan los niveles. Lo usan tanto el generador en partida
    /// como la herramienta de editor que convierte el texto de campaña en prefabs.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravity Shift/Kit de piezas")]
    public sealed class LevelKit : ScriptableObject
    {
        public TerrainBlock terrain;
        public SpikeBlock spikeBlock;
        public SpikeBlock spikeStrip;
        public Pickup crystal, cell, vortex;
        public ExitDoor exit;
        public SpawnPoint spawn;
        public GravityZone zone;
        public MovingPlatform platform;
        public LaserBeam laser;
        public Decor decor;

        const float Hull = 40;

        public Level Build(LevelSpec spec, WorldTheme theme, Transform parent, Func<GameObject, Transform, GameObject> make = null)
        {
            make = make ?? ((prefab, p) => Instantiate(prefab, p));
            var root = new GameObject(spec.Name);
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var level = root.AddComponent<Level>();
            level.title = spec.Name;
            level.hint = spec.Hint;
            level.width = spec.Width;
            level.height = spec.Height;
            level.energy = spec.Energy;
            level.parFlips = spec.ParFlips;
            level.parTime = spec.ParTime;
            level.timeLimit = spec.TimeLimit;

            Transform ground = Group("Terreno"), hazards = Group("Peligros"), items = Group("Objetos"),
                zones = Group("Zonas de gravedad"), movers = Group("Plataformas"), lasers = Group("Láseres"), decorRoot = Group("Decorado");

            BuildTerrain();
            BuildHazards();

            for (int x = 0; x < spec.Width; x++)
                for (int y = 0; y < spec.Height; y++)
                {
                    Vector3 center = new Vector3(x + 0.5f, y + 0.5f, 0);
                    switch (spec.Map[x, y])
                    {
                        case LevelSpec.Crystal: Make(crystal, items, center, "Cristal"); break;
                        case LevelSpec.Cell: Make(cell, items, center, "Celda de energía"); break;
                        case LevelSpec.Vortex: Make(vortex, items, center, "Orbe de vórtice"); break;
                        case LevelSpec.Spawn: Make(spawn, items, center, "Inicio"); break;
                        case LevelSpec.ExitFloor: Make(exit, items, new Vector3(x + 0.5f, y, 0), "Salida").Configure(false); break;
                        case LevelSpec.ExitCeiling: Make(exit, items, new Vector3(x + 0.5f, y + 1, 0), "Salida").Configure(true); break;
                    }
                }

            foreach (ZoneSpec z in spec.Zones)
                Make(zone, zones, new Vector3(z.X, z.Y + 1, 0), "Zona " + z.Kind).Configure(z.Kind, new Vector2(z.Width, z.Height - 2));

            foreach (MoverSpec m in spec.Movers)
            {
                bool hanging = m.Y >= spec.Height - 2;
                Make(platform, movers, new Vector3(m.X, hanging ? m.Y : m.Y + 1, 0), "Plataforma")
                    .Configure(m.Width, new Vector2(m.Dx, m.Dy), m.Speed, hanging);
            }

            foreach (LaserSpec l in spec.Lasers)
                Make(laser, lasers, new Vector3(l.X + 0.5f, l.Y0, 0), "Láser").Configure(l.Y1 - l.Y0 + 1, l.On, l.Off, l.Phase);

            BuildDecor();
            level.Collect();
            root.SetActive(true);
            return level;

            Transform Group(string name)
            {
                var g = new GameObject(name).transform;
                g.SetParent(root.transform, false);
                return g;
            }

            T Make<T>(T prefab, Transform group, Vector3 position, string name) where T : Component
            {
                GameObject go = make(prefab.gameObject, group);
                go.name = name;
                go.transform.localPosition = position;
                return go.GetComponent<T>();
            }

            void Block(Rect r, bool t, bool b, bool l, bool rt, string name)
            {
                TerrainBlock block = Make(terrain, ground, r.position, name);
                block.SetTheme(theme);
                block.Configure(r.size, t, b, l, rt);
            }

            bool IsSolid(int x, int y) => spec.At(x, y) == LevelSpec.Solid;

            void BuildTerrain()
            {
                int w = spec.Width, h = spec.Height;
                Block(new Rect(-Hull, 1 - Hull, w + Hull * 2, Hull), false, false, false, false, "Base inferior");
                Block(new Rect(-Hull, h - 1, w + Hull * 2, Hull), false, false, false, false, "Base superior");
                Block(new Rect(-Hull, 2, Hull + 1, h - 4), false, false, false, true, "Pared izquierda");
                Block(new Rect(w - 1, 2, Hull + 1, h - 4), false, false, true, false, "Pared derecha");
                foreach (int y in new[] { 1, h - 2 })
                {
                    Block(new Rect(-Hull, y, Hull + 1, 1), false, false, false, false, "Esquina izquierda");
                    Block(new Rect(w - 1, y, Hull + 1, 1), false, false, false, false, "Esquina derecha");
                }

                var used = new bool[w, h];
                for (int y = 1; y < h - 1; y++)
                    for (int x = 1; x < w - 1; x++)
                    {
                        if (used[x, y] || !IsSolid(x, y)) continue;
                        int rw = 1, rh = 1;
                        while (x + rw < w - 1 && IsSolid(x + rw, y) && !used[x + rw, y]) rw++;
                        while (y > 1 && y + rh < h - 2 && RowSolid(x, rw, y + rh)) rh++;
                        for (int i = 0; i < rw; i++) for (int j = 0; j < rh; j++) used[x + i, y + j] = true;
                        Block(new Rect(x, y, rw, rh), Open(x, rw, y + rh), Open(x, rw, y - 1),
                            !IsSolid(x - 1, y), !IsSolid(x + rw, y), y == 1 ? "Suelo" : y == h - 2 ? "Techo" : "Bloque");
                    }

                bool RowSolid(int x, int rw, int y)
                {
                    for (int i = 0; i < rw; i++) if (!IsSolid(x + i, y) || used[x + i, y]) return false;
                    return true;
                }

                bool Open(int x, int rw, int y)
                {
                    if (y < 1 || y > h - 2) return false;
                    for (int i = 0; i < rw; i++) if (!IsSolid(x + i, y)) return true;
                    return false;
                }
            }

            void BuildHazards()
            {
                for (int y = 0; y < spec.Height; y++)
                    for (int x = 0; x < spec.Width; x++)
                    {
                        char c = spec.Map[x, y];
                        if (c != LevelSpec.SpikeUp && c != LevelSpec.SpikeDown && c != LevelSpec.FloorSpikes && c != LevelSpec.CeilingSpikes) continue;
                        if (x > 0 && spec.Map[x - 1, y] == c) continue;
                        int n = 1;
                        while (spec.At(x + n, y) == c) n++;
                        bool down = c == LevelSpec.SpikeDown || c == LevelSpec.CeilingSpikes;
                        bool strip = c == LevelSpec.FloorSpikes || c == LevelSpec.CeilingSpikes;
                        int bodyHeight = 1;
                        if (!strip) while (spec.At(x, down ? y + bodyHeight : y - bodyHeight) == LevelSpec.Body) bodyHeight++;
                        int baseY = down ? y : y - bodyHeight + 1;
                        Make(strip ? spikeStrip : spikeBlock, hazards, new Vector3(x, baseY, 0), strip ? "Pinchos" : "Bloque gruñón")
                            .Configure(new Vector2Int(n, bodyHeight), down, !strip);
                    }
            }

            void BuildDecor()
            {
                if (theme == null || theme.decor == null || theme.decor.Length == 0 || decor == null) return;
                var rng = new Rng((uint)(spec.Width * 7919 + spec.Name.Length * 104729 + spec.Name[0]));
                int last = -1;
                for (int side = 0; side < 2; side++)
                {
                    bool up = side == 1;
                    int y = up ? spec.Height - 3 : 2;
                    for (int x = 1; x < spec.Width - 2; x++)
                    {
                        if (!Free(x, y, up) || !Free(x + 1, y, up) || !rng.Chance(theme.decorDensity * (up ? 0.6f : 1))) continue;
                        int k;
                        do k = rng.Range(0, theme.decor.Length); while (k == last && theme.decor.Length > 1);
                        last = k;
                        Decor d = Make(decor, decorRoot, new Vector3(x + 1, up ? spec.Height - 2 : 2, 0), "Adorno " + theme.decor[k].name);
                        d.upsideDown = up;
                        d.Art.sprite = theme.decor[k];
                        d.transform.localScale = new Vector3(1, up ? -1 : 1, 1);
                        x += 2 + rng.Range(0, 3);
                    }
                }
            }

            bool Free(int x, int y, bool up)
            {
                char c = spec.At(x, y);
                if (c != LevelSpec.Empty && c != LevelSpec.Crystal) return false;
                if (spec.At(x, up ? y + 1 : y - 1) != LevelSpec.Solid) return false;
                for (int i = -1; i <= 1; i++) if (spec.At(x + i, y) == LevelSpec.ExitFloor || spec.At(x + i, y) == LevelSpec.ExitCeiling) return false;
                foreach (LaserSpec l in spec.Lasers) if (Mathf.Abs(l.X - x) <= 1) return false;
                return true;
            }
        }
    }
}
