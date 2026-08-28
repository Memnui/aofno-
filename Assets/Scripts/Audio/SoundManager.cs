using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance;

    [Header("Настройки")]
    public AudioMixerGroup sfxGroup;
    public int poolSize = 15;

    private List<AudioSource> _audioSourcePool;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // Отвязываем от родителя перед DontDestroyOnLoad
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            InitializePool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializePool()
    {
        _audioSourcePool = new List<AudioSource>();
        for (int i = 0; i < poolSize; i++)
        {
            GameObject obj = new GameObject($"SFX_Source_{i}");
            obj.transform.SetParent(transform);

            AudioSource source = obj.AddComponent<AudioSource>();
            if (sfxGroup != null) source.outputAudioMixerGroup = sfxGroup;
            source.playOnAwake = false;
            _audioSourcePool.Add(source);
        }
    }

    public void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource source = GetFreeSource();
        source.transform.position = transform.position;
        source.spatialBlend = 0f;
        source.pitch = 1f;
        source.PlayOneShot(clip, volume);
    }

    public void PlaySoundAt(AudioClip clip, Vector3 position, float volume = 1f, float maxDistance = 15f)
    {
        if (clip == null) return;
        AudioSource source = GetFreeSource();
        source.transform.position = position;

        source.spatialBlend = 1f;
        source.minDistance = 1f;
        source.maxDistance = maxDistance;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.pitch = Random.Range(0.95f, 1.05f);

        source.PlayOneShot(clip, volume);
    }

    private AudioSource GetFreeSource()
    {
        foreach (var source in _audioSourcePool)
        {
            if (!source.isPlaying) return source;
        }
        return _audioSourcePool[0];
    }
}