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
    [Tooltip("Сглаживание зума (SmoothDamp) — меньше = быстрее реагирует, больше = плавнее без подёргиваний")]
    [Range(0.01f, 0.5f)] public float zoomSmoothTime = 0.15f;

    [Header("Настройки Виньетки")]
    [Range(0f, 1f)] public float vignetteOpacity = 0.45f;
    public float vignetteFadeSpeed = 4f;

    [Header("Отскок при остановке")]
    public float runVelocityThreshold = 4f;
    public float walkVelocityThreshold = 1.5f;
    public float bounceStrengthRun = 0.4f;
    public float bounceStrengthWalk = 0.12f;
    public float bounceReturnSpeed = 5f;

    [Header("Сглаживание смены направления")]
    [Range(0f, 1f)]
    public float directionChangeDamping = 0.4f;

    private Camera _cam;
    private float _targetSize;
    private float _targetVignette;
    private Vignette _vignette;
    private bool _canFollowTarget = true;
    private bool _isIndoors = false;
    private bool _isHiding = false;
    private float _zoomVelocity; // для SmoothDamp зума

    // Отскок
    private Vector3 _lastPlayerPos;
    private Vector3 _playerVelocity;
    private Vector3 _lastPlayerVelocity;
    private Vector3 _bounceOffset;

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
        bool isFocusedElsewhere = target != null && target != _playerTransform;

        if (!isFocusedElsewhere)
        {
            // Если игрок прячется, зумом управляет сторонний скрипт (HidingSpot)
            if (!_isHiding)
            {
                _targetSize = _isIndoors ? hidingSize : normalSize;
            }

            _targetVignette = (_isIndoors || _isHiding) ? vignetteOpacity : 0f;
        }

        if (Mathf.Abs(_cam.orthographicSize - _targetSize) > 0.001f)
            _cam.orthographicSize = Mathf.SmoothDamp(
                _cam.orthographicSize, _targetSize, ref _zoomVelocity, zoomSmoothTime);

        if (_vignette != null)
            _vignette.intensity.value = Mathf.MoveTowards(
                _vignette.intensity.value, _targetVignette, Time.deltaTime * vignetteFadeSpeed);
    }

    private void LateUpdate()
    {
        if (target == null || !_canFollowTarget) return;

        Vector3 playerDelta = target.position - _lastPlayerPos;
        _playerVelocity = playerDelta / Time.deltaTime;
        _lastPlayerPos = target.position;

        float speed = new Vector2(_playerVelocity.x, _playerVelocity.y).magnitude;

        if (_lastPlayerVelocity.sqrMagnitude > 0.1f && _playerVelocity.sqrMagnitude > 0.1f)
        {
            float dot = Vector3.Dot(_lastPlayerVelocity.normalized, _playerVelocity.normalized);
            if (dot < 0f)
            {
                _currentVelocity = Vector3.Lerp(_currentVelocity, Vector3.zero,
                    directionChangeDamping * Mathf.Abs(dot));
            }
        }
        _lastPlayerVelocity = _playerVelocity;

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

        _bounceOffset = Vector3.Lerp(_bounceOffset, Vector3.zero, bounceReturnSpeed * Time.deltaTime);

        Vector3 targetPos = target.position + offset + _bounceOffset;
        transform.position = Vector3.SmoothDamp(
            transform.position, targetPos, ref _currentVelocity, smoothTime);
    }

    public void SetTargetZoom(float newSize)
    {
        _targetSize = newSize;
    }

    public void SetIndoorStatus(bool indoors) => _isIndoors = indoors;
    public void SetHidingStatus(bool hiding) => _isHiding = hiding;
    public void ToggleHidingVisuals(bool active) => SetHidingStatus(active);
    public void SetBoxZoom(bool active) => SetHidingStatus(active);

    public void SetCameraFreePosition(Vector3 pos)
    {
        _canFollowTarget = false;
        transform.position = pos;
        _currentVelocity = Vector3.zero;
    }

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

    public void EnterDialogueZoom(Transform npc) => EnterFocusZoom(npc, 4f);
    public void ExitDialogueZoom() => ExitFocusZoom();
    public void FocusOnNPC() { }
    public void FocusOnPlayer() { target = _playerTransform; }

    public void EnterFocusZoom(Transform focusTarget, float zoomSize)
    {
        target = focusTarget;
        _targetSize = zoomSize;
    }

    public void ExitFocusZoom()
    {
        target = _playerTransform;
        _targetSize = normalSize;
    }
}