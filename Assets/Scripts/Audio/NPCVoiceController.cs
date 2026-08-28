using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(AudioSource))]
public class NPCVoiceController : MonoBehaviour
{
    [Header("Выход")]
    public AudioMixerGroup voiceOutputGroup;

    [Header("Фоновые звуки")]
    public AudioClip[] idleSounds;
    public float minTimeBetweenSounds = 5f;
    public float maxTimeBetweenSounds = 15f;

    [Header("Громкость")]
    [Range(0f, 1f)] public float baseVolume = 1.0f;
    [Range(0f, 1f)] public float idleVolumeMultiplier = 0.5f;

    [Header("Дистанция слышимости")]
    public float minHearingDistance = 2f;
    public float maxHearingDistance = 15f;

    private AudioSource _audioSource;
    private float _timer;
    private Transform _playerTransform;
    private NPCDialogue _dialogueComponent;
    private bool _isSpeakingDialogue = false;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _dialogueComponent = GetComponent<NPCDialogue>();

        _audioSource.spatialBlend = 0f;
        _audioSource.rolloffMode = AudioRolloffMode.Custom;

        if (voiceOutputGroup != null)
        {
            _audioSource.outputAudioMixerGroup = voiceOutputGroup;
        }
    }

    void Start()
    {
        _timer = Random.Range(minTimeBetweenSounds, maxTimeBetweenSounds);
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) _playerTransform = playerObj.transform;
    }

    void Update()
    {
        UpdateVolumeBasedOnDistance();

        // ИСПРАВЛЕНО: Обращаемся к IsDialogueActive (с большой буквы)
        if (_dialogueComponent != null && _dialogueComponent.IsDialogueActive) return;

        if (idleSounds == null || idleSounds.Length == 0) return;

        _timer -= Time.deltaTime;
        if (_timer <= 0)
        {
            if (GetDistanceToPlayer() < maxHearingDistance)
            {
                PlayRandomIdleSound();
            }
            _timer = Random.Range(minTimeBetweenSounds, maxTimeBetweenSounds);
        }
    }

    private void UpdateVolumeBasedOnDistance()
    {
        if (_playerTransform == null) return;

        float distance = Vector2.Distance(transform.position, _playerTransform.position);
        float volumeFactor = Mathf.InverseLerp(maxHearingDistance, minHearingDistance, distance);
        float currentTypeMultiplier = _isSpeakingDialogue ? 1f : idleVolumeMultiplier;

        _audioSource.volume = baseVolume * volumeFactor * currentTypeMultiplier;
    }

    private float GetDistanceToPlayer()
    {
        if (_playerTransform == null) return float.MaxValue;
        return Vector2.Distance(transform.position, _playerTransform.position);
    }

    private void PlayRandomIdleSound()
    {
        if (_audioSource.isPlaying) return;

        _isSpeakingDialogue = false;
        AudioClip clip = idleSounds[Random.Range(0, idleSounds.Length)];
        _audioSource.clip = clip;
        _audioSource.Play();
    }

    public void PlayDialogueLine(AudioClip clip)
    {
        if (clip == null)
        {
            _audioSource.Stop();
            return;
        }

        _isSpeakingDialogue = true;
        _audioSource.Stop();
        _audioSource.clip = clip;
        _audioSource.Play();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, minHearingDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, maxHearingDistance);
    }
}