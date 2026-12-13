using System.Collections.Generic;
using UnityEngine;

namespace SugarRushGirl
{
    public class AudioManager : MonoBehaviour
    {
        const string ClipsFolder = "Audio";
        const float MusicVolume = 0.45f;
        const float SfxVolume = 0.8f;
        const float DefaultPitchVariation = 0.06f;

        static AudioManager instance;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject(nameof(AudioManager));
                    instance = go.AddComponent<AudioManager>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource musicSource;
        AudioSource sfxSource;
        string currentMusic;
        bool muted;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;

            foreach (var clip in Resources.LoadAll<AudioClip>(ClipsFolder))
                clips[clip.name] = clip;

            musicSource = CreateSource(MusicVolume, true);
            sfxSource = CreateSource(SfxVolume, false);
        }

        AudioSource CreateSource(float volume, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.volume = volume;
            source.loop = loop;
            source.playOnAwake = false;
            return source;
        }

        public void Play(string clipName, float pitchVariation = DefaultPitchVariation)
        {
            if (!TryGetClip(clipName, out var clip)) return;
            sfxSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            sfxSource.PlayOneShot(clip);
        }

        public void PlayMusic(string clipName)
        {
            if (currentMusic == clipName && musicSource.isPlaying) return;
            if (!TryGetClip(clipName, out var clip)) return;
            musicSource.clip = clip;
            musicSource.Play();
            currentMusic = clipName;
        }

        public void StopMusic()
        {
            musicSource.Stop();
            currentMusic = null;
        }

        bool TryGetClip(string clipName, out AudioClip clip)
        {
            if (clips.TryGetValue(clipName, out clip)) return true;
            Debug.LogWarning($"Audio clip not found: {clipName}");
            return false;
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.M)) return;
            muted = !muted;
            AudioListener.volume = muted ? 0f : 1f;
        }
    }
}
