using System;
using UnityEngine;
using GravityShift.Core;

namespace GravityShift
{
    /// <summary>
    /// Habilidad principal del robot. Conecta FlipGravity() a un botón de la interfaz o a una
    /// acción de entrada. Cada cambio gasta una carga, salvo durante el vórtice.
    /// </summary>
    public sealed class GravityController : MonoBehaviour
    {
        [SerializeField] GameSettings settings;

        float nextFlip;
        GravityZone zone;

        /// <summary>-1 hacia el suelo, +1 hacia el techo (sin contar las zonas).</summary>
        public int Sign { get; private set; } = -1;
        public int Energy { get; private set; }
        public int FlipsUsed { get; private set; }
        public bool FreeFlips { get; set; }
        public bool Active { get; set; }
        public GravityZone Zone => zone;

        /// <summary>Sentido real de caída, contando las zonas inversas.</summary>
        public int EffectiveSign => zone != null && zone.Kind == ZoneKind.Inverse ? -Sign : Sign;

        public float Multiplier =>
            zone == null ? 1 :
            zone.Kind == ZoneKind.Low ? settings.lowGravity :
            zone.Kind == ZoneKind.High ? settings.highGravity : 1;

        public event Action Flipped;
        public event Action EnergyChanged;
        /// <summary>true si faltó energía, false si una zona bloqueó el cambio.</summary>
        public event Action<bool> Denied;

        public void ResetTo(int energy, int sign)
        {
            Energy = energy;
            Sign = sign;
            FlipsUsed = 0;
            FreeFlips = false;
            nextFlip = 0;
            zone = null;
            EnergyChanged?.Invoke();
        }

        /// <summary>Invierte la gravedad del robot.</summary>
        public void FlipGravity()
        {
            if (!Active || Time.time < nextFlip) return;
            if (zone != null && zone.Kind == ZoneKind.Locked) { Denied?.Invoke(false); return; }
            if (!FreeFlips)
            {
                if (Energy <= 0) { Denied?.Invoke(true); return; }
                Energy--;
                FlipsUsed++;
            }
            nextFlip = Time.time + settings.flipCooldown;
            Sign = -Sign;
            Flipped?.Invoke();
            EnergyChanged?.Invoke();
        }

        public void AddEnergy(int amount)
        {
            Energy += amount;
            EnergyChanged?.Invoke();
        }

        internal void SetZone(GravityZone value) => zone = value;
    }
}
