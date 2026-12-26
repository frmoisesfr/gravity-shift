using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Retrato del robot hecho con imágenes de la interfaz. Se viste igual que RobotView.</summary>
    public sealed class RobotPortrait : MonoBehaviour
    {
        [SerializeField] Image[] colored, accented, metal, lights, eyes;
        [SerializeField] Image visor, pattern, hat;
        [SerializeField] GameObject antenna;
        [SerializeField] Color plainMetal = new Color(0.86f, 0.89f, 0.95f);
        [SerializeField] Color goldMetal = new Color(1, 0.79f, 0.3f);

        public void Dress(Look wear)
        {
            foreach (Image i in colored) i.color = wear.suit.color;
            foreach (Image i in accented) i.color = wear.suit.accent;
            foreach (Image i in metal) i.color = wear.level > 0 ? goldMetal : plainMetal;
            foreach (Image i in lights) i.color = wear.suit.light;
            visor.color = wear.suit.visor;
            pattern.sprite = wear.suit.pattern;
            hat.enabled = wear.hat.sprite != null;
            hat.sprite = wear.hat.sprite;
            antenna.SetActive(!wear.hat.hidesAntenna);
            foreach (Image i in eyes) i.sprite = wear.eyes.open;
        }
    }
}
