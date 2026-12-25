using UnityEngine;

namespace GravityShift
{
    /// <summary>Puerta EXIT: se abre al reunir todos los cristales.</summary>
    [ExecuteAlways]
    public sealed class ExitDoor : MonoBehaviour, ITouchable
    {
        public bool onCeiling;
        [SerializeField] Transform flip;
        [SerializeField] Transform door;
        [SerializeField] Transform portal;
        [SerializeField] SpriteRenderer glow;

        float nextHint;
        public bool Open { get; private set; }
        public Vector2 PortalCenter => portal.position;

        public void Configure(bool ceiling) { onCeiling = ceiling; Apply(); }

        void OnValidate()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
#endif
        }

        public void Apply() { if (flip != null) flip.localScale = new Vector3(1, onCeiling ? -1 : 1, 1); }

        public void ResetDoor()
        {
            StopAllCoroutines();
            Open = false;
            door.localPosition = Vector3.zero;
            door.localScale = Vector3.one;
            door.gameObject.SetActive(true);
            portal.localScale = Vector3.zero;
            glow.enabled = false;
        }

        public void Unlock()
        {
            if (Open) return;
            Open = true;
            glow.enabled = true;
            Vfx.Play(VfxKind.DoorOpen, PortalCenter);
            Sfx.Play(Sound.Unlock);
            Tween.Run(this, 0.35f, t => door.localScale = new Vector3(1 - t, 1 + t * 0.15f, 1), Ease.InCubic, 0, () => door.gameObject.SetActive(false));
            Tween.Run(this, 0.9f, t => portal.localScale = Vector3.one * t, Ease.OutElastic, 0.25f);
        }

        public void OnTouch(Robot robot)
        {
            if (Open) { robot.Reach(this); return; }
            if (Time.time < nextHint) return;
            nextHint = Time.time + 1.2f;
            robot.Reach(this);
            Tween.Run(this, 0.4f, t => door.localPosition = new Vector3(Mathf.Sin(t * 25) * 0.08f * (1 - t), 0, 0), Ease.Linear);
        }

        void Update()
        {
            if (!Application.isPlaying || !Open) return;
            portal.Rotate(0, 0, -220 * Time.deltaTime);
            Color c = glow.color;
            c.a = 0.5f + 0.2f * Mathf.Sin(Time.time * 5);
            glow.color = c;
        }
    }
}
