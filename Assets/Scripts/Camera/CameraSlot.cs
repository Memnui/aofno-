using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CameraViewSlot : MonoBehaviour
{
    [Header("UI элементы")]
    [SerializeField] private RawImage cameraFeedImage;
    [SerializeField] private TextMeshProUGUI cameraNameText;
    [SerializeField] private GameObject noSignalObject;
    [SerializeField] private Button expandButton;

    [Header("Ёффекты")]
    [SerializeField] private float scanlineSpeed = 30f;
    [SerializeField] private float flickerIntensity = 0.05f;

    private PlacedCamera _camera;
    private bool _hasCamera = false;
    private float _effectTimer = 0f;

    private System.Action<PlacedCamera> _onExpandCallback;

    public bool HasCamera() => _hasCamera;

    private void Start()
    {
        if (expandButton != null)
            expandButton.onClick.AddListener(OnExpandClicked);
    }

    public void SetExpandCallback(System.Action<PlacedCamera> callback)
    {
        _onExpandCallback = callback;
    }

    private void OnExpandClicked()
    {
        if (_hasCamera && _camera != null)
            _onExpandCallback?.Invoke(_camera);
    }

    public void SetCamera(PlacedCamera cam)
    {
        if (_camera != null)
            _camera.EnableCamera(false);

        _camera = cam;
        _hasCamera = cam != null;

        if (_hasCamera)
        {
            _camera.EnableCamera(true);
            ShowCamera();
        }
        else
        {
            ShowNoSignal();
        }

        if (expandButton != null)
            expandButton.interactable = _hasCamera;
    }

    public void DisableCamera()
    {
        if (_camera != null)
        {
            _camera.EnableCamera(false);
            _camera = null;
        }
        _hasCamera = false;
    }

    private void ShowCamera()
    {
        if (_camera == null) return;

        if (cameraFeedImage != null)
        {
            cameraFeedImage.texture = _camera.GetRenderTexture();
            cameraFeedImage.enabled = true;
        }

        if (noSignalObject != null)
            noSignalObject.SetActive(false);

        if (cameraNameText != null)
            cameraNameText.text = _camera.cameraLabel;
    }

    private void ShowNoSignal()
    {
        if (cameraFeedImage != null)
        {
            cameraFeedImage.texture = null;
            cameraFeedImage.enabled = false;
        }

        if (noSignalObject != null)
            noSignalObject.SetActive(true);

        if (cameraNameText != null)
            cameraNameText.text = "";
    }

    public void UpdateEffects(float deltaTime)
    {
        if (!_hasCamera) return;

        _effectTimer += deltaTime;

        if (cameraFeedImage != null && cameraFeedImage.enabled)
        {
            float flicker = 1f - Random.Range(0f, flickerIntensity);
            float scanline = 1f - Mathf.Abs(Mathf.Sin(_effectTimer * scanlineSpeed)) * 0.02f;

            Color c = Color.white;
            c.r *= flicker * scanline;
            c.g *= flicker * scanline;
            c.b *= flicker * scanline;

            cameraFeedImage.color = c;
        }
    }

    private void OnDestroy()
    {
        if (expandButton != null)
            expandButton.onClick.RemoveListener(OnExpandClicked);
    }
}