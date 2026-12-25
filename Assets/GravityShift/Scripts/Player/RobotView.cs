using System.Collections;
using UnityEngine;

namespace GravityShift
{
    public enum Mood { Normal, Happy, Scared }

    /// <summary>Anima las piezas del robot: paso, estiramiento, giro, mirada, parpadeo y gestos.</summary>
    public sealed class RobotView : MonoBehaviour
    {
        [Header("Piezas")]
        [SerializeField] Transform pivot;
        [SerializeField] Transform body;
        [SerializeField] Transform face;
        [SerializeField] SpriteRenderer[] eyes;
        [SerializeField] SpriteRenderer mouth;
        [SerializeField] Transform[] feet;
        [SerializeField] Transform[] hands;
        [SerializeField] Transform antenna;
        [SerializeField] SpriteRenderer bulb;
        [SerializeField] SpriteRenderer bulbGlow;
        [SerializeField] SpriteRenderer[] painted;
        [SerializeField] TrailRenderer trail;

        [Header("Gestos")]
        [SerializeField] Sprite eyeOpen;
        [SerializeField] Sprite eyeClosed;
        [SerializeField] Sprite eyeHappy;
        [SerializeField] Sprite eyeScared;
        [SerializeField] Sprite mouthSmile;
        [SerializeField] Sprite mouthOpen;

        [Header("Opcional: vacío en la portada")]
        [SerializeField] RobotMotor motor;
        [SerializeField] GravityController gravity;

        Vector3[] footRest, handRest;
        Vector3 faceRest;
        float angle, walk, stretch, stretchVelocity, look, lean, antennaAngle, antennaVelocity, blinkAt;
        float stepSide = 1;
        Mood mood;
        float moodUntil;
        Color lightColor = Color.yellow;
        bool scripted;

        // La portada mueve el muñeco sin física.
        public float PuppetSpeed { get; set; }
        public int PuppetSign { get; set; } = -1;
        public bool PuppetGrounded { get; set; } = true;

        void Awake()
        {
            footRest = System.Array.ConvertAll(feet, f => f.localPosition);
            handRest = System.Array.ConvertAll(hands, h => h.localPosition);
            faceRest = face.localPosition;
            blinkAt = Time.time + 2;
        }

        public void Paint(RobotSkin skin)
        {
            foreach (SpriteRenderer r in painted) r.color = skin.color;
            lightColor = skin.light;
            if (trail != null) { trail.startColor = skin.light; Color end = skin.color; end.a = 0; trail.endColor = end; }
        }

        public void SetMood(Mood value, float seconds) { mood = value; moodUntil = Time.time + seconds; }

        public void OnSpawn()
        {
            StopAllCoroutines();
            scripted = false;
            gameObject.SetActive(true);
            mood = Mood.Normal;
            angle = Sign > 0 ? 180 : 0;
            stretch = 0;
            pivot.localScale = Vector3.one;
            transform.position = motor.Position;
            trail.Clear();
            Tween.Run(this, 0.5f, t => pivot.localScale = Vector3.one * t, Ease.OutElastic);
            Vfx.Play(VfxKind.Spawn, motor.Position);
        }

        public void OnFlip() { stretchVelocity = 9; antennaVelocity += 700; SetMood(Mood.Scared, 0.3f); }
        public void OnLand(float speed) => stretchVelocity = -Mathf.Lerp(3, 10, speed / 17);

        public void OnDeath()
        {
            StopAllCoroutines();
            trail.Clear();
            gameObject.SetActive(false);
        }

        public void OnExit(Vector2 portal) { SetMood(Mood.Happy, 5); StartCoroutine(Absorb(portal)); }

        IEnumerator Absorb(Vector2 portal)
        {
            scripted = true;
            Vector3 from = transform.position;
            float a = angle;
            for (float t = 0; t < 0.75f; t += Time.deltaTime)
            {
                float k = Ease.InCubic(t / 0.75f);
                transform.position = Vector3.Lerp(from, portal, Ease.InOut(t / 0.75f));
                pivot.localRotation = Quaternion.Euler(0, 0, a + 720 * k);
                pivot.localScale = Vector3.one * (1 - k);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        int Sign => gravity != null ? gravity.EffectiveSign : PuppetSign;
        float SpeedX => motor != null ? motor.VelocityX : PuppetSpeed;
        bool Grounded => motor != null ? motor.Grounded : PuppetGrounded;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (scripted || dt <= 0) return;
            if (motor != null) transform.position = motor.Smoothed;

            float speed = SpeedX;
            // Giro de media vuelta al cambiar la gravedad.
            angle = Mathf.MoveTowards(angle, Sign > 0 ? 180 : 0, 620 * dt);
            float upright = Mathf.Cos(angle * Mathf.Deg2Rad);
            lean = Mathf.Lerp(lean, -speed * 2.2f, 1 - Mathf.Exp(-12 * dt));
            pivot.localRotation = Quaternion.Euler(0, 0, angle + lean);

            // Muelle elástico para estirar y aplastar.
            Ease.Spring(ref stretch, ref stretchVelocity, 260, 15, 0, dt);
            float air = !Grounded && motor != null ? Mathf.Clamp(motor.FallSpeed / 17f, 0, 1) * 0.14f : 0;
            float s = Mathf.Clamp(stretch * 0.6f + air, -0.4f, 0.45f);
            float breathe = Grounded && Mathf.Abs(speed) < 0.1f ? Mathf.Sin(Time.time * 3.4f) * 0.018f : 0;
            body.localScale = new Vector3(1 - s * 0.7f - breathe, 1 + s + breathe, 1);

            Walk(speed, upright, dt);

            // Antena con inercia.
            Ease.Spring(ref antennaAngle, ref antennaVelocity, 190, 9, -speed * 60 * upright, dt);
            antenna.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(antennaAngle, -60, 60));

            Face(speed, upright, dt);

            bool charged = gravity == null || gravity.Energy > 0 || gravity.FreeFlips;
            Color c = charged ? lightColor : new Color(1, 0.25f, 0.3f);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * (charged ? 4 : 14));
            bulb.color = c;
            c.a = 0.55f * pulse;
            bulbGlow.color = c;
        }

        void Walk(float speed, float upright, float dt)
        {
            float amount = Grounded ? Mathf.Clamp01(Mathf.Abs(speed) / 3) : 0;
            float before = Mathf.Sin(walk);
            walk += speed * upright * dt * 3.1f;
            if (amount > 0.6f && before * Mathf.Sin(walk) < 0 && motor != null)
            {
                stepSide = -stepSide;
                Sfx.Play(Sound.Step, stepSide > 0 ? 1 : 1.15f, 0.5f);
            }
            for (int i = 0; i < feet.Length; i++)
            {
                float phase = walk + i * Mathf.PI;
                Vector3 p = footRest[i];
                p.x += Mathf.Cos(phase) * 0.13f * amount;
                p.y += Mathf.Max(0, Mathf.Sin(phase)) * 0.12f * amount + (Grounded ? 0 : -0.05f);
                feet[i].localPosition = p;
                Vector3 h = handRest[i];
                h.x += -Mathf.Cos(phase) * 0.1f * amount;
                h.y += Grounded ? Mathf.Sin(Time.time * 3 + i) * 0.015f : 0.2f;
                hands[i].localPosition = Vector3.Lerp(hands[i].localPosition, h, 1 - Mathf.Exp(-18 * dt));
            }
            body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(walk)) * 0.05f * amount, 0);
        }

        void Face(float speed, float upright, float dt)
        {
            look = Mathf.Lerp(look, Mathf.Clamp(speed / 4, -1, 1), 1 - Mathf.Exp(-10 * dt));
            face.localPosition = faceRest + new Vector3(look * upright * 0.06f, 0, 0);

            if (Time.time > moodUntil) mood = Mood.Normal;
            Sprite eye = mood == Mood.Happy ? eyeHappy : mood == Mood.Scared ? eyeScared : eyeOpen;
            if (mood == Mood.Normal)
            {
                if (Time.time > blinkAt + 0.12f) blinkAt = Time.time + Random.Range(1.6f, 4f);
                if (Time.time > blinkAt) eye = eyeClosed;
            }
            foreach (SpriteRenderer e in eyes) e.sprite = eye;
            mouth.sprite = mood == Mood.Scared ? mouthOpen : mouthSmile;
        }
    }
}
