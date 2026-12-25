using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    public sealed class PausePanel : UIPanel
    {
        [SerializeField] TMP_Text title;
        [SerializeField] Button resume, restart, levels, options;
        GameApp app;

        void Awake()
        {
            resume.onClick.AddListener(() => app.TogglePause());
            restart.onClick.AddListener(() => app.RestartLevel());
            levels.onClick.AddListener(() => { if (app.Mode == GameMode.Campaign) app.GoMap(); else app.GoHome(); });
            options.onClick.AddListener(() => app.OpenOptions());
        }

        public void Open(GameApp owner)
        {
            app = owner;
            title.text = app.Session.Level.title;
            Show();
        }
    }
}
