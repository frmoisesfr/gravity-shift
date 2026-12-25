using System;
using System.Collections;
using UnityEngine;

namespace GravityShift
{
    /// <summary>Curvas de animación compartidas y animaciones breves por código.</summary>
    public static class Ease
    {
        /// <summary>Muelle en pasos cortos: no se descontrola aunque un fotograma tarde mucho.</summary>
        public static void Spring(ref float value, ref float velocity, float stiffness, float damping, float push, float dt)
        {
            const float Step = 1f / 120;
            for (float left = Mathf.Min(dt, 0.1f); left > 0; left -= Step)
            {
                float h = Mathf.Min(left, Step);
                velocity += (push - stiffness * value - damping * velocity) * h;
                value += velocity * h;
            }
        }

        public static float Linear(float t) => t;
        public static float OutCubic(float t) => 1 - Mathf.Pow(1 - t, 3);
        public static float InCubic(float t) => t * t * t;
        public static float InOut(float t) => t * t * (3 - 2 * t);
        public static float OutBack(float t) { t -= 1; return 1 + 2.70158f * t * t * t + 1.70158f * t * t; }
        public static float OutElastic(float t) =>
            t <= 0 ? 0 : t >= 1 ? 1 : Mathf.Pow(2, -9 * t) * Mathf.Sin((t * 9 - 0.75f) * 2.0944f) + 1;
    }

    public static class Tween
    {
        /// <summary>Llama a <paramref name="step"/> de 0 a 1. Usa tiempo real para funcionar en pausa.</summary>
        public static Coroutine Run(MonoBehaviour owner, float duration, Action<float> step,
            Func<float, float> ease = null, float delay = 0, Action done = null)
        {
            if (!owner.isActiveAndEnabled) { step(1); done?.Invoke(); return null; }
            return owner.StartCoroutine(Play(duration, step, ease ?? Ease.OutCubic, delay, done));
        }

        static IEnumerator Play(float duration, Action<float> step, Func<float, float> ease, float delay, Action done)
        {
            step(ease(0));
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0; t < duration; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                step(ease(t / duration));
                yield return null;
            }
            step(ease(1));
            done?.Invoke();
        }
    }
}
