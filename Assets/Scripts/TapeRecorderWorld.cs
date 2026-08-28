using UnityEngine;
using System.Collections;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(SpriteRenderer))]
public class TapeRecorderWorld : MonoBehaviour
{
    [Header("Данные")]
    public ItemData tapeRecorderData;

    [Header("Звуковые эффекты")]
    public AudioClip insertSound;
    public AudioClip ejectSound;
    public AudioClip playSound;
    public AudioClip stopSound;

    [Header("3D Звук")]
    public float minDistance = 1f;
    public float maxDistance = 15f;

    private AudioSource _musicSource;
    private AudioSource _sfxSource;
    private SpriteRenderer _sr;
    private bool _playerInRange;
    private Player _player;

    // Флаг — поставлен ли на паузу извне (из PauseMenu)
    private bool _pausedBySystem = false;

    // ──────────────────────────────────────────────

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();

        _musicSource = GetComponent<AudioSource>();
        _sfxSource = gameObject.AddComponent<AudioSource>();

        ConfigureAudioSource(_musicSource);
        ConfigureAudioSource(_sfxSource);

        _musicSource.loop = true;
        _sfxSource.loop = false;
    }

    private void ConfigureAudioSource(AudioSource source)
    {
        source.spatialBlend = 1f;
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.playOnAwake = false;
    }

    private void Start()
    {
        UpdateVisual();

        if (tapeRecorderData != null && tapeRecorderData.isPlaying)
            PlayMusic();
    }

    private void Update()
    {
        // Не обрабатываем ввод во время паузы
        if (PauseMenu.IsGamePaused) return;

        // Если была системная пауза — возобновляем
        if (_pausedBySystem)
        {
            ResumeMusic();
            _pausedBySystem = false;
        }

        if (!_playerInRange || _player == null) return;

        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.fKey.wasPressedThisFrame)
            TogglePlayback();

        if (keyboard.spaceKey.wasPressedThisFrame)
            HandleCassetteInteraction();
    }

    // ──────────────────────────────────────────────
    // ПАУЗА СИСТЕМНАЯ (вызывается из PauseMenu)
    // ──────────────────────────────────────────────

    // Вызвать когда игра ставится на паузу
    public void SystemPause()
    {
        if (tapeRecorderData == null || !tapeRecorderData.isPlaying) return;
        if (_musicSource == null || !_musicSource.isPlaying) return;

        _musicSource.Pause();
        _pausedBySystem = true;
    }

    // Вызвать когда игра снимается с паузы
    public void SystemResume()
    {
        if (!_pausedBySystem) return;
        ResumeMusic();
        _pausedBySystem = false;
    }

    private void ResumeMusic()
    {
        if (tapeRecorderData == null || !tapeRecorderData.isPlaying) return;
        if (_musicSource == null) return;

        _musicSource.UnPause();
    }

    // ──────────────────────────────────────────────
    // ВЗАИМОДЕЙСТВИЕ С КАССЕТОЙ
    // ──────────────────────────────────────────────

    private void HandleCassetteInteraction()
    {
        if (tapeRecorderData == null) return;

        if (tapeRecorderData.insertedCassette != null)
            EjectCassette();
        else
            InsertCassette();
    }

    private void InsertCassette()
    {
        ItemData currentItem = _player.GetCurrentSelectedItem();

        if (currentItem == null || !currentItem.isCassette)
        {
            Debug.Log("В руке нет кассеты!");
            return;
        }

        tapeRecorderData.insertedCassette = currentItem;

        for (int i = 0; i < _player.InventorySize; i++)
        {
            if (_player.GetInventorySlot(i) == currentItem)
            {
                _player.RemoveItemFromInventory(i);
                break;
            }
        }

        PlaySFX(insertSound);
        UpdateVisual();

        Debug.Log($"Вставлена кассета: {currentItem.displayName}");
    }

    private void EjectCassette()
    {
        if (!_player.HasFreeSlot())
        {
            Debug.Log("Инвентарь полон!");
            return;
        }

        if (tapeRecorderData.isPlaying)
            StopMusic();

        ItemData cassette = tapeRecorderData.insertedCassette;
        tapeRecorderData.insertedCassette = null;

        _player.AddItemToInventory(cassette);

        PlaySFX(ejectSound);
        UpdateVisual();

        Debug.Log($"Извлечена кассета: {cassette.displayName}");
    }

    // ──────────────────────────────────────────────
    // ВОСПРОИЗВЕДЕНИЕ
    // ──────────────────────────────────────────────

    private void TogglePlayback()
    {
        if (tapeRecorderData == null || tapeRecorderData.insertedCassette == null)
        {
            Debug.Log("Нет кассеты в магнитофоне!");
            return;
        }

        if (tapeRecorderData.isPlaying)
            StopMusic();
        else
            PlayMusic();
    }

    private void PlayMusic()
    {
        if (tapeRecorderData?.insertedCassette?.cassetteTape == null) return;

        _musicSource.clip = tapeRecorderData.insertedCassette.cassetteTape;
        _musicSource.Play();
        tapeRecorderData.isPlaying = true;
        _pausedBySystem = false;

        PlaySFX(playSound);
        UpdateVisual();

        Debug.Log("Музыка запущена");
    }

    private void StopMusic()
    {
        _musicSource.Stop();
        tapeRecorderData.isPlaying = false;
        _pausedBySystem = false;

        PlaySFX(stopSound);
        UpdateVisual();

        Debug.Log("Музыка остановлена");
    }

    // ──────────────────────────────────────────────
    // ВИЗУАЛ
    // ──────────────────────────────────────────────

    private void UpdateVisual()
    {
        if (_sr == null || tapeRecorderData == null) return;

        if (tapeRecorderData.isPlaying && tapeRecorderData.playingSprite != null)
            _sr.sprite = tapeRecorderData.playingSprite;
        else if (tapeRecorderData.insertedCassette != null &&
                 tapeRecorderData.withCassetteSprite != null)
            _sr.sprite = tapeRecorderData.withCassetteSprite;
        else if (tapeRecorderData.emptySprite != null)
            _sr.sprite = tapeRecorderData.emptySprite;
    }

    // ──────────────────────────────────────────────
    // УТИЛИТЫ
    // ──────────────────────────────────────────────

    private void PlaySFX(AudioClip clip)
    {
        if (clip != null && _sfxSource != null)
            _sfxSource.PlayOneShot(clip);
    }

    public void OnPickedUp()
    {
        // Логика переходит в Player
    }

    public float GetPlaybackTime()
    {
        if (_musicSource != null && _musicSource.isPlaying)
            return _musicSource.time;
        return 0f;
    }

    public void FadeOutAndStop(float duration = 0.5f)
    {
        if (_musicSource != null && _musicSource.isPlaying)
            StartCoroutine(FadeOutCoroutine(duration));
    }

    private IEnumerator FadeOutCoroutine(float duration)
    {
        float startVolume = _musicSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        _musicSource.Stop();
        _musicSource.volume = startVolume;
    }

    // ──────────────────────────────────────────────
    // ТРИГГЕРЫ
    // ──────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = true;
            _player = other.GetComponent<Player>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = false;
            _player = null;
        }
    }
}