using UnityEngine;

namespace GravityShift
{
    /// <summary>Lugar de salida del robot. El origen es el centro de su celda.</summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.position, new Vector3(0.8f, 0.9f, 0));
        }
    }
}
