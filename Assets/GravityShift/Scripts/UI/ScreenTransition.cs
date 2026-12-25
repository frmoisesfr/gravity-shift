using System;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Cortina en espiral entre pantallas. Bloquea los toques mientras dura.</summary>
    public sealed class ScreenTransition : MonoBehaviour
    {
        [SerializeField] Image curtain;
        [SerializeField] RectTransform logo;
        [SerializeField] float seconds = 0.5f;
        static readonly int ProgressId = Shader.PropertyToID("_Progress"), AspectId = Shader.PropertyToID("_Aspect");
        Material material;

        public bool Busy { get; private set; }

        void Awake()
        {
            material = curtain.material = new Material(curtain.material);
            logo.localScale = Vector3.zero;
        }

        void OnDestroy() => Destroy(material);

        void Set(float v)
        {
            material.SetFloat(ProgressId, v);
            material.SetFloat(AspectId, (float)Screen.width / Mathf.Max(1, Screen.height));
            curtain.enabled = v > 0.001f;
        }

        public void OpenFromBlack()
        {
            Busy = true;
            Set(1);
            logo.localScale = Vector3.one;
            Open(0.5f);
        }

        public void Play(Action middle)
        {
            if (Busy) return;
            Busy = true;
            Sfx.Play(Sound.Whoosh);
            Tween.Run(this, 0.35f, t => logo.localScale = Vector3.one * t, Ease.OutBack, seconds * 0.6f);
            Tween.Run(this, seconds, Set, Ease.InOut, 0, () => { middle(); Open(0.12f); });
        }

        void Open(float delay)
        {
            Tween.Run(this, 0.22f, t => logo.localScale = Vector3.one * (1 - t), Ease.InCubic, delay);
            Tween.Run(this, seconds, t => Set(1 - t), Ease.InOut, delay + 0.08f, () => Busy = false);
        }
    }
}
