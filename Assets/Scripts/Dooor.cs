using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BuildingDoor : MonoBehaviour
{
    [Header("Телепортация")]
    public Transform destination;       // Точка назначения
    public bool isExit = false;         // true если это дверь ВНУТРИ дома (выход)

    [Header("Спрайты")]
    public Sprite normalSprite;         // Обычная дверь
    public Sprite barricadedSprite;     // Дверь с досками
    public Sprite proppedSprite;        // Дверь подпертая стулом

    [Header("Настройки перехода")]
    public CanvasGroup fadeOverlay;
    public float fadeSpeed = 3f;
    public float stayInDarkTime = 0.2f;

    [Header("Освещение")]
    public float indoorLightIntensity = 0.5f;

    [Header("Логика Досок (Лом)")]
    public bool isBarricaded = false;
    public float breakHoldTime = 1.0f;
    public ItemData boardItemData;
    public GameObject itemPickupPrefab;
    public Transform boardDropPoint; // Где упадет доска

    [Header("Логика Стула")]
    public bool isProppedWithChair = false;
    public ItemData chairItemData;

    [Header("Звуки")]
    public AudioClip doorSound;
    public AudioClip chairSound;
    public AudioClip breakSound;

    private bool _playerInRange;
    private Player _player;
    private AudioSource _audioSource;
    private SpriteRenderer _sr;
    private float _breakTimer;

    void Start()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f;

        _sr = GetComponent<SpriteRenderer>();

        UpdateVisuals();
    }

    void Update()
    {
        if (_player == null || PauseMenu.IsGamePaused) return;

        var keyboard = Keyboard.current;
        if (!_playerInRange)
        {
            _breakTimer = 0;
            return;
        }

        // 1. ЛОГИКА ДОСОК (ЗАЖАТИЕ SPACE С ЛОМОМ)
        if (isBarricaded)
        {
            HandleCrowbar(keyboard.spaceKey.isPressed);
            return;
        }

        // 2. ЛОГИКА СТУЛА (НАЖАТИЕ E)
        if (isProppedWithChair)
        {
            if (keyboard.eKey.wasPressedThisFrame)
            {
                TakeChair();
            }
            return; // Входить нельзя, пока стоит стул
        }

        // 3. ЛОГИКА ВХОДА (НАЖАТИЕ F)
        if (keyboard.fKey.wasPressedThisFrame)
        {
            StartCoroutine(DoorTransitionRoutine());
        }
    }

    private void HandleCrowbar(bool isHolding)
    {
        ItemData heldItem = _player.GetCurrentSelectedItem();
        bool hasCrowbar = heldItem != null && heldItem.isCrowbar;

        if (hasCrowbar && isHolding)
        {
            _breakTimer += Time.deltaTime;
            if (_breakTimer >= breakHoldTime)
            {
                BreakBarricade();
            }
        }
        else
        {
            _breakTimer = 0;
        }
    }

    private void BreakBarricade()
    {
        isBarricaded = false;
        _breakTimer = 0;
        if (breakSound) _audioSource.PlayOneShot(breakSound);

        // Спавним доску
        if (boardItemData != null && itemPickupPrefab != null)
        {
            Vector3 spawnPos = boardDropPoint != null ? boardDropPoint.position : transform.position + Vector3.down * 0.5f;
            GameObject dropped = Instantiate(itemPickupPrefab, spawnPos, Quaternion.identity);
            dropped.GetComponent<ItemPickup>()?.Init(boardItemData);
        }

        UpdateVisuals();
    }

    private void TakeChair()
    {
        if (chairItemData == null) return;

        if (_player.AddItemToInventory(chairItemData))
        {
            isProppedWithChair = false;
            if (chairSound) _audioSource.PlayOneShot(chairSound);
            UpdateVisuals();
            Debug.Log("Стул убран в инвентарь");
        }
        else
        {
            Debug.Log("Инвентарь полон, нельзя убрать стул!");
        }
    }

    private void UpdateVisuals()
    {
        if (_sr == null) return;

        if (isBarricaded) _sr.sprite = barricadedSprite;
        else if (isProppedWithChair) _sr.sprite = proppedSprite;
        else _sr.sprite = normalSprite;
    }

    private IEnumerator DoorTransitionRoutine()
    {
        _player.isMovementLocked = true;

        if (fadeOverlay != null)
        {
            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime * fadeSpeed;
                fadeOverlay.alpha = Mathf.Clamp01(t);
                yield return null;
            }
        }

        // ТЕЛЕПОРТАЦИЯ
        _player.transform.position = destination.position;
        if (doorSound) _audioSource.PlayOneShot(doorSound);

        // Настройка камеры (используем новые методы из SmoothCamera2D)
        if (SmoothCamera2D.Instance != null)
        {
            SmoothCamera2D.Instance.SetIndoorStatus(!isExit);
        }

        // Настройка света
        if (DayNightSystem.Instance != null)
        {
            DayNightSystem.Instance.globalLight.intensity = !isExit ? indoorLightIntensity : 1f;
        }

        yield return new WaitForSeconds(stayInDarkTime);

        if (fadeOverlay != null)
        {
            float t = 1;
            while (t > 0)
            {
                t -= Time.deltaTime * fadeSpeed;
                fadeOverlay.alpha = Mathf.Clamp01(t);
                yield return null;
            }
            fadeOverlay.alpha = 0f;
        }

        _player.isMovementLocked = false;
    }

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
        if (other.CompareTag("Player")) _playerInRange = false;
    }
}