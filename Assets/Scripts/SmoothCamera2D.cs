using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class SmoothCamera2D : MonoBehaviour
{
    public static SmoothCamera2D Instance;

    [Header("Следование")]
    public Transform target;
    [Range(0.01f, 0.5f)] public float smoothTime = 0.15f;
    public Vector3 offset = new Vector3(0, 0, -10);
    private Vector3 _currentVelocity = Vector3.zero;
    private Transform _playerTransform;

    [Header("Настройки Зума")]
    public float normalSize = 5f;
    public float hidingSize = 3.5f;
    public float zoomSpeed = 5f;

    [Header("Настройки Виньетки")]
    [Range(0f, 1f)] public float vignetteOpacity = 0.45f;
    public float vignetteFadeSpeed = 4f;

    [Header("Отскок при остановке")]
    [Tooltip("Порог скорости бега для отскока")]
    public float runVelocityThreshold = 4f;
    [Tooltip("Порог скорости ходьбы для отскока")]
    public float walkVelocityThreshold = 1.5f;
    [Tooltip("Сила отскока после бега")]
    public float bounceStrengthRun = 0.4f;
    [Tooltip("Сила отскока после ходьбы")]
    public float bounceStrengthWalk = 0.12f;
    [Tooltip("Скорость возврата камеры после отскока")]
    public float bounceReturnSpeed = 5f;

    private Camera _cam;
    private float _targetSize;
    private float _targetVignette;
    private Vignette _vignette;
    private bool _canFollowTarget = true;
    private bool _isIndoors = false;
    private bool _isHiding = false;

    // Отскок
    private Vector3 _lastPlayerPos;
    private Vector3 _playerVelocity;
    private Vector3 _lastPlayerVelocity;
    private Vector3 _bounceOffset;

    [Header("Сглаживание смены направления")]
    [Tooltip("Насколько сильно гасится скорость камеры при смене направления (0=нет, 1=полностью)")]
    [Range(0f, 1f)]
    public float directionChangeDamping = 0.4f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        _cam = GetComponent<Camera>();
        _targetSize = normalSize;
        _cam.orthographicSize = normalSize;
        if (target != null)
        {
            _playerTransform = target;
            _lastPlayerPos = target.position;
            _lastPlayerVelocity = Vector3.zero;
        }

        Volume volume = FindAnyObjectByType<Volume>();
        if (volume != null && volume.profile.TryGet(out _vignette))
            _vignette.intensity.Override(0f);
    }

    private void Update()
    {
        bool shouldShowVisuals = _isIndoors || _isHiding;
        _targetSize = shouldShowVisuals ? hidingSize : normalSize;
        _targetVignette = shouldShowVisuals ? vignetteOpacity : 0f;

        if (Mathf.Abs(_cam.orthographicSize - _targetSize) > 0.001f)
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, _targetSize, Time.deltaTime * zoomSpeed);

        if (_vignette != null)
            _vignette.intensity.value = Mathf.MoveTowards(
                _vignette.intensity.value, _targetVignette, Time.deltaTime * vignetteFadeSpeed);
    }

    private void LateUpdate()
    {
        if (target == null || !_canFollowTarget) return;

        // Считаем скорость игрока
        Vector3 playerDelta = target.position - _lastPlayerPos;
        _playerVelocity = playerDelta / Time.deltaTime;
        _lastPlayerPos = target.position;

        float speed = new Vector2(_playerVelocity.x, _playerVelocity.y).magnitude;

        // Смена направления — гасим velocity камеры чтобы не было рывка
        if (_lastPlayerVelocity.sqrMagnitude > 0.1f && _playerVelocity.sqrMagnitude > 0.1f)
        {
            float dot = Vector3.Dot(_lastPlayerVelocity.normalized, _playerVelocity.normalized);
            if (dot < 0f)
            {
                // Игрок развернулся — частично гасим скорость камеры
                _currentVelocity = Vector3.Lerp(_currentVelocity, Vector3.zero,
                    directionChangeDamping * Mathf.Abs(dot));
            }
        }
        _lastPlayerVelocity = _playerVelocity;

        // Детект резкой остановки:
        // была высокая скорость → теперь низкая

        bool playerStopped = speed < 0.5f;

        if (playerStopped && _bounceOffset.sqrMagnitude < 0.001f)
        {
            Vector3 lastDir = new Vector3(_lastPlayerVelocity.x, _lastPlayerVelocity.y, 0f).normalized;
            if (lastDir.sqrMagnitude > 0.1f)
            {
                float prevSpeed = new Vector2(_lastPlayerVelocity.x, _lastPlayerVelocity.y).magnitude;

                float strength = 0f;
                if (prevSpeed >= runVelocityThreshold)
                    strength = bounceStrengthRun;
                else if (prevSpeed >= walkVelocityThreshold)
                    strength = bounceStrengthWalk;

                if (strength > 0f)
                    _bounceOffset = lastDir * strength;
            }
        }

        // Плавно возвращаем отскок к нулю
        _bounceOffset = Vector3.Lerp(_bounceOffset, Vector3.zero, bounceReturnSpeed * Time.deltaTime);

        Vector3 targetPos = target.position + offset + _bounceOffset;
        transform.position = Vector3.SmoothDamp(
            transform.position, targetPos, ref _currentVelocity, smoothTime);
    }

    public void SetIndoorStatus(bool indoors) => _isIndoors = indoors;
    public void SetHidingStatus(bool hiding) => _isHiding = hiding;
    public void ToggleHidingVisuals(bool active) => SetHidingStatus(active);
    public void SetBoxZoom(bool active) => SetHidingStatus(active);

    /// <summary>Перемещает камеру в конкретную позицию, отцепляя от игрока.</summary>
    public void SetCameraFreePosition(Vector3 pos)
    {
        _canFollowTarget = false;
        transform.position = pos;
        _currentVelocity = Vector3.zero;
    }

    /// <summary>Возвращает камеру к игроку.</summary>
    public void ReturnToPlayer()
    {
        _canFollowTarget = true;
        _currentVelocity = Vector3.zero;
        _bounceOffset = Vector3.zero;
    }

    public void EnterHidingMode(Vector3 pos, float dist, float speed)
    {
        _canFollowTarget = false;
        SetHidingStatus(true);
    }

    public void ExitHidingMode()
    {
        _canFollowTarget = true;
        SetHidingStatus(false);
    }

    public void EnterDialogueZoom(Transform npc) { target = npc; _targetSize = 4f; }
    public void ExitDialogueZoom() { target = _playerTransform; _targetSize = normalSize; }
    public void FocusOnNPC() { }
    public void FocusOnPlayer() { target = _playerTransform; }
}