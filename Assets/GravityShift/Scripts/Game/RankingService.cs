using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    public sealed class RankingEntry
    {
        public int Rank, Ms;
        public string Name;
        public bool Mine;
    }

    public sealed class RankingTable
    {
        public readonly List<RankingEntry> Rows = new List<RankingEntry>();
        public int Total;
        /// <summary>Fila del jugador, aunque esté fuera de las mostradas; null si no ha puntuado.</summary>
        public RankingEntry Me;
    }

    /// <summary>
    /// Conexión con el servicio de clasificaciones. El juego solo conoce esta clase, así que se puede
    /// cambiar de proveedor sin tocar las pantallas. Los métodos lanzan una excepción si no hay conexión.
    /// </summary>
    public abstract class RankingService : MonoBehaviour
    {
        public abstract bool Available { get; }
        public abstract Task Connect();
        public abstract Task Rename(string nickname);
        public abstract Task<Standing> Submit(string board, int ms, int day, bool brief);
        public abstract Task<RankingTable> Read(string board, int rows);
        /// <summary>Aviso del servicio que el jugador aún no ha visto, o null.</summary>
        public abstract string TakeNotice();
    }
}
