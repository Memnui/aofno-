using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(AudioSource))]
public class GameBackgroundAudio : MonoBehaviour
{
    [Header("Настройки")]
    public AudioClip backgroundMusic;
    [Tooltip("Зациклить музыку?")]
    public bool loop = true;

    [Header("Микшер")]
    [Tooltip("Перетащи сюда группу Music из AudioMixer")]
    public AudioMixerGroup musicOutputGroup;

    private AudioSource _audioSource;

    void Start()
    {
        _audioSource = GetComponent<AudioSource>();

        // Назначаем группу микшера (Music)
        if (musicOutputGroup != null)
        {
            _audioSource.outputAudioMixerGroup = musicOutputGroup;
        }

        if (backgroundMusic != null)
        {
            _audioSource.clip = backgroundMusic;
            _audioSource.loop = loop;
            _audioSource.Play();
        }
    }

    // Метод для смены музыки из других скриптов
    public void ChangeMusic(AudioClip newClip)
    {
        if (_audioSource.clip == newClip) return;

        _audioSource.Stop();
        _audioSource.clip = newClip;
        _audioSource.Play();
    }
}