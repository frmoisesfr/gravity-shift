using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace GravityShift
{
    public enum VfxKind { FlipUp, FlipDown, Land, Crystal, Cell, Vortex, Death, Spawn, DoorOpen, Win }

    /// <summary>Reproduce efectos de partículas reutilizando instancias. Orden de prefabs: <see cref="VfxKind"/>.</summary>
    [AutoStaticsCleanup]
    public sealed partial class Vfx : MonoBehaviour
    {
        static Vfx instance;
        [SerializeField] ParticleSystem[] prefabs;
        readonly Dictionary<VfxKind, List<ParticleSystem>> pool = new Dictionary<VfxKind, List<ParticleSystem>>();

        void Awake() => instance = this;

        public static void Play(VfxKind kind, Vector2 position, float angle = 0)
        {
            if (instance != null) instance.PlayInternal(kind, position, angle);
        }

        void PlayInternal(VfxKind kind, Vector2 position, float angle)
        {
            if (!pool.TryGetValue(kind, out List<ParticleSystem> list)) pool[kind] = list = new List<ParticleSystem>();
            ParticleSystem ps = null;
            foreach (ParticleSystem p in list) if (!p.IsAlive(true)) { ps = p; break; }
            if (ps == null)
            {
                ps = Instantiate(prefabs[(int)kind], transform);
                list.Add(ps);
            }
            ps.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
            ps.Play(true);
        }
    }
}
