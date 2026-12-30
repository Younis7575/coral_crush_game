using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Pooled sound effects, looping music, volume and mute.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [Serializable] public sealed class Entry { public SoundId id; public AudioClip[] clips; [Range(0f, 1f)] public float volume = 1f; [Range(0f, 0.3f)] public float pitchJitter = 0.04f; }
        [SerializeField] private Entry[] entries;
        [SerializeField] private AudioClip menuMusic, runMusic;
        private readonly AudioSource[] voices = new AudioSource[12]; private Entry[] lookup; private AudioSource music; private int next; private float sfx = 1f, musicVolume = 0.7f, duck = 1f;

        private void Awake()
        {
            for (int i = 0; i < voices.Length; i++) { voices[i] = gameObject.AddComponent<AudioSource>(); voices[i].playOnAwake = false; }
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = false; music.priority = 0;
            lookup = new Entry[Enum.GetValues(typeof(SoundId)).Length];
            if (entries != null) foreach (var e in entries) lookup[(int)e.id] = e;
        }
        /// <summary>Applies the profile's audio settings.</summary>
        public void Apply(SaveData d) { sfx = d.muted ? 0f : d.sfxVolume; musicVolume = d.muted ? 0f : d.musicVolume; music.volume = musicVolume * duck * 0.55f; }
        public void Play(SoundId id, float pitch = 1f)
        {
            var e = lookup[(int)id]; if (e == null || e.clips == null || e.clips.Length == 0 || sfx <= 0f) return;
            var v = voices[next]; next = (next + 1) % voices.Length;
            v.pitch = pitch + UnityEngine.Random.Range(-e.pitchJitter, e.pitchJitter); v.volume = e.volume * sfx; v.clip = e.clips[UnityEngine.Random.Range(0, e.clips.Length)]; v.Play();
        }
        public void PlayMusic(bool inRun)
        {
            var c = inRun ? runMusic : menuMusic; if (c == null || music.clip == c && music.isPlaying) return;
            music.clip = c; music.Play();
        }
        /// <summary>Lowers the music while paused or crashed.</summary>
        public void Duck(bool on) { duck = on ? 0.35f : 1f; music.volume = musicVolume * duck * 0.55f; }
    }
}
