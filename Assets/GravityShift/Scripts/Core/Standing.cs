using System;

namespace GravityShift.Core
{
    /// <summary>Evita que la compilación para web elimine tipos que solo se usan al leer datos.</summary>
    [AttributeUsage(AttributeTargets.All)]
    public sealed class PreserveAttribute : Attribute { }

    /// <summary>Puesto de un jugador en una tabla después de enviar una marca. Tiempos en milisegundos.</summary>
    [Preserve]
    public sealed class Standing
    {
        /// <summary>false si el servidor no aceptó la marca.</summary>
        [Preserve] public bool Accepted { get; set; }
        /// <summary>Puesto, empezando en 1.</summary>
        [Preserve] public int Rank { get; set; }
        [Preserve] public int Total { get; set; }
        /// <summary>Mejor marca del jugador, que puede ser anterior.</summary>
        [Preserve] public int BestMs { get; set; }
        /// <summary>Quien va justo delante; vacío en el primer puesto.</summary>
        [Preserve] public string AheadName { get; set; } = "";
        [Preserve] public int AheadMs { get; set; }
        [Preserve] public Standing() { }
    }
}
