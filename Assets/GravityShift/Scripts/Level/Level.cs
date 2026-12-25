using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>
    /// Raíz de un nivel. Reúne sus piezas, las reinicia y las mueve con un reloj propio.
    /// Los niveles de campaña son prefabs editables; los generados usan las mismas piezas.
    /// </summary>
    public sealed class Level : MonoBehaviour
    {
        public string title = "Nivel";
        [TextArea] public string hint;
        [Min(1)] public int width = 26;
        [Min(1)] public int height = LevelSpec.RoomHeight;

        [Header("Reglas")]
        [Min(0)] public int energy = 3;
        [Tooltip("Cambios máximos para la estrella de ahorro")] public int parFlips = 2;
        [Tooltip("Segundos para la estrella de velocidad")] public float parTime = 12;
        [Tooltip("0 = sin límite")] public float timeLimit;

        public Pickup[] Pickups { get; private set; }
        public MovingPlatform[] Platforms { get; private set; }
        public LaserBeam[] Lasers { get; private set; }
        public ExitDoor Exit { get; private set; }
        public SpawnPoint Spawn { get; private set; }
        public int CrystalCount { get; private set; }
        public float Clock { get; private set; }

        void Awake() => Collect();

        public void Collect()
        {
            Pickups = GetComponentsInChildren<Pickup>(true);
            Platforms = GetComponentsInChildren<MovingPlatform>(true);
            Lasers = GetComponentsInChildren<LaserBeam>(true);
            Exit = GetComponentInChildren<ExitDoor>(true);
            Spawn = GetComponentInChildren<SpawnPoint>(true);
            CrystalCount = 0;
            foreach (Pickup p in Pickups) if (p.kind == PickupKind.Crystal) CrystalCount++;
        }

        public void ResetLevel()
        {
            Clock = 0;
            foreach (Pickup p in Pickups) p.ResetPickup();
            foreach (MovingPlatform m in Platforms) m.ResetPlatform();
            foreach (LaserBeam l in Lasers) l.Tick(0);
            Exit.ResetDoor();
            Physics2D.SyncTransforms();
        }

        public void Tick(float dt)
        {
            Clock += dt;
            foreach (MovingPlatform m in Platforms) m.Tick(Clock);
            foreach (LaserBeam l in Lasers) l.Tick(Clock);
            Physics2D.SyncTransforms();
        }

        /// <summary>
        /// Convierte las piezas colocadas en una cuadrícula para el analizador. Así también se
        /// comprueban los niveles que el equipo edite a mano.
        /// </summary>
        public LevelSpec ToSpec()
        {
            if (Exit == null) Collect();
            var spec = new LevelSpec(width, height) { Name = title, Energy = energy, ParFlips = parFlips, ParTime = parTime, TimeLimit = timeLimit };
            Vector2 o = transform.position;
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) spec.Map[x, y] = LevelSpec.Empty;

            foreach (TerrainBlock b in GetComponentsInChildren<TerrainBlock>())
                Fill(new Rect(b.WorldRect.position - o, b.size), LevelSpec.Solid);

            foreach (SpikeBlock s in GetComponentsInChildren<SpikeBlock>())
            {
                Vector2 p = (Vector2)s.transform.position - o;
                if (!s.hasBody) { Fill(new Rect(p, new Vector2(s.size.x, 1)), s.pointsDown ? LevelSpec.CeilingSpikes : LevelSpec.FloorSpikes); continue; }
                Fill(new Rect(p, s.size), LevelSpec.Body);
                float tip = s.pointsDown ? 0 : s.size.y - 1;
                Fill(new Rect(p + new Vector2(0, tip), new Vector2(s.size.x, 1)), s.pointsDown ? LevelSpec.SpikeDown : LevelSpec.SpikeUp);
            }

            foreach (Pickup p in Pickups)
                Put(p.transform, p.kind == PickupKind.Crystal ? LevelSpec.Crystal : p.kind == PickupKind.Cell ? LevelSpec.Cell : LevelSpec.Vortex);
            if (Spawn != null) Put(Spawn.transform, LevelSpec.Spawn);
            if (Exit != null)
            {
                Vector2 e = (Vector2)Exit.transform.position - o;
                int ey = Mathf.FloorToInt(e.y + (Exit.onCeiling ? -0.5f : 0.5f));
                if (spec.Inside(Mathf.FloorToInt(e.x), ey)) spec.Map[Mathf.FloorToInt(e.x), ey] = Exit.onCeiling ? LevelSpec.ExitCeiling : LevelSpec.ExitFloor;
            }
            foreach (GravityZone z in GetComponentsInChildren<GravityZone>())
            {
                Vector2 p = z.WorldRect.position - o;
                spec.Zones.Add(new ZoneSpec
                {
                    Kind = z.Kind, X = Mathf.RoundToInt(p.x), Y = Mathf.RoundToInt(p.y),
                    Width = Mathf.RoundToInt(z.size.x), Height = Mathf.RoundToInt(z.size.y)
                });
            }
            foreach (MovingPlatform m in Platforms)
            {
                Vector2 p = m.Origin;
                spec.Movers.Add(new MoverSpec
                {
                    X = Mathf.RoundToInt(p.x), Y = Mathf.FloorToInt(p.y + (m.hanging ? 0.1f : -0.1f)), Width = m.width,
                    Dx = Mathf.RoundToInt(m.travel.x), Dy = Mathf.RoundToInt(m.travel.y), Speed = m.speed
                });
            }
            return spec;

            void Fill(Rect r, char c)
            {
                for (int x = Mathf.Max(0, Mathf.FloorToInt(r.xMin)); x < Mathf.Min(width, r.xMax + 1); x++)
                    for (int y = Mathf.Max(0, Mathf.FloorToInt(r.yMin)); y < Mathf.Min(height, r.yMax + 1); y++)
                        if (r.Contains(new Vector2(x + 0.5f, y + 0.5f))) spec.Map[x, y] = c;
            }

            void Put(Transform t, char c)
            {
                Vector2 p = (Vector2)t.position - o;
                int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
                if (spec.Inside(x, y)) spec.Map[x, y] = c;
            }
        }
    }
}
