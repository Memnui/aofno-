using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Mixer")]
    public AudioMixer mainMixer;

    public const string MUSIC_KEY = "MusicVolume";
    public const string SFX_KEY = "SFXVolume";
    public const string VOICE_KEY = "VoiceVolume";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // Отвязываем от родителя перед DontDestroyOnLoad
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        LoadVolume();
    }

    public void SetMusicVolume(float value)
    {
        if (mainMixer != null)
            mainMixer.SetFloat("MusicVol", Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20);
        PlayerPrefs.SetFloat(MUSIC_KEY, value);
    }

    public void SetSFXVolume(float value)
    {
        if (mainMixer != null)
            mainMixer.SetFloat("SFXVol", Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20);
        PlayerPrefs.SetFloat(SFX_KEY, value);
    }

    public void SetVoiceVolume(float value)
    {
        if (mainMixer != null)
            mainMixer.SetFloat("VoiceVol", Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20);
        PlayerPrefs.SetFloat(VOICE_KEY, value);
    }

    private void LoadVolume()
    {
        float music = PlayerPrefs.GetFloat(MUSIC_KEY, 0.75f);
        float sfx = PlayerPrefs.GetFloat(SFX_KEY, 0.75f);
        float voice = PlayerPrefs.GetFloat(VOICE_KEY, 0.75f);

        SetMusicVolume(music);
        SetSFXVolume(sfx);
        SetVoiceVolume(voice);
    }

    public float GetVolume(string key)
    {
        return PlayerPrefs.GetFloat(key, 0.75f);
    }
}