using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Una fila de la tabla: puesto, apodo y marca.</summary>
    public sealed class RankingRow : MonoBehaviour
    {
        [SerializeField] Image back, medal;
        [SerializeField] TMP_Text rank, nickname, time;
        [SerializeField] Color plain = new Color(0.2f, 0.16f, 0.49f), mine = new Color(0.18f, 0.71f, 0.94f);
        [SerializeField] Color[] medals = { new Color(1, 0.79f, 0.2f), new Color(0.78f, 0.82f, 0.92f), new Color(0.88f, 0.55f, 0.3f) };

        public void Set(RankingEntry e)
        {
            back.color = e.Mine ? mine : plain;
            medal.enabled = e.Rank <= medals.Length;
            if (medal.enabled) medal.color = medals[e.Rank - 1];
            rank.text = e.Rank.ToString();
            nickname.text = e.Name;
            time.text = Ranking.Clock(e.Ms);
        }
    }
}
