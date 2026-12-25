using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    public sealed class RobotCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image frame;
        [SerializeField] Image[] painted;
        [SerializeField] Image bulb;
        [SerializeField] TMP_Text title;

        public void Set(RobotSkin skin, bool open, bool selected, UnityEngine.Events.UnityAction pick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(pick);
            button.interactable = open;
            Color c = open ? skin.color : new Color(0.25f, 0.23f, 0.4f);
            foreach (Image i in painted) i.color = c;
            bulb.color = open ? skin.light : c;
            title.text = open ? skin.name : $"{skin.stars} estrellas";
            frame.color = selected ? new Color(1, 0.82f, 0.25f) : new Color(0.3f, 0.26f, 0.62f);
        }
    }
}
