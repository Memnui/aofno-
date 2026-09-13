using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(AudioSource))]
public class HidingSpot : MonoBehaviour
{
    [Header("Спрайты шкафа")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite occupiedSprite;
    [SerializeField] private Sprite barricadedSprite;

    [Header("Створки (Для щели на W/S)")]
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;
    [SerializeField] private float maxDoorOpenDistance = 0.8f;
    [SerializeField] private float doorOpenSpeed = 1.2f;

    [Header("Точка выхода")]
    [SerializeField] private Transform exitPoint;

    [Header("Управление")]
    [SerializeField] private Key interactKey = Key.Space;
    [SerializeField] private Key barricadeKey = Key.F;
    [SerializeField] private float interactionCooldown = 0.5f;

    [Header("Интерфейс и Вид от 1-го лица")]
    [SerializeField] private GameObject wardrobeUIOverlay;
    [SerializeField] private float hidingCamSize = 1.5f;
    [SerializeField] private float openHidingCamSize = 3.5f;
    [SerializeField] private float normalCamSize = 5f;
    [SerializeField] private float lookSpeed = 3f;
    [SerializeField] private float maxLookOffset = 1.2f;

    [Header("Звуки")]
    [SerializeField] private AudioClip barricadeSound;
    [SerializeField] private AudioClip breakSound;
    [Range(0, 1)][SerializeField] private float volume = 1f;

    [Header("Настройки лома и досок")]
    [SerializeField] private ItemData boardItemData;
    [SerializeField] private GameObject itemPickupPrefab;
    [SerializeField] private Transform boardDropPoint;

    [Header("Камера (Анимация перехода)")]
    [SerializeField] private float transitionDuration = 0.2f;

    public bool isBarricaded = false;
    public bool IsBarricaded => isBarricaded;

    // Компоненты
    private SpriteRenderer _spriteRenderer;
    private AudioSource _audioSource;
    private GameObject _player;
    private Player _playerController;
    private SpriteRenderer _playerSpriteRenderer;
    private Collider2D _playerCollider;

    private SpriteRenderer _leftDoorRenderer;
    private SpriteRenderer _rightDoorRenderer;
    private Coroutine _fadeCoroutine;

    // Флаги и переменные состояния
    private bool _playerInRange;
    private bool _isOccupied;
    private float _cooldownTimer;
    private bool _isCameraTransitioning;
    private float _currentLookOffset = 0f;
    private Vector3 _cameraLookVelocity; // Сглаживание движения камеры

    private float _openProgress = 0f;
    private Vector3 _leftDoorStartPos;
    private Vector3 _rightDoorStartPos;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f;
        _audioSource.playOnAwake = false;

        if (leftDoor)
        {
            _leftDoorStartPos = leftDoor.localPosition;
            _leftDoorRenderer = leftDoor.GetComponent<SpriteRenderer>();
            SetDoorAlpha(_leftDoorRenderer, 0f);
            leftDoor.gameObject.SetActive(false);
        }
        if (rightDoor)
        {
            _rightDoorStartPos = rightDoor.localPosition;
            _rightDoorRenderer = rightDoor.GetComponent<SpriteRenderer>();
            SetDoorAlpha(_rightDoorRenderer, 0f);
            rightDoor.gameObject.SetActive(false);
        }
    }

    void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();

        if (Camera.main != null && normalCamSize <= 0)
        {
            normalCamSize = Camera.main.orthographicSize;
        }

        if (exitPoint == null)
        {
            exitPoint = new GameObject("ExitPoint").transform;
            exitPoint.parent = transform;
            exitPoint.localPosition = new Vector3(0, -1f, 0);
        }

        RefreshSprite();
    }

    void Update()
    {
        if (Time.timeScale == 0f || _playerController == null) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (_cooldownTimer > 0) _cooldownTimer -= Time.deltaTime;

        if (_isOccupied)
        {
            if (keyboard[interactKey].wasPressedThisFrame && _cooldownTimer <= 0)
            {
                ExitHidingSpot();
                return;
            }

            if (keyboard.wKey.isPressed)
                _openProgress += Time.deltaTime * doorOpenSpeed;
            else if (keyboard.sKey.isPressed)
                _openProgress -= Time.deltaTime * doorOpenSpeed;

            _openProgress = Mathf.Clamp01(_openProgress);

            UpdateWardrobeDoors();
            UpdateVisionZoom();

            if (_openProgress >= 1f)
            {
                ExitHidingSpot();
            }

            return;
        }

        if (_playerInRange && !_isOccupied)
        {
            if (keyboard[barricadeKey].wasPressedThisFrame && _cooldownTimer <= 0)
                TryBarricade();

            if (keyboard[interactKey].wasPressedThisFrame && _cooldownTimer <= 0 && !isBarricaded)
                EnterHidingSpot();
        }
    }

    public void Unbarricade()
    {
        isBarricaded = false;
        _cooldownTimer = interactionCooldown;
        PlaySound(breakSound);
        DropBoard();
        RefreshSprite();
    }

    private void TryBarricade()
    {
        ItemData item = _playerController.GetCurrentSelectedItem();
        if (item != null && item.isBoard)
        {
            isBarricaded = true;
            _playerController.RemoveItemFromInventory(_playerController.GetSelectedSlotIndex());
            _cooldownTimer = interactionCooldown;
            PlaySound(barricadeSound);
            RefreshSprite();
        }
    }

    private void EnterHidingSpot()
    {
        _isOccupied = true;
        _cooldownTimer = interactionCooldown;
        _currentLookOffset = 0f;
        _openProgress = 0f;
        _cameraLookVelocity = Vector3.zero;

        if (_playerController != null) _playerController.ForceStop();

        if (SmoothCamera2D.Instance != null)
            SmoothCamera2D.Instance.EnterHidingMode(transform.position, 0f, 0f);

        _player.transform.position = transform.position;
        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = false;
        if (_playerCollider != null) _playerCollider.enabled = false;

        if (_spriteRenderer != null) _spriteRenderer.enabled = false;
        if (wardrobeUIOverlay != null) wardrobeUIOverlay.SetActive(true);

        UpdateWardrobeDoors();

        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeDoorsAlpha(1f, transitionDuration));

        StartCoroutine(MoveCameraToSpot());
    }

    private void ExitHidingSpot()
    {
        _isOccupied = false;
        _cooldownTimer = interactionCooldown;
        _openProgress = 0f;

        if (wardrobeUIOverlay != null) wardrobeUIOverlay.SetActive(false);

        _player.transform.position = (exitPoint != null) ? exitPoint.position : transform.position + Vector3.down;
        if (_playerSpriteRenderer != null) _playerSpriteRenderer.enabled = true;
        if (_playerCollider != null) _playerCollider.enabled = true;

        if (_playerController != null) _playerController.ExitHiding();

        if (SmoothCamera2D.Instance != null)
        {
            SmoothCamera2D.Instance.SetTargetZoom(normalCamSize);
            SmoothCamera2D.Instance.ExitHidingMode();
        }

        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeDoorsAlpha(0f, 0.2f));

        UpdateWardrobeDoors();
        RefreshSprite();
    }

    private IEnumerator MoveCameraToSpot()
    {
        if (Camera.main == null) yield break;

        _isCameraTransitioning = true;
        Vector3 startPos = Camera.main.transform.position;
        Vector3 endPos = new Vector3(transform.position.x, transform.position.y, startPos.z);

        if (SmoothCamera2D.Instance != null)
        {
            SmoothCamera2D.Instance.SetTargetZoom(hidingCamSize);
        }

        float elapsed = 0;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsed / transitionDuration);

            Camera.main.transform.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        Camera.main.transform.position = endPos;
        _isCameraTransitioning = false;
    }

    void LateUpdate()
    {
        if (!_isOccupied || _isCameraTransitioning || Camera.main == null) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        float inputX = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) inputX -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) inputX += 1f;

        _currentLookOffset += inputX * lookSpeed * Time.deltaTime;
        _currentLookOffset = Mathf.Clamp(_currentLookOffset, -maxLookOffset, maxLookOffset);

        float cameraZ = Camera.main.transform.position.z;
        Vector3 targetPos = new Vector3(transform.position.x + _currentLookOffset, transform.position.y, cameraZ);

        // SmoothDamp сглаживает смещение обзора A/D и убирает подёргивания
        Camera.main.transform.position = Vector3.SmoothDamp(
            Camera.main.transform.position,
            targetPos,
            ref _cameraLookVelocity,
            0.05f
        );
    }

    private void SetDoorAlpha(SpriteRenderer sr, float alpha)
    {
        if (sr != null)
        {
            Color color = sr.color;
            color.a = alpha;
            sr.color = color;
        }
    }

    private IEnumerator FadeDoorsAlpha(float targetAlpha, float duration)
    {
        if (leftDoor) leftDoor.gameObject.SetActive(true);
        if (rightDoor) rightDoor.gameObject.SetActive(true);

        float startAlpha = _leftDoorRenderer != null ? _leftDoorRenderer.color.a : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);

            SetDoorAlpha(_leftDoorRenderer, currentAlpha);
            SetDoorAlpha(_rightDoorRenderer, currentAlpha);

            yield return null;
        }

        SetDoorAlpha(_leftDoorRenderer, targetAlpha);
        SetDoorAlpha(_rightDoorRenderer, targetAlpha);

        if (targetAlpha <= 0f)
        {
            if (leftDoor) leftDoor.gameObject.SetActive(false);
            if (rightDoor) rightDoor.gameObject.SetActive(false);
        }
    }

    private void UpdateWardrobeDoors()
    {
        if (leftDoor) leftDoor.localPosition = _leftDoorStartPos + Vector3.left * (_openProgress * maxDoorOpenDistance);
        if (rightDoor) rightDoor.localPosition = _rightDoorStartPos + Vector3.right * (_openProgress * maxDoorOpenDistance);
    }

    private void UpdateVisionZoom()
    {
        if (!_isCameraTransitioning && SmoothCamera2D.Instance != null)
        {
            float targetZoom = Mathf.Lerp(hidingCamSize, openHidingCamSize, _openProgress);
            SmoothCamera2D.Instance.SetTargetZoom(targetZoom);
        }
    }

    private void RefreshSprite()
    {
        if (_spriteRenderer == null) return;

        if (_isOccupied)
        {
            _spriteRenderer.enabled = false;
            return;
        }

        _spriteRenderer.enabled = true;
        if (isBarricaded) _spriteRenderer.sprite = barricadedSprite;
        else _spriteRenderer.sprite = closedSprite;
    }

    private void DropBoard()
    {
        if (boardItemData != null && itemPickupPrefab != null)
        {
            Vector3 spawnPos = boardDropPoint != null ? boardDropPoint.position : transform.position + Vector3.down * 0.5f;
            GameObject droppedItem = Instantiate(itemPickupPrefab, spawnPos, Quaternion.identity);
            droppedItem.GetComponent<ItemPickup>()?.Init(boardItemData);
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audioSource != null) _audioSource.PlayOneShot(clip, volume);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = true;
            _player = other.gameObject;
            _playerController = _player.GetComponent<Player>();
            _playerSpriteRenderer = _player.GetComponent<SpriteRenderer>();
            _playerCollider = _player.GetComponent<Collider2D>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !_isOccupied) _playerInRange = false;
    }
}