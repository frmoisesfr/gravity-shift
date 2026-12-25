using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    public sealed class LevelButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image face;
        [SerializeField] TMP_Text number;
        [SerializeField] GameObject lockIcon;
        [SerializeField] StarRow stars;
        [SerializeField] GameObject clock;

        public void Set(GameApp app, int index, int label, bool open, bool timed, Color accent)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => app.PlayCampaign(index));
            button.interactable = open;
            number.text = label.ToString();
            number.gameObject.SetActive(open);
            lockIcon.SetActive(!open);
            clock.SetActive(open && timed);
            face.color = open ? accent : new Color(0.32f, 0.29f, 0.5f);
            stars.gameObject.SetActive(open);
            stars.Set(Progress.Stars(index));
        }
    }
}
