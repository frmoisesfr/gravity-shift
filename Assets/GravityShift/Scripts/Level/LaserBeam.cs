using UnityEngine;

namespace GravityShift
{
    /// <summary>Láser vertical intermitente que avisa antes de encenderse.</summary>
    [ExecuteAlways]
    public sealed class LaserBeam : MonoBehaviour, ITouchable
    {
        public float height = 7;
        public float on = 1.1f, off = 1.5f;
        [Range(0, 1)] public float phase;

        [SerializeField] SpriteRenderer beam, core, warning;
        [SerializeField] Transform topEmitter;
        [SerializeField] Transform[] emitters;
        [SerializeField] BoxCollider2D trigger;

        const float WarnTime = 0.45f;
        public bool Lit { get; private set; }

        public void Configure(float newHeight, float newOn, float newOff, float newPhase)
        {
            height = newHeight;
            on = newOn;
            off = newOff;
            phase = newPhase;
            Apply();
        }

        void OnValidate()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
#endif
        }

        public void Apply()
        {
            if (beam == null) return;
            foreach (SpriteRenderer r in new[] { beam, core, warning }) r.transform.localPosition = new Vector3(0, height * 0.5f, 0);
            beam.transform.localScale = new Vector3(1.1f, height * 2, 1);
            core.transform.localScale = new Vector3(0.45f, height * 2, 1);
            warning.transform.localScale = new Vector3(0.12f, height * 2, 1);
            topEmitter.localPosition = new Vector3(0, height, 0);
            trigger.offset = new Vector2(0, height * 0.5f);
            trigger.size = new Vector2(0.22f, height);
        }

        /// <summary>Segundos hasta que cambia de estado.</summary>
        public float TimeToChange(float clock)
        {
            float t = Mathf.Repeat(clock + phase * (on + off), on + off);
            return t < off ? off - t : on + off - t;
        }

        public void Tick(float clock)
        {
            float t = Mathf.Repeat(clock + phase * (on + off), on + off);
            Lit = t >= off;
            trigger.enabled = Lit;
            bool warn = !Lit && t > off - WarnTime;
            beam.enabled = core.enabled = Lit;
            warning.enabled = warn;
            float s = Lit ? 1.12f : warn ? 1 + 0.12f * Mathf.Sin(clock * 50) : 1;
            foreach (Transform e in emitters) e.localScale = new Vector3(1 / s, s * Mathf.Sign(e.localScale.y), 1);
            if (Lit) beam.transform.localScale = new Vector3(1 + Mathf.Sin(clock * 40) * 0.15f, height * 2, 1);
        }

        public void OnTouch(Robot robot) { if (Lit) robot.Kill(); }
    }
}
