using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
public class TabletPanel : MonoBehaviour
{
    [Header("Управление")]
    [SerializeField] private Key openKey = Key.F;
    [SerializeField] private Key closeKey = Key.Escape;
    [SerializeField] private Key prevKey = Key.A;
    [SerializeField] private Key nextKey = Key.D;
    [Header("Режим сетки")]
    [SerializeField] private GameObject gridModePanel;
    [SerializeField] private CameraViewSlot[] cameraViewSlots;
    [SerializeField] private TextMeshProUGUI gridTimeText;
    [Header("Полноэкранный режим")]
    [SerializeField] private GameObject fullscreenModePanel;
    [SerializeField] private RawImage fullscreenCameraFeed;
    [SerializeField] private TextMeshProUGUI fullscreenCameraName;
    [SerializeField] private TextMeshProUGUI fullscreenTimeText;
    [SerializeField] private Button backButton;
    [Header("RenderTexture настройки")]
    [SerializeField] private int renderWidth = 1024;
    [SerializeField] private int renderHeight = 768;
    [Header("Управление камерой")]
    [SerializeField] private float cameraReturnSpeed = 5f;
    [Header("Звуки")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private AudioClip switchSound;
    public static bool IsOpen { get; private set; }
    private Player _player;
    private SmoothCamera2D _smoothCam;
    private Camera _mainCamera;
    private AudioSource _audioSource;
    private bool _isOpen = false;
    private float _switchCooldown = 0f;
    private enum TabletMode { Grid, Fullscreen }
    private TabletMode _currentMode = TabletMode.Grid;
    private int _currentCameraIndex = 0;
    private List<PlacedCamera> _availableCameras = new List<PlacedCamera>();
    private Vector3 _savedMainCameraPos;
    private float _savedMainCameraSize;
    private RenderTexture _tabletRenderTexture;
    private bool _isLookingAround = false;
    private Rect _cameraFeedBounds;
    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _player = playerObj.GetComponent<Player>();
        _smoothCam = SmoothCamera2D.Instance;
        _mainCamera = Camera.main;
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();
        CreateTabletRenderTexture();
        if (gridModePanel != null)
            gridModePanel.SetActive(false);
        if (fullscreenModePanel != null)
            fullscreenModePanel.SetActive(false);
        if (backButton != null)
            backButton.onClick.AddListener(ExitFullscreenMode);
        foreach (var slot in cameraViewSlots)
        {
            if (slot != null)
                slot.SetExpandCallback(EnterFullscreenMode);
        }
        IsOpen = false;
    }
    private void CreateTabletRenderTexture()
    {
        _tabletRenderTexture = new RenderTexture(renderWidth, renderHeight, 16);
        _tabletRenderTexture.filterMode = FilterMode.Bilinear;
        _tabletRenderTexture.Create();
    }
    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (_switchCooldown > 0f)
            _switchCooldown -= Time.deltaTime;
        if (kb[openKey].wasPressedThisFrame)
        {
            if (!_isOpen)
            {
                if (!CanOpen()) return;
                // ✅ Проверяем что планшет именно ВЫБРАН в активном слоте
                if (!PlayerHasTabletSelected()) return;
                Open();
            }
            else
            {
                Close();
            }
            return;
        }
        if (_isOpen && kb[closeKey].wasPressedThisFrame)
        {
            if (_currentMode == TabletMode.Fullscreen)
                ExitFullscreenMode();
            else
                Close();
            return;
        }
        if (!_isOpen) return;
        UpdateTimeDisplay();
        if (_currentMode == TabletMode.Grid)
        {
            UpdateGridMode();
        }
        else if (_currentMode == TabletMode.Fullscreen)
        {
            UpdateFullscreenMode();
        }
    }
    private void UpdateGridMode()
    {
        RefreshAllCameras();
        foreach (var slot in cameraViewSlots)
        {
            if (slot != null)
                slot.UpdateEffects(Time.deltaTime);
        }
    }
    private void UpdateFullscreenMode()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (_switchCooldown <= 0f)
        {
            if (kb[prevKey].wasPressedThisFrame)
            {
                SwitchCamera(-1);
                _switchCooldown = 0.2f;
            }
            else if (kb[nextKey].wasPressedThisFrame)
            {
                SwitchCamera(1);
                _switchCooldown = 0.2f;
            }
        }
        PlacedCamera currentCam = GetCurrentCamera();
        if (currentCam == null) return;
        var mouse = Mouse.current;
        if (mouse == null) return;
        _isLookingAround = mouse.leftButton.isPressed;
        if (_isLookingAround)
        {
            Vector2 mouseScreen = mouse.position.ReadValue();
            if (_cameraFeedBounds.Contains(mouseScreen))
            {
                float normalizedX = Mathf.InverseLerp(_cameraFeedBounds.xMin, _cameraFeedBounds.xMax, mouseScreen.x);
                float normalizedY = Mathf.InverseLerp(_cameraFeedBounds.yMin, _cameraFeedBounds.yMax, mouseScreen.y);
                float screenX = normalizedX * 2f - 1f;
                float screenY = normalizedY * 2f - 1f;
                Vector2 direction = new Vector2(screenX, screenY);
                if (direction.magnitude > 1f)
                    direction = direction.normalized;
                Vector2 offset = direction * currentCam.maxLookDistance;
                Vector3 targetPos = new Vector3(
                    currentCam.CenterPosition.x + offset.x,
                    currentCam.CenterPosition.y + offset.y,
                    _mainCamera.transform.position.z
                );
                _mainCamera.transform.position = targetPos;
            }
        }
        else
        {
            Vector3 centerPos = new Vector3(
                currentCam.CenterPosition.x,
                currentCam.CenterPosition.y,
                _mainCamera.transform.position.z
            );
            _mainCamera.transform.position = Vector3.Lerp(
                _mainCamera.transform.position,
                centerPos,
                Time.deltaTime * cameraReturnSpeed
            );
        }
    }
    private void CalculateCursorBounds()
    {
        if (fullscreenCameraFeed == null) return;
        RectTransform feedRect = fullscreenCameraFeed.rectTransform;
        Canvas canvas = fullscreenCameraFeed.GetComponentInParent<Canvas>();
        if (feedRect == null || canvas == null) return;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector3[] feedCorners = new Vector3[4];
        feedRect.GetWorldCorners(feedCorners);
        Vector2 feedMin = RectTransformUtility.WorldToScreenPoint(cam, feedCorners[0]);
        Vector2 feedMax = RectTransformUtility.WorldToScreenPoint(cam, feedCorners[2]);
        _cameraFeedBounds = new Rect(
            feedMin.x,
            feedMin.y,
            feedMax.x - feedMin.x,
            feedMax.y - feedMin.y
        );
    }
    private bool CanOpen()
    {
        if (_player == null) return false;
        if (_player.IsInDialogue) return false;
        if (_player.IsHiding) return false;
        if (Dresser.AnyDresserOpen) return false;
        if (PauseMenu.IsGamePaused) return false;
        return true;
    }
    // ✅ ИЗМЕНЕНО: проверяем только активный (выбранный) слот, а не весь инвентарь
    private bool PlayerHasTabletSelected()
    {
        if (_player == null) return false;
        ItemData selectedItem = _player.GetCurrentSelectedItem();
        if (selectedItem != null && selectedItem.isTablet)
            return true;
        Debug.Log("Нужно выбрать планшет в активном слоте!");
        return false;
    }
    private void Open()
    {
        _isOpen = true;
        IsOpen = true;
        if (_player != null)
            _player.isMovementLocked = true;
        _currentMode = TabletMode.Grid;
        if (gridModePanel != null)
            gridModePanel.SetActive(true);
        if (fullscreenModePanel != null)
            fullscreenModePanel.SetActive(false);
        if (_mainCamera != null)
            _mainCamera.targetTexture = null;
        RefreshAllCameras();
        PlaySound(openSound);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }
    private void Close()
    {
        if (_currentMode == TabletMode.Fullscreen)
            ExitFullscreenMode();
        foreach (var slot in cameraViewSlots)
        {
            if (slot != null)
                slot.DisableCamera();
        }
        _isOpen = false;
        IsOpen = false;
        if (gridModePanel != null)
            gridModePanel.SetActive(false);
        if (fullscreenModePanel != null)
            fullscreenModePanel.SetActive(false);
        if (_mainCamera != null)
            _mainCamera.targetTexture = null;
        if (_player != null && !_player.IsInDialogue && !_player.IsHiding)
            _player.isMovementLocked = false;
        PlaySound(closeSound);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
    private void EnterFullscreenMode(PlacedCamera camera)
    {
        if (camera == null) return;
        if (CameraManager.Instance == null) return;
        CameraManager.Instance.CleanupNulls();
        _availableCameras = new List<PlacedCamera>(CameraManager.Instance.ActiveCameras);
        if (_availableCameras.Count == 0) return;
        _currentCameraIndex = _availableCameras.IndexOf(camera);
        if (_currentCameraIndex < 0) _currentCameraIndex = 0;
        _currentMode = TabletMode.Fullscreen;
        foreach (var slot in cameraViewSlots)
        {
            if (slot != null)
                slot.DisableCamera();
        }
        if (gridModePanel != null)
            gridModePanel.SetActive(false);
        if (fullscreenModePanel != null)
            fullscreenModePanel.SetActive(true);
        if (_smoothCam != null)
            _smoothCam.enabled = false;
        if (_mainCamera != null)
        {
            _savedMainCameraPos = _mainCamera.transform.position;
            _savedMainCameraSize = _mainCamera.orthographicSize;
            _mainCamera.targetTexture = _tabletRenderTexture;
        }
        if (fullscreenCameraFeed != null)
        {
            fullscreenCameraFeed.texture = _tabletRenderTexture;
            fullscreenCameraFeed.enabled = true;
        }
        StartCoroutine(CalculateBoundsNextFrame());
        MoveMainCameraToCurrentCamera();
        PlaySound(switchSound);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }
    private System.Collections.IEnumerator CalculateBoundsNextFrame()
    {
        yield return new WaitForEndOfFrame();
        CalculateCursorBounds();
    }
    private void ExitFullscreenMode()
    {
        _currentMode = TabletMode.Grid;
        if (gridModePanel != null)
            gridModePanel.SetActive(true);
        if (fullscreenModePanel != null)
            fullscreenModePanel.SetActive(false);
        if (_mainCamera != null)
        {
            _mainCamera.transform.position = _savedMainCameraPos;
            _mainCamera.orthographicSize = _savedMainCameraSize;
            _mainCamera.targetTexture = null;
        }
        if (_smoothCam != null)
            _smoothCam.enabled = true;
        if (fullscreenCameraFeed != null)
            fullscreenCameraFeed.enabled = false;
        _availableCameras.Clear();
        RefreshAllCameras();
        PlaySound(switchSound);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
    }
    private void SwitchCamera(int direction)
    {
        if (_availableCameras.Count == 0) return;
        _currentCameraIndex += direction;
        if (_currentCameraIndex >= _availableCameras.Count)
            _currentCameraIndex = 0;
        else if (_currentCameraIndex < 0)
            _currentCameraIndex = _availableCameras.Count - 1;
        MoveMainCameraToCurrentCamera();
        PlaySound(switchSound);
    }
    private PlacedCamera GetCurrentCamera()
    {
        if (_availableCameras.Count == 0) return null;
        if (_currentCameraIndex < 0 || _currentCameraIndex >= _availableCameras.Count) return null;
        return _availableCameras[_currentCameraIndex];
    }
    private void MoveMainCameraToCurrentCamera()
    {
        PlacedCamera cam = GetCurrentCamera();
        if (cam == null || _mainCamera == null) return;
        Vector3 targetPos = new Vector3(
            cam.CenterPosition.x,
            cam.CenterPosition.y,
            _mainCamera.transform.position.z
        );
        _mainCamera.transform.position = targetPos;
        if (fullscreenCameraName != null)
            fullscreenCameraName.text = $"{cam.cameraLabel} ({_currentCameraIndex + 1}/{_availableCameras.Count})";
    }
    private void RefreshAllCameras()
    {
        if (CameraManager.Instance == null) return;
        CameraManager.Instance.CleanupNulls();
        List<PlacedCamera> cameras = CameraManager.Instance.ActiveCameras;
        for (int i = 0; i < cameraViewSlots.Length; i++)
        {
            if (cameraViewSlots[i] == null) continue;
            if (i < cameras.Count && cameras[i] != null)
                cameraViewSlots[i].SetCamera(cameras[i]);
            else
                cameraViewSlots[i].SetCamera(null);
        }
    }
    private void UpdateTimeDisplay()
    {
        string time = System.DateTime.Now.ToString("HH:mm:ss");
        if (gridTimeText != null)
            gridTimeText.text = time;
        if (fullscreenTimeText != null)
            fullscreenTimeText.text = time;
    }
    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audioSource != null)
            _audioSource.PlayOneShot(clip);
    }
    private void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(ExitFullscreenMode);
        if (_tabletRenderTexture != null)
        {
            _tabletRenderTexture.Release();
            Destroy(_tabletRenderTexture);
        }
        if (_mainCamera != null)
            _mainCamera.targetTexture = null;
        IsOpen = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}