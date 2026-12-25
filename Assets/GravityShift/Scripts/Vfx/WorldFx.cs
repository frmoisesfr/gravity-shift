using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GravityShift
{
    /// <summary>
    /// Efectos que afectan a todo el mundo: onda al cambiar la gravedad, vórtice, destellos de
    /// posproceso y cámara lenta. Escribe las variables globales de los shaders.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class WorldFx : MonoBehaviour
    {
        static WorldFx instance;
        static readonly int WaveId = Shader.PropertyToID("_GravityWave"), SignId = Shader.PropertyToID("_GravitySign"),
            VortexId = Shader.PropertyToID("_VortexAmount"), RoomId = Shader.PropertyToID("_RoomBounds");

        [SerializeField] Volume volume;
        [SerializeField] LevelCamera cam;

        ChromaticAberration chroma;
        LensDistortion lens;
        Bloom bloom;
        Vector2 waveOrigin;
        float waveAge = 9, punch, sign = -1, vortex, vortexTarget, slowUntil, slowScale = 1;

        /// <summary>Intensidad actual del vórtice, de 0 a 1.</summary>
        public static float Vortex => instance != null ? instance.vortex : 0;
        public static bool Paused { get; set; }
        /// <summary>Velocidad general del juego. Las pruebas la suben para ir más deprisa.</summary>
        public static float Speed { get; set; } = 1;

        void Awake()
        {
            instance = this;
            Paused = false;
            // Copia propia del perfil para no modificar el recurso del proyecto.
            volume.profile.TryGet(out chroma);
            volume.profile.TryGet(out lens);
            volume.profile.TryGet(out bloom);
            SetRoom(2, 9);
        }

        public static void SetRoom(float floor, float ceiling) => Shader.SetGlobalVector(RoomId, new Vector4(floor, ceiling, 0, 0));

        public static void Wave(Vector2 origin)
        {
            if (instance == null) return;
            instance.waveOrigin = origin;
            instance.waveAge = 0;
            Punch(0.6f);
        }

        /// <summary>Golpe visual: aberración, lente y sacudida de cámara.</summary>
        public static void Punch(float amount)
        {
            if (instance == null) return;
            instance.punch = Mathf.Max(instance.punch, amount);
            if (instance.cam != null) instance.cam.Shake(amount * 0.22f);
        }

        public static void Slow(float seconds, float scale)
        {
            if (instance == null) return;
            instance.slowUntil = Time.unscaledTime + seconds;
            instance.slowScale = scale;
        }

        public static void SetGravity(float value) { if (instance != null) instance.sign = value; }
        public static void SetVortex(bool on) { if (instance != null) instance.vortexTarget = on ? 1 : 0; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Time.timeScale = Paused ? 0 : Time.unscaledTime < slowUntil ? slowScale : Speed;

            waveAge += Time.deltaTime;
            float strength = Mathf.Clamp01(1 - waveAge / 0.9f);
            Shader.SetGlobalVector(WaveId, new Vector4(waveOrigin.x, waveOrigin.y, waveAge * 17, strength * strength * 0.75f));
            Shader.SetGlobalFloat(SignId, sign);
            vortex = Mathf.MoveTowards(vortex, vortexTarget, dt * 1.6f);
            Shader.SetGlobalFloat(VortexId, vortex);

            punch = Mathf.MoveTowards(punch, 0, dt * 1.8f);
            bool fx = Progress.Effects;
            volume.enabled = fx;
            if (!fx) return;
            if (chroma != null) chroma.intensity.value = punch * 0.7f + vortex * 0.12f;
            if (lens != null) lens.intensity.value = -punch * 0.22f + vortex * 0.1f * Mathf.Sin(Time.time * 2.3f);
            if (bloom != null) bloom.intensity.value = 0.55f + punch * 0.6f;
        }

        void OnDisable() { Time.timeScale = 1; Shader.SetGlobalFloat(VortexId, 0); }
    }
}
