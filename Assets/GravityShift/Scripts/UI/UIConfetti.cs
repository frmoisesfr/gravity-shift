using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Confeti de interfaz que cae... y a mitad de camino cambia de gravedad.</summary>
    public sealed class UIConfetti : MonoBehaviour
    {
        struct Bit { public RectTransform rt; public Vector2 velocity; public float spin; }

        [SerializeField] Sprite[] shapes;
        [SerializeField] Color[] colors;
        readonly List<Bit> bits = new List<Bit>();
        float age = 99;

        public void Burst(int count)
        {
            Clear();
            age = 0;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Confeti", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.sizeDelta = Vector2.one * Random.Range(22, 46);
                rt.anchoredPosition = new Vector2(Random.Range(-80, 80), 260);
                var image = go.GetComponent<Image>();
                image.sprite = shapes[Random.Range(0, shapes.Length)];
                image.color = colors[Random.Range(0, colors.Length)];
                image.raycastTarget = false;
                float a = Random.Range(0.1f, 0.9f) * Mathf.PI;
                bits.Add(new Bit { rt = rt, velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(500, 1500), spin = Random.Range(-420, 420) });
            }
        }

        void Clear()
        {
            foreach (Bit b in bits) if (b.rt != null) Destroy(b.rt.gameObject);
            bits.Clear();
        }

        void OnDisable() => Clear();

        void Update()
        {
            if (bits.Count == 0) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            age += dt;
            float g = age < 1.1f || age > 1.9f ? -1500 : 2100;
            for (int i = 0; i < bits.Count; i++)
            {
                Bit b = bits[i];
                b.velocity.y += g * dt;
                b.velocity *= 1 - 0.7f * dt;
                b.rt.anchoredPosition += b.velocity * dt;
                b.rt.localRotation = Quaternion.Euler(0, 0, b.spin * age);
                b.rt.localScale = new Vector3(Mathf.Cos(age * 8 + i), 1, 1);
                bits[i] = b;
            }
            if (age > 5) Clear();
        }
    }
}
