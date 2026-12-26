using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    public sealed class OptionsPanel : UIPanel
    {
        [SerializeField] Toggle sound, music, effects, buttons, fullscreen;
        [SerializeField] Button close, erase;
        [SerializeField] TMP_Text eraseLabel;
        GameApp app;
        bool armed;

        void Awake()
        {
            sound.onValueChanged.AddListener(v => Progress.Sound = v);
            music.onValueChanged.AddListener(v => Progress.Music = v);
            effects.onValueChanged.AddListener(v => Progress.Effects = v);
            fullscreen.onValueChanged.AddListener(v => Screen.fullScreen = v);
            buttons.onValueChanged.AddListener(v => { Progress.Buttons = v; app.ApplyControls(); });
            // En las aplicaciones móviles siempre se juega a pantalla completa.
            fullscreen.interactable = !Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;
            close.onClick.AddListener(Hide);
            erase.onClick.AddListener(Erase);
        }

        public void Open(GameApp owner)
        {
            app = owner;
            armed = false;
            eraseLabel.text = "Borrar progreso";
            erase.gameObject.SetActive(app.Session.Level == null);
            sound.SetIsOnWithoutNotify(Progress.Sound);
            music.SetIsOnWithoutNotify(Progress.Music);
            effects.SetIsOnWithoutNotify(Progress.Effects);
            buttons.SetIsOnWithoutNotify(Progress.Buttons);
            fullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
            Show();
        }

        void Erase()
        {
            if (!armed) { armed = true; eraseLabel.text = "¿Seguro? Toca otra vez"; return; }
            Progress.Erase();
            app.ApplySkin();
            app.ApplyControls();
            Hide();
            app.GoHome();
        }
    }
}
