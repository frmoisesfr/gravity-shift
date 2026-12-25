using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Elección de robot. Se desbloquean con estrellas.</summary>
    public sealed class RobotsPanel : UIPanel
    {
        [SerializeField] RobotCard[] cards;
        [SerializeField] Button close;
        GameApp app;

        void Awake() => close.onClick.AddListener(Hide);

        public void Open(GameApp owner)
        {
            app = owner;
            Refresh();
            Show();
        }

        void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int k = i;
                RobotSkin skin = app.Settings.skins[i];
                cards[i].Set(skin, Progress.TotalStars >= skin.stars, Progress.Skin == i, () =>
                {
                    Progress.Skin = k;
                    app.ApplySkin();
                    Refresh();
                });
            }
        }
    }
}
