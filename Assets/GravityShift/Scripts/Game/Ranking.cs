using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>
    /// Ranking mundial. Envía las marcas de quien ha elegido apodo y guarda las que no se pudieron
    /// enviar para la próxima conexión.
    /// </summary>
    public sealed class Ranking : MonoBehaviour
    {
        [SerializeField] RankingService service;
        [SerializeField, Tooltip("Filas que se muestran en cada tabla")] int rows = 50;
        bool flushing;

        public RankingService Service { get => service; set => service = value; }
        public bool Available => service != null && service.Available;
        public bool Joined => Progress.Nickname != "";

        /// <summary>El servicio tiene un aviso para el jugador.</summary>
        public event Action<string> Notice;

        /// <summary>
        /// Guarda el apodo en el dispositivo al momento y lo registra con las marcas que ya hubiera.
        /// Si no hay conexión, se registra solo más adelante.
        /// </summary>
        public void Join(string nickname)
        {
            Progress.Nickname = nickname;
            Progress.NameWaiting = true;
            Flush();
        }

        /// <summary>Envía lo que quedó pendiente de otra visita.</summary>
        public void Sync()
        {
            if (Available && Joined && (Progress.NameWaiting || Progress.Unsent().Count > 0)) Flush();
        }

        public async Task<RankingTable> Read(string board)
        {
            // La marca propia va primero para que la tabla ya la incluya.
            if (Joined && Progress.Unsent().Contains(board))
                try { await Push(board, true); }
                catch (Exception e) { Debug.Log("Ranking: marca por enviar. " + e.Message); }
            RankingTable table = await Call(service.Read(board, rows));
            Flush();
            return table;
        }

        /// <summary>Envía la mejor marca de un nivel o del reto de hoy.</summary>
        public async Task<Standing> Send(string board)
        {
            Standing standing = await Push(board, false);
            Flush();
            return standing;
        }

        async Task<Standing> Push(string board, bool brief)
        {
            await SendName();
            int ms = Progress.BestMs(board), day = board == RunRules.DailyBoard ? Progress.DailyDay : 0;
            Standing standing = await Call(service.Submit(board, ms, day, brief));
            Progress.MarkSent(board, ms);
            return standing;
        }

        Task naming;

        // Un fallo con el apodo no impide guardar la marca: se vuelve a intentar en el siguiente envío.
        async Task SendName()
        {
            if (!Progress.NameWaiting) return;
            string name = Progress.Nickname;
            Task attempt = naming ??= Call(service.Rename(name));
            try
            {
                await attempt;
                if (Progress.Nickname == name) Progress.NameWaiting = false;
            }
            catch (Exception e) { Debug.Log("Ranking: apodo por registrar. " + e.Message); }
            finally { if (naming == attempt) naming = null; }
        }

        async Task<T> Call<T>(Task<T> work) { await Call((Task)work); return work.Result; }

        async Task Call(Task work)
        {
            try { await work; }
            finally
            {
                string text = service.TakeNotice();
                if (!string.IsNullOrEmpty(text)) Notice?.Invoke(text);
            }
        }

        async void Flush()
        {
            if (flushing || !Joined) return;
            flushing = true;
            try
            {
                await SendName();
                foreach (string board in Progress.Unsent())
                {
                    await Push(board, true);
                    if (this == null) return;
                }
            }
            catch (Exception e) { Debug.Log("Ranking: quedan marcas por enviar. " + e.Message); }
            finally { flushing = false; }
        }

        // ---------- Textos ----------

        /// <summary>1:05,32</summary>
        public static string Clock(int ms)
        {
            int cents = ms / 10;
            return $"{cents / 6000}:{cents / 100 % 60:00},{cents % 100:00}";
        }

        /// <summary>0,42 s</summary>
        public static string Gap(int ms) => (Mathf.Max(10, ms) / 1000f).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',') + " s";

        public static string Describe(Standing s)
        {
            if (s.Rank <= 1 || string.IsNullOrEmpty(s.AheadName)) return "¡La marca a batir es la tuya!";
            string name = Nickname.Display(s.AheadName);
            return s.AheadMs >= s.BestMs ? $"Empatas con {name}" : $"Te faltan {Gap(s.BestMs - s.AheadMs)} para superar a {name}";
        }
    }
}
