using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GravityShift
{
    /// <summary>Tarjeta de un mundo con su paisaje y sus niveles.</summary>
    public sealed class WorldCard : MonoBehaviour
    {
        [SerializeField] Image sky;
        [SerializeField] Image[] layers;
        [SerializeField] TMP_Text title, progress;
        [SerializeField] LevelButton[] buttons;
        [SerializeField] GameObject locked;
        [SerializeField] TMP_Text lockedText;

        public void Set(GameApp app, int world)
        {
            LevelCatalog.World w = app.Catalog.worlds[world];
            sky.color = Color.Lerp(w.theme.skyTop, w.theme.skyBottom, 0.35f);
            for (int i = 0; i < layers.Length; i++) layers[i].sprite = w.theme.layers[i];
            title.text = $"{world + 1}. {w.theme.title}";
            int first = app.Catalog.FirstLevelOf(world), got = 0;
            bool open = app.WorldOpen(world);
            for (int i = 0; i < buttons.Length; i++)
            {
                bool exists = i < w.levels.Length;
                buttons[i].gameObject.SetActive(exists && open);
                if (!exists) continue;
                got += Progress.Stars(first + i);
                buttons[i].Set(app, first + i, i + 1, app.LevelOpen(first + i), w.levels[i].timeLimit > 0, w.theme.accent);
            }
            progress.text = $"{got}/{w.levels.Length * 3}";
            locked.SetActive(!open);
            if (!open) lockedText.text = $"Consigue {app.Settings.worldStars[world]} estrellas para entrar";
        }
    }
}
