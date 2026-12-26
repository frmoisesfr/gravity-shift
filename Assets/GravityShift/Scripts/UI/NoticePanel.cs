using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Aviso con texto largo, como las notificaciones legales del servicio de ranking.</summary>
    public sealed class NoticePanel : UIPanel
    {
        [SerializeField] TMP_Text text;
        [SerializeField] Button close;

        void Awake() => close.onClick.AddListener(Hide);

        public void Open(string message)
        {
            text.text = message;
            Show();
        }
    }
}
