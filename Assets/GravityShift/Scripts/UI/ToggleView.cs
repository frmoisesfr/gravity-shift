using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Interruptor deslizante.</summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class ToggleView : MonoBehaviour
    {
        [SerializeField] Image track;
        [SerializeField] RectTransform knob;
        [SerializeField] float travel = 36;
        [SerializeField] Color on = new Color(0.3f, 0.85f, 0.45f), off = new Color(0.45f, 0.42f, 0.62f);
        Toggle toggle;
        float k;

        void OnEnable() { toggle = GetComponent<Toggle>(); k = toggle.isOn ? 1 : 0; }

        void Update()
        {
            k = Mathf.Lerp(k, toggle.isOn ? 1 : 0, 1 - Mathf.Exp(-16 * Time.unscaledDeltaTime));
            knob.anchoredPosition = new Vector2(Mathf.Lerp(-travel, travel, k), 0);
            track.color = Color.Lerp(off, on, k);
        }
    }
}
