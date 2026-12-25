using System;
using UnityEngine;

namespace GravityShift
{
    /// <summary>Movimiento del robot con barridos de caja contra la capa Solid. No usa fuerzas.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RobotMotor : MonoBehaviour
    {
        const float Skin = 0.015f;

        [SerializeField] GameSettings settings;
        [SerializeField] GravityController gravity;
        [SerializeField] BoxCollider2D box;
        [SerializeField] LayerMask solid;
        [SerializeField] LayerMask triggers;

        readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        readonly Collider2D[] overlaps = new Collider2D[16];
        ContactFilter2D solidFilter, triggerFilter;
        Vector2 previous, current;
        float fall;            // velocidad a favor de la gravedad efectiva
        int lastSign = -1;

        public Vector2 Position => current;
        public Vector2 HalfSize => box.size * 0.5f;
        public float VelocityX { get; private set; }
        public float FallSpeed => fall;
        public bool Grounded { get; private set; }
        public MovingPlatform Platform { get; private set; }

        /// <summary>Al aterrizar, con la velocidad del impacto.</summary>
        public event Action<float> Landed;
        public event Action Crushed;

        void Awake()
        {
            solidFilter = new ContactFilter2D { useTriggers = false };
            solidFilter.SetLayerMask(solid);
            triggerFilter = new ContactFilter2D { useTriggers = true };
            triggerFilter.SetLayerMask(triggers);
        }

        public void Teleport(Vector2 position)
        {
            previous = current = position;
            transform.position = position;
            VelocityX = fall = 0;
            Grounded = true;
            Platform = null;
            lastSign = gravity.EffectiveSign;
        }

        /// <summary>Llamar tras gravity.FlipGravity() para dar el impulso de salida.</summary>
        public void Kick()
        {
            Grounded = false;
            Platform = null;
        }

        public void Tick(float dt, float input)
        {
            previous = current;
            Ride();

            int sign = gravity.EffectiveSign;
            if (sign != lastSign)
            {
                // La velocidad se mide a favor de la gravedad: al invertirla se frena y se relanza.
                fall = Mathf.Min(-fall * 0.35f, 0) + settings.flipImpulse;
                lastSign = sign;
                Grounded = false;
            }

            float accel = Grounded ? settings.groundAcceleration : settings.airAcceleration;
            VelocityX = Mathf.MoveTowards(VelocityX, input * settings.walkSpeed, accel * dt);
            if (Mathf.Abs(VelocityX) > 0.001f && !MoveBy(new Vector2(VelocityX * dt, 0), null)) VelocityX = 0;

            float multiplier = gravity.Multiplier;
            fall = Mathf.Min(fall + settings.gravity * multiplier * dt, settings.maxFallSpeed * Mathf.Sqrt(multiplier));
            bool wasGrounded = Grounded;
            float speed = fall;
            bool free = MoveBy(new Vector2(0, sign * fall * dt), null);
            Grounded = !free && fall > 0;
            Platform = null;
            if (!free) fall = 0;
            if (Grounded)
            {
                RaycastHit2D ground = Cast(new Vector2(0, sign), Skin * 4, null);
                if (ground.collider != null) Platform = ground.collider.GetComponentInParent<MovingPlatform>();
                if (!wasGrounded) Landed?.Invoke(speed);
            }
            transform.position = current;
        }

        /// <summary>Acompaña a la plataforma y sale del paso de las que empujan.</summary>
        void Ride()
        {
            if (Platform != null && Platform.Delta != Vector2.zero)
            {
                Vector2 d = Platform.Delta;
                if (d.x != 0) MoveBy(new Vector2(d.x, 0), Platform);
                if (d.y != 0 && !MoveBy(new Vector2(0, d.y), Platform) && Mathf.Sign(d.y) != gravity.EffectiveSign) Crushed?.Invoke();
            }

            int n = Physics2D.OverlapBox(current, box.size - Vector2.one * 0.06f, 0, solidFilter, overlaps);
            for (int i = 0; i < n; i++)
            {
                MovingPlatform pusher = overlaps[i].GetComponentInParent<MovingPlatform>();
                if (pusher == null || pusher.Delta == Vector2.zero) continue;
                Bounds b = overlaps[i].bounds;
                Vector2 d = pusher.Delta;
                Vector2 push = Mathf.Abs(d.x) > Mathf.Abs(d.y)
                    ? new Vector2(d.x > 0 ? b.max.x - (current.x - HalfSize.x) : b.min.x - (current.x + HalfSize.x), 0)
                    : new Vector2(0, d.y > 0 ? b.max.y - (current.y - HalfSize.y) : b.min.y - (current.y + HalfSize.y));
                if (!MoveBy(push, pusher)) Crushed?.Invoke();
            }
        }

        RaycastHit2D Cast(Vector2 direction, float distance, MovingPlatform ignore)
        {
            Vector2 size = box.size - Vector2.one * (Skin * 2);
            int n = Physics2D.BoxCast(current, size, 0, direction, solidFilter, hits, distance + Skin);
            RaycastHit2D best = default;
            for (int i = 0; i < n; i++)
            {
                if (Vector2.Dot(hits[i].normal, direction) > -0.1f) continue;
                if (ignore != null && hits[i].collider.GetComponentInParent<MovingPlatform>() == ignore) continue;
                if (best.collider == null || hits[i].distance < best.distance) best = hits[i];
            }
            return best;
        }

        /// <summary>Avanza hasta el primer obstáculo. True si recorrió toda la distancia.</summary>
        bool MoveBy(Vector2 delta, MovingPlatform ignore)
        {
            float distance = delta.magnitude;
            if (distance < 1e-6f) return true;
            Vector2 direction = delta / distance;
            RaycastHit2D hit = Cast(direction, distance, ignore);
            if (hit.collider == null) { current += delta; return true; }
            current += direction * Mathf.Clamp(hit.distance - Skin, -Skin, distance);
            return false;
        }

        /// <summary>Avisa a cristales, pinchos, zonas y salida de que el robot los toca.</summary>
        public void Touch(Robot robot)
        {
            GravityZone zone = null;
            int n = Physics2D.OverlapBox(current, box.size, 0, triggerFilter, overlaps);
            for (int i = 0; i < n; i++)
            {
                if (overlaps[i].TryGetComponent(out GravityZone z))
                {
                    if (overlaps[i].OverlapPoint(current)) zone = z;
                }
                else if (overlaps[i].TryGetComponent(out ITouchable touchable)) touchable.OnTouch(robot);
                if (!robot.Alive) return;
            }
            if (zone != gravity.Zone) gravity.SetZone(zone);
        }

        /// <summary>Posición suavizada entre dos pasos de física, para la parte visual.</summary>
        public Vector2 Smoothed => Vector2.Lerp(previous, current, Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
    }

    /// <summary>Cualquier objeto del nivel que reacciona al contacto con el robot.</summary>
    public interface ITouchable { void OnTouch(Robot robot); }
}
