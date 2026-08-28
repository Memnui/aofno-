using UnityEngine;

public class PlacedCamera : MonoBehaviour
{
    public string cameraLabel = "Камера";
    public CameraSlot parentSlot;
    public ItemData cameraItemData;

    [Header("Позиция обзора")]
    public Transform cameraViewPoint;
    public float cameraSize = 3f;
    public float maxLookDistance = 4f;

    private Camera _camera;
    private RenderTexture _renderTexture;
    private GameObject _cameraObject;

    public Vector3 CenterPosition => cameraViewPoint != null ? cameraViewPoint.position : transform.position;

    public RenderTexture GetRenderTexture() => _renderTexture;
    public Camera GetCamera() => _camera;

    public void SetupCamera(string label, Transform viewPoint, float size, float maxDist)
    {
        cameraLabel = label;
        cameraViewPoint = viewPoint;
        cameraSize = size;
        maxLookDistance = maxDist;

        CreateRenderTexture();
        CreateCamera();
        EnableCamera(false);
    }

    private void CreateRenderTexture()
    {
        _renderTexture = new RenderTexture(512, 512, 16);
        _renderTexture.filterMode = FilterMode.Point;
        _renderTexture.Create();
    }

    private void CreateCamera()
    {
        _cameraObject = new GameObject($"Cam_{cameraLabel}");
        _cameraObject.transform.SetParent(transform);

        Vector3 pos = cameraViewPoint != null ? cameraViewPoint.position : transform.position;
        _cameraObject.transform.position = new Vector3(pos.x, pos.y, -10f);

        _camera = _cameraObject.AddComponent<Camera>();
        _camera.orthographic = true;
        _camera.orthographicSize = cameraSize;
        _camera.targetTexture = _renderTexture;
        _camera.depth = -100;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = new Color(0.02f, 0.02f, 0.05f, 1f);
        _camera.cullingMask = ~LayerMask.GetMask("UI");

        AudioListener listener = _cameraObject.GetComponent<AudioListener>();
        if (listener != null)
            Destroy(listener);
    }

    public void EnableCamera(bool enabled)
    {
        if (_camera != null)
            _camera.enabled = enabled;
    }

    public void ResetCameraPosition()
    {
        if (_cameraObject != null && cameraViewPoint != null)
        {
            Vector3 pos = cameraViewPoint.position;
            pos.z = _cameraObject.transform.position.z;
            _cameraObject.transform.position = pos;
        }
    }

    public ItemData ExtractCamera()
    {
        ItemData data = cameraItemData;

        if (CameraManager.Instance != null)
            CameraManager.Instance.UnregisterCamera(this);

        if (parentSlot != null)
            parentSlot.OnCameraRemoved();

        Cleanup();
        Destroy(this);
        return data;
    }

    private void Cleanup()
    {
        if (_camera != null)
        {
            _camera.targetTexture = null;
            if (_cameraObject != null)
                Destroy(_cameraObject);
            _camera = null;
        }

        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }
    }

    private void OnDestroy()
    {
        if (CameraManager.Instance != null)
            CameraManager.Instance.UnregisterCamera(this);
        Cleanup();
    }
}