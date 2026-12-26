using System.Collections;
using UnityEngine;

namespace GravityShift
{
    public enum Mood { Normal, Happy, Scared }

    /// <summary>
    /// Viste y anima al robot: paso, estiramiento, giro, cabeza, propulsores, mirada, parpadeo y
    /// gestos. Los colores y dibujos llegan del vestuario con Dress().
    /// </summary>
    public sealed class RobotView : MonoBehaviour
    {
        [Header("Piezas")]
        [SerializeField] Transform pivot;
        [SerializeField] Transform body;
        [SerializeField] Transform head;
        [SerializeField] Transform face;
        [SerializeField] SpriteRenderer[] eyes;
        [SerializeField] SpriteRenderer mouth;
        [SerializeField] Transform[] feet;
        [SerializeField] Transform[] hands;
        [SerializeField] Transform antenna;
        [SerializeField] Transform[] flames;

        [Header("Se tiñen con el vestuario")]
        [SerializeField] SpriteRenderer[] colored;
        [SerializeField] SpriteRenderer[] accented;
        [SerializeField] SpriteRenderer[] metal;
        [SerializeField] SpriteRenderer[] lights;
        [SerializeField] SpriteRenderer[] glows;
        [SerializeField] SpriteRenderer visor;
        [SerializeField] SpriteRenderer pattern;
        [SerializeField] SpriteRenderer hat;

        [Header("Estela y mejoras")]
        [SerializeField] TrailRenderer trail;
        [SerializeField] ParticleSystem trailSparks;
        [SerializeField] Transform twinkle;
        [SerializeField] SpriteRenderer aura;
        [SerializeField] ParticleSystem auraSparks;
        [SerializeField] Color plainMetal = new Color(0.86f, 0.89f, 0.95f);
        [SerializeField] Color goldMetal = new Color(1, 0.79f, 0.3f);

        [Header("Gestos")]
        [SerializeField] Sprite eyeClosed;
        [SerializeField] Sprite eyeScared;
        [SerializeField] Sprite mouthSmile;
        [SerializeField] Sprite mouthOpen;

        [Header("Opcional: vacío en la portada")]
        [SerializeField] RobotMotor motor;
        [SerializeField] GravityController gravity;

        Vector3[] footRest, handRest;
        Vector3 faceRest, headRest;
        float angle, walk, stretch, stretchVelocity, look, lean, antennaAngle, antennaVelocity, blinkAt;
        float nod, nodVelocity, thrust, idle, twinkleAt, spin;
        float stepSide = 1;
        Mood mood;
        float moodUntil;
        Color lightColor = Color.yellow;
        Sprite eyeOpen, eyeHappy;
        int level;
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
            headRest = head.localPosition;
            blinkAt = Time.time + 2;
        }

        // ---------- Vestuario ----------

        public void Dress(Look wear)
        {
            Suit suit = wear.suit;
            level = wear.level;
            lightColor = suit.light;
            foreach (SpriteRenderer r in colored) r.color = suit.color;
            foreach (SpriteRenderer r in accented) r.color = suit.accent;
            foreach (SpriteRenderer r in metal) r.color = level > 0 ? goldMetal : plainMetal;
            visor.color = suit.visor;
            pattern.sprite = suit.pattern;

            hat.sprite = wear.hat.sprite;
            antenna.gameObject.SetActive(!wear.hat.hidesAntenna);

            eyeOpen = wear.eyes.open;
            eyeHappy = wear.eyes.happy;

            TrailStyle t = wear.trail;
            Gradient g = t.gradient;
            if (t.suitColors)
            {
                g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(suit.light, 0), new GradientColorKey(suit.color, 1) },
                    new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0, 1) });
            }
            trail.colorGradient = g;
            trail.widthMultiplier = t.width;
            trailSparks.gameObject.SetActive(t.particle != null);
            if (t.particle != null)
            {
                ParticleSystem.TextureSheetAnimationModule sheet = trailSparks.textureSheetAnimation;
                sheet.SetSprite(0, t.particle);
                ParticleSystem.MainModule main = trailSparks.main;
                main.startColor = t.particleColor;
            }

            twinkle.gameObject.SetActive(level > 0);
            aura.gameObject.SetActive(level > 1);
            Color a = suit.light;
            a.a = 0.3f;
            aura.color = a;
            ParticleSystem.MainModule sparks = auraSparks.main;
            sparks.startColor = suit.light;
        }

        public void ClearTrail()
        {
            trail.Clear();
            if (trailSparks.gameObject.activeSelf) { trailSparks.Clear(); trailSparks.Play(); }
        }

        // ---------- Sucesos ----------

        public void SetMood(Mood value, float seconds) { mood = value; moodUntil = Time.time + seconds; }

        public void OnSpawn()
        {
            StopAllCoroutines();
            scripted = false;
            gameObject.SetActive(true);
            mood = Mood.Normal;
            angle = Sign > 0 ? 180 : 0;
            stretch = nod = idle = 0;
            pivot.localScale = Vector3.one;
            transform.position = motor.Position;
            ClearTrail();
            Tween.Run(this, 0.5f, t => pivot.localScale = Vector3.one * t, Ease.OutElastic);
            Vfx.Play(VfxKind.Spawn, motor.Position);
        }

        public void OnFlip()
        {
            stretchVelocity = 9;
            antennaVelocity += 700;
            nodVelocity -= 160;
            thrust = 2;
            SetMood(Mood.Scared, 0.3f);
        }

        public void OnLand(float speed)
        {
            stretchVelocity = -Mathf.Lerp(3, 10, speed / 17);
            nodVelocity += Mathf.Lerp(40, 220, speed / 17);
        }

        /// <summary>Salto de alegría al estrenar algo.</summary>
        public void Celebrate()
        {
            SetMood(Mood.Happy, 1.4f);
            stretchVelocity = 11;
            antennaVelocity += 900;
            thrust = 2;
        }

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
            foreach (SpriteRenderer e in eyes) e.sprite = eyeHappy;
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

        // ---------- Animación ----------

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
            bool still = Grounded && Mathf.Abs(speed) < 0.1f;
            float breathe = still ? Mathf.Sin(Time.time * 3.4f) * 0.018f : 0;
            body.localScale = new Vector3(1 - s * 0.7f - breathe, 1 + s + breathe, 1);

            idle = still ? idle + dt : 0;
            Walk(speed, upright, dt);
            Head(speed, upright, dt);
            Face(speed, upright, dt);
            Lights(speed, dt);
            Extras(dt);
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
            float toward = speed * upright;
            float wave = idle % 6 > 3.2f && idle % 6 < 4.8f ? 1 : 0; // saluda si lleva un rato quieto
            for (int i = 0; i < feet.Length; i++)
            {
                float phase = walk + i * Mathf.PI, side = i == 0 ? -1 : 1;
                Vector3 p = footRest[i];
                p.x += Mathf.Cos(phase) * 0.13f * amount;
                p.y += Mathf.Max(0, Mathf.Sin(phase)) * 0.12f * amount + (Grounded ? 0 : -0.04f);
                feet[i].localPosition = p;
                // Al andar, las dos botas apuntan hacia donde va.
                float facing = Mathf.Abs(toward) > 0.6f ? Mathf.Sign(toward) : side;
                Vector3 fs = feet[i].localScale;
                feet[i].localScale = new Vector3(Mathf.Abs(fs.y) * facing, fs.y, 1);
                feet[i].localRotation = Quaternion.Euler(0, 0, Grounded ? -Mathf.Cos(phase) * 16 * amount * facing : -side * 14);

                Vector3 h = handRest[i];
                h.x += -Mathf.Cos(phase) * 0.1f * amount;
                h.y += Grounded ? Mathf.Sin(Time.time * 3 + i) * 0.015f : 0.2f;
                float turn = Grounded ? 0 : side * 30;
                if (wave > 0 && i == 1)
                {
                    h += new Vector3(0.05f, 0.34f, 0);
                    turn = 20 + Mathf.Sin(Time.time * 14) * 26;
                }
                hands[i].localPosition = Vector3.Lerp(hands[i].localPosition, h, 1 - Mathf.Exp(-18 * dt));
                hands[i].localRotation = Quaternion.Lerp(hands[i].localRotation, Quaternion.Euler(0, 0, turn), 1 - Mathf.Exp(-18 * dt));
            }
            if (wave > 0 && mood == Mood.Normal) SetMood(Mood.Happy, 0.1f);
            body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(walk)) * 0.05f * amount, 0);
        }

        /// <summary>La cabeza y la antena llegan un poco más tarde que el cuerpo.</summary>
        void Head(float speed, float upright, float dt)
        {
            Ease.Spring(ref nod, ref nodVelocity, 230, 13, 0, dt);
            float bob = Mathf.Clamp(nod * 0.01f, -0.09f, 0.09f);
            head.localPosition = headRest + new Vector3(0, -bob, 0);
            head.localRotation = Quaternion.Euler(0, 0, speed * upright * 0.9f + Mathf.Sin(Time.time * 1.7f) * 1.5f);

            Ease.Spring(ref antennaAngle, ref antennaVelocity, 190, 9, -speed * 60 * upright, dt);
            float tip = Mathf.Clamp(antennaAngle, -60, 60);
            antenna.localRotation = Quaternion.Euler(0, 0, tip);
            hat.transform.localRotation = Quaternion.Euler(0, 0, tip * 0.18f);
        }

        void Face(float speed, float upright, float dt)
        {
            look = Mathf.Lerp(look, Mathf.Clamp(speed / 4, -1, 1), 1 - Mathf.Exp(-10 * dt));
            face.localPosition = faceRest + new Vector3(look * upright * 0.05f, 0, 0);

            if (Time.time > moodUntil) mood = Mood.Normal;
            Sprite eye = mood == Mood.Happy ? eyeHappy : mood == Mood.Scared ? eyeScared : eyeOpen;
            if (mood == Mood.Normal)
            {
                if (Time.time > blinkAt + 0.12f) blinkAt = Time.time + (Random.value < 0.25f ? 0.12f : Random.Range(1.6f, 4f));
                if (Time.time > blinkAt) eye = eyeClosed;
            }
            foreach (SpriteRenderer e in eyes) e.sprite = eye;
            mouth.sprite = mood == Mood.Scared ? mouthOpen : mouthSmile;
        }

        void Lights(float speed, float dt)
        {
            bool charged = gravity == null || gravity.Energy > 0 || gravity.FreeFlips;
            Color c = charged ? lightColor : new Color(1, 0.25f, 0.3f);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * (charged ? 4 : 14));
            foreach (SpriteRenderer r in lights) r.color = c;
            c.a = 0.5f * pulse;
            foreach (SpriteRenderer r in glows) r.color = c;

            // Propulsores: chispa al andar y llamarada al cambiar la gravedad.
            thrust = Mathf.MoveTowards(thrust, Grounded ? Mathf.Abs(speed) > 0.5f ? 0.35f : 0 : 1, dt * 5);
            for (int i = 0; i < flames.Length; i++)
            {
                float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 47 + i * 2);
                flames[i].localScale = new Vector3(Mathf.Clamp01(thrust * 2) * (0.8f + thrust * 0.15f), thrust * flicker, 1);
            }
        }

        void Extras(float dt)
        {
            if (level < 1) return;
            // Destello que recorre el casco cada poco.
            float t = Time.time - twinkleAt;
            if (t > 1.9f)
            {
                twinkleAt = Time.time;
                t = 0;
                twinkle.localPosition = new Vector3(Random.Range(-0.24f, 0.24f), Random.Range(0.32f, 0.42f), 0);
            }
            twinkle.localScale = Vector3.one * (Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI) * 0.75f);
            twinkle.localRotation = Quaternion.Euler(0, 0, t * 90);
            if (level < 2) return;
            spin += dt * 26;
            aura.transform.localRotation = Quaternion.Euler(0, 0, spin);
            aura.transform.localScale = Vector3.one * (1 + 0.06f * Mathf.Sin(Time.time * 2.6f)) * 1.15f;
        }
    }
}
