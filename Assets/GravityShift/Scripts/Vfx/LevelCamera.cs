using System;
using UnityEngine;

namespace GravityShift
{
    /// <summary>
    /// Encaja la sala en cualquier pantalla: en vertical muestra un ancho cómodo y en horizontal
    /// toda la altura, dejando sitio a los mandos. Sigue al robot y permite ver el mapa.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class LevelCamera : MonoBehaviour
    {
        [Header("Vertical")]
        [SerializeField] float portraitWidth = 9.6f;
        [SerializeField, Range(-0.3f, 0.3f)] float portraitLift = 0.06f;
        [Header("Horizontal")]
        [SerializeField] float landscapeHeight = 11f;
        [SerializeField] float landscapeLift = 0.086f;
        [Header("Sin botones en pantalla: la sala ocupa más")]
        [SerializeField] float gestureHeight = 9.7f;
        [SerializeField] float gesturePortraitLift = 0.02f;
        [Header("Vestuario: mitad del alto visible y sitio del robot en la pantalla")]
        [SerializeField] float showcaseSize = 1.9f;
        [SerializeField] float showcaseWidth = 2.9f;
        [SerializeField] Vector2 showcaseLandscape = new Vector2(0.24f, 0.42f);
        [SerializeField] Vector2 showcasePortrait = new Vector2(0.5f, 0.71f);
        [Header("Seguimiento")]
        [SerializeField] float lookAhead = 1.6f;
        [SerializeField] float smooth = 5f;
        [SerializeField] float mapWidth = 26f;

        Camera cam;
        float minX, maxX, centerY, x, lead, shake, zoom, tilt, introTime, introFrom, introLength, showcase;
        Vector2 showcasePoint;
        Action introDone;
        RobotMotor target;

        public Camera Camera => cam != null ? cam : cam = GetComponent<Camera>();
        public bool MapView { get; set; }
        /// <summary>Movimiento manual del mapa, de -1 a 1.</summary>
        public float MapPan { get; set; }
        /// <summary>Encuadre amplio cuando no hay botones que dejar libres.</summary>
        public bool Gestures { get; set; }
        /// <summary>Punto que se enseña de cerca, o nada para el encuadre normal.</summary>
        public Vector2? ShowcaseAt { get; set; }
        public bool InIntro => introTime < introLength;

        public void Frame(Level level, RobotMotor robot)
        {
            target = robot;
            minX = 0;
            maxX = level.width;
            centerY = level.height * 0.5f;
            x = level.Spawn.transform.position.x;
            lead = 0;
            zoom = 0;
            MapView = false;
            introTime = introLength = 0;
        }

        /// <summary>Encuadre fijo para la portada.</summary>
        public void FrameStage(float center, float roomHeight)
        {
            target = null;
            minX = -1000; maxX = 1000;
            centerY = roomHeight * 0.5f;
            x = center;
            zoom = 0;
            MapView = false;
            introTime = introLength = 0;
        }

        /// <summary>Recorre el nivel desde la salida hasta el robot.</summary>
        public void Intro(float fromX, float seconds, Action done)
        {
            introFrom = fromX;
            introLength = seconds;
            introTime = 0;
            introDone = done;
        }

        public void SkipIntro() { if (InIntro) introTime = introLength - 0.001f; }
        public void Shake(float amount) => shake = Mathf.Max(shake, amount);
        public void ScrollStage(float dx) => x += dx;

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float aspect = Camera.aspect;
            bool portrait = aspect < 1;
            bool wide = Gestures && target != null;
            float roomHeight = wide ? gestureHeight : landscapeHeight;
            float size = portrait ? portraitWidth / aspect * 0.5f : roomHeight * 0.5f;
            // Pantallas casi cuadradas: que siempre quepa la sala completa en altura.
            size = Mathf.Max(size, roomHeight * 0.5f);
            float mapSize = Mathf.Max(size, Mathf.Min(maxX - minX, mapWidth) / aspect * 0.5f);
            zoom = Mathf.MoveTowards(zoom, MapView ? 1 : 0, dt * 3);
            size = Mathf.Lerp(size, mapSize, Ease.InOut(zoom));
            float half = size * aspect;

            float goal = x;
            if (InIntro)
            {
                introTime += dt;
                float k = Ease.InOut(Mathf.Clamp01(introTime / introLength));
                goal = Mathf.Lerp(introFrom, target.Position.x, k);
                x = goal;
                if (!InIntro) { Action done = introDone; introDone = null; done?.Invoke(); }
            }
            else if (MapView)
            {
                x += MapPan * dt * 16;
                goal = x;
            }
            else if (target != null)
            {
                lead = Mathf.Lerp(lead, Mathf.Clamp(target.VelocityX / 5, -1, 1) * lookAhead, 1 - Mathf.Exp(-2.5f * dt));
                goal = target.Smoothed.x + lead;
                x = Mathf.Lerp(x, goal, 1 - Mathf.Exp(-smooth * dt));
            }

            float view = maxX - minX <= half * 2 ? (minX + maxX) * 0.5f : Mathf.Clamp(x, minX + half, maxX - half);
            if (MapView) x = view;

            shake = Mathf.MoveTowards(shake, 0, dt * 0.7f);
            float n = Time.unscaledTime * 38;
            Vector2 jitter = new Vector2(Mathf.PerlinNoise(n, 0) - 0.5f, Mathf.PerlinNoise(0, n) - 0.5f) * shake * 2;
            float lift = (portrait ? (wide ? gesturePortraitLift : portraitLift) : wide ? 0 : landscapeLift) * size * 2;
            Vector2 center = new Vector2(view, centerY - lift);

            // Primer plano del robot en el vestuario.
            showcase = Mathf.MoveTowards(showcase, ShowcaseAt.HasValue ? 1 : 0, dt * 2.2f);
            if (ShowcaseAt.HasValue) showcasePoint = ShowcaseAt.Value;
            if (showcase > 0)
            {
                float close = portrait ? showcaseWidth / aspect * 0.5f : showcaseSize;
                Vector2 spot = (portrait ? showcasePortrait : showcaseLandscape) - Vector2.one * 0.5f;
                Vector2 near = showcasePoint - new Vector2(spot.x * aspect, spot.y) * close * 2;
                float k = Ease.InOut(showcase);
                center = Vector2.Lerp(center, near, k);
                size = Mathf.Lerp(size, close, k);
            }
            transform.position = new Vector3(center.x + jitter.x, center.y + jitter.y, -10);

            float v = WorldFx.Vortex;
            tilt = v * Mathf.Sin(Time.time * 1.5f) * 5;
            transform.rotation = Quaternion.Euler(0, 0, tilt);
            Camera.orthographicSize = size * (1 - v * 0.05f * Mathf.Abs(Mathf.Sin(Time.time * 1.5f)));
        }
    }
}
