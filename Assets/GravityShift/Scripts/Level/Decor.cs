using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace GravityShift
{
    /// <summary>Adorno elástico: se mece, salta cuando pasa el robot y baila durante el vórtice.</summary>
    [AutoStaticsCleanup]
    public sealed partial class Decor : MonoBehaviour
    {
        [SerializeField] SpriteRenderer art;
        public bool upsideDown;

        public static Transform Watched;
        float phase, spring, velocity;
        bool visible = true;

        public SpriteRenderer Art => art;

        void Awake() => phase = transform.position.x * 1.3f;
        void OnBecameVisible() => visible = true;
        void OnBecameInvisible() => visible = false;

        void Update()
        {
            if (!visible && art.isVisible == false) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (Watched != null)
            {
                Vector2 d = Watched.position - transform.position;
                if (Mathf.Abs(d.x) < 0.8f && Mathf.Abs(d.y) < 1.8f && Mathf.Abs(velocity) < 1 && Mathf.Abs(spring) < 0.05f) velocity = -5;
            }
            Ease.Spring(ref spring, ref velocity, 140, 6, 0, dt);
            float dance = WorldFx.Vortex;
            float sway = Mathf.Sin(Time.time * (1.6f + dance * 7) + phase) * (3 + dance * 14);
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 7 + phase)) * dance * 0.25f;
            float s = Mathf.Clamp(spring, -0.4f, 0.5f) + hop;
            transform.localRotation = Quaternion.Euler(0, 0, sway);
            transform.localScale = new Vector3(1 - s * 0.6f, (1 + s) * (upsideDown ? -1 : 1), 1);
        }
    }
}
