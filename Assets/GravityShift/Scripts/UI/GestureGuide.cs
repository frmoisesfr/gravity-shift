using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GravityShift
{
    /// <summary>
    /// Enseña los gestos con una mano animada hasta que el jugador los usa por primera vez.
    /// </summary>
    public sealed class GestureGuide : MonoBehaviour
    {
        [SerializeField] CanvasGroup moveGroup, flipGroup;
        [SerializeField] RectTransform moveHand, flipHand, flipRing;
        [SerializeField] CanvasGroup flipRingArt;
        [SerializeField] TMP_Text moveText, flipText;
        [SerializeField] float travel = 90;

        GameInput input;
        float moved;
        int flips;

        public bool Visible { get; set; }

        public void Bind(GameInput source, GravityController gravity)
        {
            input = source;
            gravity.Flipped += () => { if (Visible && ++flips >= 2 && !Progress.KnowsFlip) Progress.KnowsFlip = true; };
        }

        void Start()
        {
            bool touch = Touchscreen.current != null || Application.isMobilePlatform;
            moveText.text = touch ? "Desliza para moverte" : "Desliza o usa las flechas";
            flipText.text = touch ? "Toca para cambiar la gravedad" : "Haz clic o pulsa Espacio";
            moveGroup.alpha = flipGroup.alpha = 0;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            if (Visible && !Progress.KnowsMove)
            {
                moved += Mathf.Abs(input.Move) * dt;
                if (moved > 1) Progress.KnowsMove = true;
            }
            Fade(moveGroup, Visible && !Progress.KnowsMove, dt);
            Fade(flipGroup, Visible && !Progress.KnowsFlip, dt);

            moveHand.anchoredPosition = new Vector2(Mathf.Sin(t * 2.4f) * travel, moveHand.anchoredPosition.y);
            float beat = Mathf.Repeat(t, 1.1f) / 1.1f;
            flipHand.localScale = Vector3.one * (1 - 0.2f * Mathf.Sin(Mathf.Clamp01(beat / 0.35f) * Mathf.PI));
            float ring = Mathf.Clamp01((beat - 0.15f) / 0.6f);
            flipRing.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.2f, Ease.OutCubic(ring));
            flipRingArt.alpha = beat < 0.15f ? 0 : 1 - ring;
        }

        static void Fade(CanvasGroup g, bool on, float dt) => g.alpha = Mathf.MoveTowards(g.alpha, on ? 1 : 0, dt * 3.5f);
    }
}
