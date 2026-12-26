using System.Collections;
using UnityEngine;

namespace GravityShift
{
    public enum Mood { Normal, Happy, Scared }

    /// <summary>
    /// Aspecto del robot: lo viste con Dress(), le pone cara y mueve lo que cuelga de él (antena,
    /// bufanda, propulsores, estela). El cuerpo lo anima <see cref="RobotBody"/>.
    /// </summary>
    public sealed class RobotView : MonoBehaviour
    {
        [Header("Piezas")]
        [SerializeField] RobotBody body;
        [SerializeField] Transform pivot;
        [Tooltip("Nodo que se estira y se aplasta")] [SerializeField] Transform squash;
        [SerializeField] Transform antenna;
        [SerializeField] Scarf[] scarf;
        [SerializeField] Transform[] flames;
        [SerializeField] SpriteRenderer shadow;

        [Header("Cara: giran alrededor del centro de la cabeza")]
        [SerializeField] Transform[] eyes;
        [SerializeField] Transform[] brows;
        [SerializeField] Transform mouth;
        [SerializeField] Vector2 eyeAt = new Vector2(16.5f, 1.5f), browAt = new Vector2(17, 25);
        [SerializeField] float mouthAt = -21;

        [Header("Se tiñen con el vestuario")]
        [SerializeField] MeshRenderer helmet;
        [SerializeField] MeshRenderer[] colored;
        [SerializeField] MeshRenderer[] accented;
        [SerializeField] MeshRenderer[] metal;
        [SerializeField] MeshRenderer[] lights;
        [SerializeField] MeshRenderer[] cloth;
        [SerializeField] MeshRenderer visor;
        [Tooltip("Claras u oscuras, según el marco del visor")] [SerializeField] MeshRenderer[] browBars;
        [SerializeField] SpriteRenderer[] glows;
        [SerializeField] MeshFilter hat, spinner;

        [Header("Estela y mejoras")]
        [SerializeField] TrailRenderer trail;
        [SerializeField] ParticleSystem trailSparks;
        [SerializeField] Transform twinkle;
        [SerializeField] SpriteRenderer aura;
        [SerializeField] ParticleSystem auraSparks;
        [SerializeField] Color plainMetal = new Color(0.80f, 0.85f, 0.95f);
        [SerializeField] Color darkBrow = new Color(0.14f, 0.15f, 0.34f);
        [SerializeField] Color goldMetal = new Color(1, 0.76f, 0.25f);

        [Header("Gestos")]
        [SerializeField] Texture eyeScared;
        [SerializeField] Texture mouthSmile, mouthOpen, mouthCalm;

        [Header("Opcional: vacío en la portada")]
        [SerializeField] RobotMotor motor;
        [SerializeField] GravityController gravity;

        static readonly int ColorId = Shader.PropertyToID("_Color"), TintId = Shader.PropertyToID("_Tint"),
            PatternId = Shader.PropertyToID("_Pattern"), MainTexId = Shader.PropertyToID("_MainTex");

        Material helmetPaint, colorPaint, accentPaint, metalPaint, lightPaint, visorPaint, clothPaint, browPaint, eyePaint, mouthPaint;
        float angle, goal, stretch, stretchVelocity, look, antennaAngle, antennaVelocity, blinkAt, blink, surprise;
        float thrust, twinkleAt, spin, spinSpeed, browAngle, browLift;
        int lastSign;
        float stepSide = 1;
        Mood mood;
        float moodUntil;
        Color lightColor = Color.yellow;
        Texture eyeOpen, eyeHappy;
        int level;
        bool leaving;

        // La portada mueve el muñeco sin física.
        public float PuppetSpeed { get; set; }
        public int PuppetSign { get; set; } = -1;
        public bool PuppetGrounded { get; set; } = true;

        void Awake()
        {
            blinkAt = Time.time + 2;
            body.Stepped += OnStep;
            body.Skidded += () => { if (motor != null) Vfx.Play(VfxKind.Land, FeetPoint, Sign > 0 ? 180 : 0); };
            Settle();
        }

        void OnDestroy()
        {
            foreach (Material m in new[] { helmetPaint, colorPaint, accentPaint, metalPaint, lightPaint, visorPaint, clothPaint, browPaint, eyePaint, mouthPaint })
                if (m != null) Destroy(m);
        }

        Vector2 FeetPoint => (Vector2)transform.position + new Vector2(0, Sign * 0.43f);

        // ---------- Vestuario ----------

        // Cada robot usa copias de los materiales para poder llevar sus propios colores.
        static Material Paint(ref Material copy, params Renderer[] targets)
        {
            if (copy == null)
            {
                copy = new Material(targets[0].sharedMaterial);
                foreach (Renderer r in targets) r.sharedMaterial = copy;
            }
            return copy;
        }

        public void Dress(Look wear)
        {
            Suit suit = wear.suit;
            level = wear.level;
            lightColor = suit.light;
            Paint(ref helmetPaint, helmet).SetColor(ColorId, suit.color);
            helmetPaint.SetColor(TintId, suit.accent);
            helmetPaint.SetTexture(PatternId, suit.pattern != null ? suit.pattern.texture : Texture2D.blackTexture);
            Paint(ref colorPaint, colored).SetColor(ColorId, suit.color);
            Paint(ref accentPaint, accented).SetColor(ColorId, suit.accent);
            Paint(ref metalPaint, metal).SetColor(ColorId, level > 0 ? goldMetal : plainMetal);
            Paint(ref lightPaint, lights).SetColor(ColorId, suit.light);
            Paint(ref clothPaint, cloth).SetColor(ColorId, suit.light);
            Paint(ref browPaint, browBars).SetColor(ColorId, suit.accent.grayscale > 0.5f ? darkBrow : Color.white);
            Paint(ref visorPaint, visor).SetColor(ColorId, suit.visor);

            hat.sharedMesh = wear.hat.model;
            spinner.sharedMesh = wear.hat.spinner;
            hat.gameObject.SetActive(wear.hat.model != null);
            spinner.gameObject.SetActive(wear.hat.spinner != null);
            antenna.gameObject.SetActive(!wear.hat.hidesAntenna);

            eyeOpen = wear.eyes.open.texture;
            eyeHappy = wear.eyes.happy.texture;
            Paint(ref eyePaint, eyes[0].GetComponent<Renderer>(), eyes[1].GetComponent<Renderer>()).SetTexture(MainTexId, eyeOpen);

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

        void Settle()
        {
            leaving = false;
            lastSign = Sign;
            angle = goal = Sign > 0 ? 180 : 0;
            stretch = stretchVelocity = surprise = browLift = 0;
            browAngle = 3;
            body.ResetPose();
        }

        public void OnSpawn()
        {
            StopAllCoroutines();
            gameObject.SetActive(true);
            mood = Mood.Normal;
            Settle();
            pivot.localScale = Vector3.one;
            transform.position = motor.Position;
            ClearTrail();
            foreach (Scarf s in scarf) s.Place();
            Tween.Run(this, 0.5f, t => pivot.localScale = Vector3.one * Mathf.Max(0.01f, t), Ease.OutElastic);
            Vfx.Play(VfxKind.Spawn, motor.Position);
        }

        public void OnFlip()
        {
            stretchVelocity = 5;
            antennaVelocity += 700;
            spinSpeed += 900;
            surprise = 1;
            thrust = 2;
            SetMood(Mood.Scared, 0.24f);
        }

        public void OnLand(float speed)
        {
            float force = Mathf.Clamp01(speed / 17);
            stretchVelocity = -Mathf.Lerp(1.2f, 6, force);
            body.Land(force);
            antennaVelocity += 260 * force;
            if (speed > 6) blink = 1; // aprieta los ojos en el golpe
        }

        /// <summary>Salto de alegría al estrenar algo.</summary>
        public void Celebrate()
        {
            SetMood(Mood.Happy, 1.4f);
            stretchVelocity = 7;
            antennaVelocity += 900;
            spinSpeed += 1200;
            thrust = 2;
        }

        public void OnDeath()
        {
            StopAllCoroutines();
            trail.Clear();
            gameObject.SetActive(false);
        }

        public void OnExit(Vector2 portal) { SetMood(Mood.Happy, 5); StartCoroutine(Absorb(portal)); }

        // Celebra con los brazos en alto y salta girando dentro del portal.
        IEnumerator Absorb(Vector2 portal)
        {
            leaving = true;
            Vector3 from = transform.position;
            float a = angle;
            for (float t = 0; t < 0.8f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01((t - 0.2f) / 0.6f), spinning = Ease.InCubic(k);
                Vector3 hop = new Vector3(0, -Sign * Mathf.Sin(Mathf.Clamp01(t / 0.5f) * Mathf.PI) * 0.28f, 0);
                transform.position = Vector3.Lerp(from, portal, Ease.InOut(k)) + hop;
                angle = goal = a + 720 * spinning;
                pivot.localScale = Vector3.one * Mathf.Max(0.01f, 1 - spinning);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        void OnStep()
        {
            if (motor == null) return;
            stepSide = -stepSide;
            Sfx.Play(Sound.Step, stepSide > 0 ? 1 : 1.15f, 0.5f);
        }

        // ---------- Animación ----------

        int Sign => gravity != null ? gravity.EffectiveSign : PuppetSign;
        float SpeedX => motor != null ? motor.VelocityX : PuppetSpeed;
        bool Grounded => motor != null ? motor.Grounded : PuppetGrounded;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (motor != null && !leaving) transform.position = motor.Smoothed;
            Animate(dt);
        }

        /// <summary>Avanza la animación. El estudio de retratos la llama a mano.</summary>
        public void Animate(float dt)
        {
            float speed = leaving ? 0 : SpeedX;
            bool grounded = Grounded || leaving;
            if (Sign != lastSign)
            {
                // Voltereta hacia donde mira, siempre media vuelta.
                lastSign = Sign;
                goal -= 180 * body.Facing;
                body.Somersault();
            }
            if (!leaving) angle = Mathf.Lerp(Mathf.MoveTowards(angle, goal, 190 * dt), goal, 1 - Mathf.Exp(-9.5f * dt));
            float upright = Mathf.Cos(angle * Mathf.Deg2Rad);
            pivot.localRotation = Quaternion.Euler(0, 0, angle);

            float fall = motor != null ? motor.FallSpeed : grounded ? 0 : 9;
            Ease.Spring(ref stretch, ref stretchVelocity, 280, 17, 0, dt);
            float s = Mathf.Clamp(stretch + (grounded ? 0 : Mathf.Clamp01(fall / 17) * 0.09f), -0.2f, 0.22f);
            squash.localScale = new Vector3(1 - s * 0.55f, 1 + s, 1 - s * 0.55f);
            squash.localPosition = new Vector3(0, grounded ? 0.43f * s : 0, 0); // se aplasta contra el suelo

            body.Tick(new RobotBody.Motion { speed = speed, upright = upright, fall = fall, grounded = grounded, cheer = leaving || mood == Mood.Happy && Time.time < moodUntil && Mathf.Abs(speed) < 0.1f }, dt);

            Ease.Spring(ref antennaAngle, ref antennaVelocity, 190, 8, speed * body.Facing * 420 , dt);
            antenna.localRotation = Quaternion.Euler(Mathf.Clamp(antennaAngle, -55, 55), 0, 0);
            float floor = pivot.position.y + Sign * 0.38f * pivot.lossyScale.y;
            foreach (Scarf tail in scarf) { tail.Down = Sign; tail.Floor = grounded ? floor : null; tail.Tick(dt); }
            spinSpeed = Mathf.Lerp(spinSpeed, 160 + Mathf.Abs(speed) * 190 + (grounded ? 0 : 900), 1 - Mathf.Exp(-3 * dt));
            if (spinner.gameObject.activeSelf) spinner.transform.localRotation *= Quaternion.Euler(0, spinSpeed * dt, 0);

            Face(speed, dt);
            Lights(speed, grounded, dt);
            Extras(dt);
        }

        void Face(float speed, float dt)
        {
            if (Time.time > moodUntil) mood = Mood.Normal;
            bool happy = mood == Mood.Happy || body.Waving, scared = mood == Mood.Scared, running = Mathf.Abs(speed) > 3;

            // Parpadeo con párpado de verdad: se cierra rápido y se abre despacio.
            if (Time.time > blinkAt)
            {
                blink = 1;
                blinkAt = Time.time + (Random.value < 0.22f ? 0.24f : Random.Range(1.8f, 4.4f));
            }
            blink = Mathf.MoveTowards(blink, 0, dt / 0.17f);
            float lid = happy ? 1 : 1 - Mathf.Sin(Mathf.Clamp01(blink) * Mathf.PI) * 0.94f;
            surprise = Mathf.MoveTowards(surprise, 0, dt / 0.35f);
            float wide = 1 + surprise * 0.16f - body.Skid * 0.12f;

            look = Mathf.Lerp(look, running ? 0.55f : body.Gaze, 1 - Mathf.Exp(-12 * dt));
            eyePaint?.SetTexture(MainTexId, happy ? eyeHappy : scared ? eyeScared : eyeOpen);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1; // girar hacia +Y lleva la pieza a la izquierda de la pantalla
                eyes[i].localRotation = Quaternion.Euler(eyeAt.y + surprise * 2, side * eyeAt.x - look * 5, 0);
                eyes[i].localScale = new Vector3(2 - wide + (1 - lid) * 0.12f, lid * wide, 1);
            }

            float angleGoal = scared || surprise > 0.2f ? 14 : happy ? 8 : running || body.Skid > 0.4f ? -15 : 3;
            float liftGoal = scared || surprise > 0.2f ? 5 : happy ? 4 : running ? -3.5f : Mathf.Abs(body.Gaze) * 2.5f;
            browAngle = Mathf.Lerp(browAngle, angleGoal, 1 - Mathf.Exp(-16 * dt));
            browLift = Mathf.Lerp(browLift, liftGoal - (1 - lid) * 2.5f, 1 - Mathf.Exp(-16 * dt));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                brows[i].localRotation = Quaternion.Euler(browAt.y + browLift, side * browAt.x - look * 4, 0) * Quaternion.Euler(0, 0, side * browAngle);
            }

            if (mouthPaint == null) Paint(ref mouthPaint, mouth.GetComponent<Renderer>());
            mouthPaint.SetTexture(MainTexId, scared || body.Skid > 0.4f ? mouthOpen : happy || running ? mouthSmile : mouthCalm);
            mouth.localRotation = Quaternion.Euler(mouthAt, -look * 5, 0);
        }

        void Lights(float speed, bool grounded, float dt)
        {
            bool charged = gravity == null || gravity.Energy > 0 || gravity.FreeFlips;
            Color c = charged ? lightColor : new Color(1, 0.25f, 0.3f);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * (charged ? 4 : 14));
            if (lightPaint != null) lightPaint.SetColor(ColorId, c);
            c.a = 0.4f * pulse;
            foreach (SpriteRenderer r in glows) r.color = c;

            // Propulsores: chispa al correr y llamarada al cambiar la gravedad.
            thrust = Mathf.MoveTowards(thrust, grounded ? Mathf.Abs(speed) > 3 ? 0.3f : 0 : 0.8f, dt * 5);
            for (int i = 0; i < flames.Length; i++)
            {
                float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 47 + i * 2);
                flames[i].localScale = new Vector3(Mathf.Clamp01(thrust * 2) * (0.7f + thrust * 0.12f), thrust * 0.8f * flicker, 1);
            }

            Color dark = shadow.color;
            dark.a = Mathf.MoveTowards(dark.a, grounded && !leaving ? 0.42f : 0, dt * 5);
            shadow.color = dark;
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
                twinkle.localPosition = new Vector3(Random.Range(-0.24f, 0.24f), Random.Range(0.30f, 0.44f), 0);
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
