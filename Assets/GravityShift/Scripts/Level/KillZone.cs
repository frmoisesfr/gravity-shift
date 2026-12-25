using UnityEngine;

namespace GravityShift
{
    /// <summary>Trigger letal. Se puede añadir a cualquier colisionador de la capa Trigger.</summary>
    public sealed class KillZone : MonoBehaviour, ITouchable
    {
        public void OnTouch(Robot robot) => robot.Kill();
    }
}
