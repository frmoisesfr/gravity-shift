using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>Elegir o cambiar el apodo del ranking. Propone uno para no tener que escribir.</summary>
    public sealed class NicknamePanel : UIPanel
    {
        [SerializeField] TMP_InputField field;
        [SerializeField] Button save, another, close;
        [SerializeField] TMP_Text title, saveLabel, status;
        GameApp app;
        Action done, skipped;

        void Awake()
        {
            field.characterLimit = Nickname.Max;
            field.onValidateInput += (text, at, c) => Nickname.Clean(c.ToString()) == "" ? '\0' : c;
            field.onValueChanged.AddListener(_ => status.text = "");
            another.onClick.AddListener(Suggest);
            save.onClick.AddListener(Save);
            close.onClick.AddListener(() => { Hide(); skipped?.Invoke(); });
        }

        /// <param name="onSkip">Al cerrar sin elegir apodo. Si se indica, es la primera partida.</param>
        public void Open(GameApp owner, Action onDone, Action onSkip = null)
        {
            app = owner;
            done = onDone;
            skipped = onSkip;
            title.text = onSkip != null ? "Elige tu apodo" : "Tu apodo";
            saveLabel.text = onSkip != null ? "¡A jugar!" : "Guardar";
            if (app.Ranking.Joined) field.text = Progress.Nickname; else Suggest();
            status.text = "";
            Show();
        }

        void Suggest() => field.text = Nickname.Suggest(UnityEngine.Random.Range(1, int.MaxValue));

        public void Save()
        {
            string name = Nickname.Clean(field.text);
            if (name.Length < Nickname.Min) { status.text = $"Usa al menos {Nickname.Min} letras o números"; return; }
            if (!Nickname.Allowed(name)) { status.text = "Prueba con otro apodo"; return; }
            if (name != Progress.Nickname) app.Ranking.Join(name);
            Hide();
            done?.Invoke();
        }
    }
}
