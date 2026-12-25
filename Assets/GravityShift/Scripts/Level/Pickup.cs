using UnityEngine;

namespace GravityShift
{
    public enum PickupKind { Crystal, Cell, Vortex }

    /// <summary>Cristal, celda de energía u orbe de vórtice.</summary>
    public sealed class Pickup : MonoBehaviour, ITouchable
    {
        public PickupKind kind;
        [SerializeField] Transform art;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] Collider2D trigger;
        [SerializeField] float spin;

        float phase;
        public bool Taken { get; private set; }

        void Awake() => phase = transform.position.x * 0.7f;

        public void ResetPickup()
        {
            Taken = false;
            StopAllCoroutines();
            trigger.enabled = true;
            art.gameObject.SetActive(true);
            glow.enabled = true;
            art.localScale = Vector3.one;
        }

        public void OnTouch(Robot robot)
        {
            if (Taken) return;
            Taken = true;
            trigger.enabled = false;
            glow.enabled = false;
            Vfx.Play(kind == PickupKind.Crystal ? VfxKind.Crystal : kind == PickupKind.Cell ? VfxKind.Cell : VfxKind.Vortex, transform.position);
            robot.Collect(this);
            Tween.Run(this, 0.22f, t => art.localScale = new Vector3(1 - t, 1 + t * 0.8f, 1), Ease.InCubic, 0, () => art.gameObject.SetActive(false));
        }

        void Update()
        {
            if (Taken) return;
            float t = Time.time * 2.4f + phase;
            art.localPosition = new Vector3(0, Mathf.Sin(t) * 0.1f, 0);
            float squash = Mathf.Sin(t * 2) * 0.04f;
            art.localScale = new Vector3(1 + squash, 1 - squash, 1);
            art.localRotation = spin != 0 ? Quaternion.Euler(0, 0, Time.time * spin) : Quaternion.Euler(0, 0, Mathf.Sin(t * 0.8f) * 7);
            glow.transform.localScale = Vector3.one * (1.7f + Mathf.Sin(t * 1.5f) * 0.18f);
        }
    }
}
