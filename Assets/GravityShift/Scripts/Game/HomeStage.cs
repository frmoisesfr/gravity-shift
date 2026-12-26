using UnityEngine;

namespace GravityShift
{
    /// <summary>Escenario animado de la portada: el robot pasea, cambia de gravedad y viaja por los mundos.</summary>
    public sealed class HomeStage : MonoBehaviour
    {
        [SerializeField] LevelCatalog catalog;
        [SerializeField] LevelCamera cam;
        [SerializeField] ParallaxBackground background;
        [SerializeField] RobotView puppet;
        [SerializeField] TerrainBlock floor, ceiling;
        [SerializeField] Decor[] decor;
        [SerializeField] AudioClip music;
        [SerializeField] float walkSpeed = 3.2f;
        [SerializeField] float worldSeconds = 14;

        const float Spacing = 4.2f;
        float x, y, fall, nextFlip, nextWorld;
        int world, sign = -1;

        public RobotView Puppet => puppet;
        /// <summary>Acerca la cámara al robot y lo deja en el suelo, para el vestuario.</summary>
        public bool Showcase { get; set; }

        public void Show()
        {
            gameObject.SetActive(true);
            Showcase = false;
            Sfx.PlayMusic(music);
            x = 0;
            y = 2.45f;
            sign = -1;
            nextFlip = 2.5f;
            nextWorld = worldSeconds;
            WorldFx.SetRoom(2, 9);
            cam.FrameStage(0, 11);
            puppet.transform.position = new Vector3(x, y, 0);
            puppet.ClearTrail();
            Apply(Random.Range(0, 3));
            for (int i = 0; i < decor.Length; i++) decor[i].transform.position = new Vector3((i - decor.Length / 2) * Spacing, 0, 0);
            Decor.Watched = puppet.transform;
        }

        public void Hide() { gameObject.SetActive(false); cam.ShowcaseAt = null; Decor.Watched = null; }

        void Apply(int index)
        {
            world = index % catalog.worlds.Length;
            WorldTheme theme = catalog.worlds[world].theme;
            background.SetTheme(theme);
            floor.SetTheme(theme);
            ceiling.SetTheme(theme);
            for (int i = 0; i < decor.Length; i++) decor[i].Art.sprite = theme.decor[i % theme.decor.Length];
        }

        void Update()
        {
            float dt = Time.deltaTime;
            x += walkSpeed * dt;
            nextFlip = Showcase ? (sign > 0 ? 0 : 1.5f) : nextFlip - dt;
            nextWorld -= dt;
            if (nextFlip <= 0)
            {
                sign = -sign;
                fall = 0;
                nextFlip = sign > 0 ? 3.2f : 5;
                puppet.OnFlip();
                Vector2 at = new Vector2(x, y);
                Vfx.Play(sign > 0 ? VfxKind.FlipUp : VfxKind.FlipDown, at);
                WorldFx.Wave(at);
                WorldFx.SetGravity(sign);
                if (nextWorld <= 0) { nextWorld = worldSeconds; Apply(world + 1); }
            }
            float goal = sign > 0 ? 8.55f : 2.45f;
            if (!Mathf.Approximately(y, goal))
            {
                fall += 30 * dt;
                y = Mathf.MoveTowards(y, goal, fall * dt);
                if (Mathf.Approximately(y, goal)) puppet.OnLand(12);
            }
            puppet.PuppetSign = sign;
            puppet.PuppetSpeed = walkSpeed;
            puppet.PuppetGrounded = Mathf.Approximately(y, goal);
            puppet.transform.position = new Vector3(x, y, 0);

            cam.ShowcaseAt = Showcase ? new Vector2(x, y) : (Vector2?)null;

            // El suelo y los adornos se recolocan para que el paseo no termine nunca.
            cam.ScrollStage(walkSpeed * dt);
            floor.transform.position = new Vector3(Mathf.Floor(x / 2) * 2 - 60, 2 - floor.size.y, 0);
            ceiling.transform.position = new Vector3(Mathf.Floor(x / 2) * 2 - 60, 9, 0);
            float span = decor.Length * Spacing;
            foreach (Decor d in decor)
            {
                Vector3 p = d.transform.position;
                if (p.x < x - span * 0.5f) p.x += span;
                p.y = d.upsideDown ? 9 : 2;
                d.transform.position = p;
            }
        }
    }
}
