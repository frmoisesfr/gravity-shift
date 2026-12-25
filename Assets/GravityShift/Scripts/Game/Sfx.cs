using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace GravityShift
{
    public enum Sound { FlipUp, FlipDown, Land, Step, Crystal, Cell, Unlock, Death, Win, Lose, Star, Click, Denied, Tick, Whoosh, Vortex }

    /// <summary>Efectos y música. Los clips siguen el orden de <see cref="Sound"/>.</summary>
    [AutoStaticsCleanup]
    public sealed partial class Sfx : MonoBehaviour
    {
        public static Sfx Instance { get; private set; }

        [SerializeField] AudioClip[] clips;
        [SerializeField] AudioSource effects;
        [SerializeField] AudioSource music;
        [SerializeField, Range(0, 1)] float musicVolume = 0.45f;

        float duck = 1, pitch = 1;

        void Awake() => Instance = this;

        public static void Play(Sound sound, float pitch = 1, float volume = 1)
        {
            if (Instance == null || !Progress.Sound) return;
            Instance.effects.pitch = pitch;
            Instance.effects.PlayOneShot(Instance.clips[(int)sound], volume);
        }

        public static void PlayMusic(AudioClip clip)
        {
            if (Instance == null || clip == null || Instance.music.clip == clip) return;
            Instance.duck = 0;
            Instance.music.clip = clip;
            if (Progress.Music) Instance.music.Play();
        }

        public static void SetMusicPitch(float value) { if (Instance != null) Instance.pitch = value; }

        void Update()
        {
            duck = Mathf.MoveTowards(duck, 1, Time.unscaledDeltaTime);
            music.pitch = Mathf.MoveTowards(music.pitch, pitch, Time.unscaledDeltaTime * 0.6f);
            float volume = Progress.Music ? musicVolume * duck : 0;
            music.volume = volume;
            if (Progress.Music && !music.isPlaying && music.clip != null) music.Play();
            else if (!Progress.Music && music.isPlaying) music.Pause();
        }
    }
}
