using System.Collections.Generic;
using UnityEngine;

namespace GravityShift
{
    /// <summary>
    /// Fotografía al robot en 3D para las tarjetas del vestuario, con un muñeco y una cámara apartados
    /// de la escena. Cada aspecto se dibuja una sola vez.
    /// </summary>
    public sealed class RobotStudio : MonoBehaviour
    {
        [SerializeField] RobotView model;
        [SerializeField] Camera lens;
        [SerializeField] int size = 256;

        readonly Dictionary<string, RenderTexture> photos = new Dictionary<string, RenderTexture>();

        readonly Queue<(RenderTexture photo, Look look)> waiting = new Queue<(RenderTexture, Look)>();

        /// <summary>Devuelve la foto al momento; el dibujo aparece en ella unos fotogramas después.</summary>
        public Texture Shoot(Look look)
        {
            string key = $"{look.suit.id}/{look.level}/{look.hat.id}/{look.eyes.id}";
            if (photos.TryGetValue(key, out RenderTexture photo) && photo.IsCreated()) return photo;
            if (photo == null)
                photos[key] = photo = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = key, antiAliasing = 4 };
            photo.Create();
            RenderTexture active = RenderTexture.active;
            RenderTexture.active = photo;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = active;
            look.level = Mathf.Min(look.level, 1); // sin aura: no cabe en la tarjeta
            waiting.Enqueue((photo, look));
            return photo;
        }

        // Una foto por fotograma: los colores del muñeco solo pueden tener un valor en cada uno.
        void LateUpdate()
        {
            if (waiting.Count == 0) { if (model.gameObject.activeSelf) model.gameObject.SetActive(false); return; }
            (RenderTexture photo, Look look) = waiting.Dequeue();
            model.gameObject.SetActive(true);
            model.Dress(look);
            for (int i = 0; i < 12; i++) model.Animate(0.05f); // deja asentar la pose y la bufanda
            lens.targetTexture = photo;
            lens.Render();
            lens.targetTexture = null;
        }

        void OnDestroy()
        {
            foreach (RenderTexture r in photos.Values) if (r != null) { r.Release(); Destroy(r); }
        }
    }
}
