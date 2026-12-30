using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Pooled sound effects, looping music, volume and mute.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [Serializable] public sealed class Entry { public SoundId id; public AudioClip[] clips; [Range(0f, 1f)] public float volume = 1f; [Range(0f, 0.3f)] public float pitchJitter = 0.04f; }
        [SerializeField] private Entry[] entries;
        [SerializeField] private AudioClip menuMusic;
        private readonly AudioSource[] voices = new AudioSource[12]; private Entry[] lookup; private AudioSource music; private int next; private float sfx = 1f, musicVolume = 0.7f, duck = 1f; private AudioClip queued; private float fade = 1f;

        private void Awake()
        {
            for (int i = 0; i < voices.Length; i++) { voices[i] = gameObject.AddComponent<AudioSource>(); voices[i].playOnAwake = false; }
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = false; music.priority = 0;
            lookup = new Entry[Enum.GetValues(typeof(SoundId)).Length];
            if (entries != null) foreach (var e in entries) lookup[(int)e.id] = e;
        }
        /// <summary>Applies the player's audio settings.</summary>
        public void Apply(float musicLevel, float sfxLevel, bool muted) { sfx = muted ? 0f : sfxLevel; musicVolume = muted ? 0f : musicLevel; Volume(); }
        private void Volume() => music.volume = musicVolume * duck * fade * 0.55f;
        public void Play(SoundId id, float pitch = 1f)
        {
            var e = lookup[(int)id]; if (e == null || e.clips == null || e.clips.Length == 0 || sfx <= 0f) return;
            var v = voices[next]; next = (next + 1) % voices.Length;
            v.pitch = pitch + UnityEngine.Random.Range(-e.pitchJitter, e.pitchJitter); v.volume = e.volume * sfx; v.clip = e.clips[UnityEngine.Random.Range(0, e.clips.Length)]; v.Play();
        }
        /// <summary>Fades to a world's music, or to the menu music when null.</summary>
        public void PlayMusic(AudioClip clip)
        {
            queued = clip != null ? clip : menuMusic; if (music.clip == null || !music.isPlaying) { music.clip = queued; fade = 1f; Volume(); music.Play(); }
        }
        private void Update()
        {
            if (queued == null) return; bool swap = music.clip != queued; if (!swap && fade >= 1f) return;
            fade = Mathf.MoveTowards(fade, swap ? 0f : 1f, Time.unscaledDeltaTime * 1.6f); if (swap && fade <= 0f) { music.clip = queued; music.Play(); } Volume();
        }
        /// <summary>Lowers the music while paused or crashed.</summary>
        public void Duck(bool on) { duck = on ? 0.35f : 1f; Volume(); }
    }
}
