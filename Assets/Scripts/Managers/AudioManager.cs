using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Toca a trilha sonora e os efeitos sonoros. Os clipes ficam em Assets/Resources/Audio
/// e são carregados pelo nome (ex.: Play("jump")). Tecla M liga/desliga o som.
/// </summary>
public class AudioManager : MonoBehaviour
{
    static AudioManager instance;
    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("AudioManager");
                instance = go.AddComponent<AudioManager>();
                DontDestroyOnLoad(go);
                instance.Init();
            }
            return instance;
        }
    }

    public float musicVolume = 0.45f;
    public float sfxVolume = 0.8f;

    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    AudioSource musicSource, sfxSource;
    string currentMusic;
    bool muted;

    void Init()
    {
        foreach (var clip in Resources.LoadAll<AudioClip>("Audio"))
            clips[clip.name] = clip;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.playOnAwake = false;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.volume = sfxVolume;
        sfxSource.playOnAwake = false;
    }

    /// <summary>Toca um efeito sonoro com uma pequena variação de tom para não cansar o ouvido.</summary>
    public void Play(string clipName, float pitchVariation = 0.06f)
    {
        if (!clips.TryGetValue(clipName, out var clip)) { Debug.LogWarning("Som não encontrado: " + clipName); return; }
        sfxSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        sfxSource.PlayOneShot(clip);
    }

    public void PlayMusic(string clipName)
    {
        if (currentMusic == clipName && musicSource.isPlaying) return;
        if (!clips.TryGetValue(clipName, out var clip)) { Debug.LogWarning("Música não encontrada: " + clipName); return; }
        musicSource.clip = clip;
        musicSource.Play();
        currentMusic = clipName;
    }

    public void StopMusic()
    {
        musicSource.Stop();
        currentMusic = null;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            muted = !muted;
            AudioListener.volume = muted ? 0f : 1f;
        }
    }
}
