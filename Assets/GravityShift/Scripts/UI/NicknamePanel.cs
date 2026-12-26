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
        [SerializeField] TMP_Text saveLabel, status;
        GameApp app;
        Action done;
        bool busy;

        void Awake()
        {
            field.characterLimit = Nickname.Max;
            field.onValidateInput += (text, at, c) => Nickname.Clean(c.ToString()) == "" ? '\0' : c;
            field.onValueChanged.AddListener(_ => status.text = "");
            another.onClick.AddListener(Suggest);
            save.onClick.AddListener(Save);
            close.onClick.AddListener(Hide);
        }

        public void Open(GameApp owner, Action onDone)
        {
            app = owner;
            done = onDone;
            Busy(false);
            if (app.Ranking.Joined) field.text = Progress.Nickname; else Suggest();
            status.text = "";
            Show();
        }

        void Suggest() => field.text = Nickname.Suggest(UnityEngine.Random.Range(1, int.MaxValue));

        void Busy(bool value)
        {
            busy = value;
            save.interactable = another.interactable = field.interactable = !value;
            saveLabel.text = value ? "Guardando…" : "Guardar";
        }

        public async void Save()
        {
            if (busy) return;
            string name = Nickname.Clean(field.text);
            if (name.Length < Nickname.Min) { status.text = $"Usa al menos {Nickname.Min} letras o números"; return; }
            if (!Nickname.Allowed(name)) { status.text = "Prueba con otro apodo"; return; }
            Busy(true);
            try
            {
                if (name != Progress.Nickname) await app.Ranking.Join(name);
                if (this == null) return;
                Busy(false);
                if (!Visible) return;
                Hide();
                done?.Invoke();
            }
            catch (Exception e)
            {
                Debug.Log("Ranking: " + e.Message);
                if (this == null) return;
                Busy(false);
                status.text = "No hay conexión. Inténtalo otra vez";
            }
        }
    }
}
