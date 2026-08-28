using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Flashlight : MonoBehaviour
{
    [Header("Настройки света")]
    public Light2D flashlightLight;
    public float lightDistance = 3f;
    public Color lightColor = new Color(1f, 0.9f, 0.6f);
    public float lightIntensity = 1.5f;
    public float outerRadius = 8f;

    [Header("Управление")]
    public KeyCode toggleKey = KeyCode.F; // Вкл/выкл фонарика

    private Transform _playerTransform;
    private bool _isOn = false;
    private Vector2 _currentDirection = Vector2.down;

    private void Start()
    {
        _playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (flashlightLight == null)
            flashlightLight = GetComponent<Light2D>();

        if (flashlightLight != null)
        {
            flashlightLight.color = lightColor;
            flashlightLight.intensity = lightIntensity;
            flashlightLight.pointLightOuterRadius = outerRadius;
            flashlightLight.pointLightInnerRadius = 0f;
            flashlightLight.enabled = false;
        }
    }

    private void Update()
    {
        if (_playerTransform == null) return;

        // Переключение вкл/выкл
        if (Input.GetKeyDown(toggleKey))
            ToggleFlashlight();

        if (!_isOn) return;

        // Управление лучом мышью (ЛКМ)
        UpdateMouseControl();

        // Обновляем позицию фонарика
        UpdateFlashlightPosition();
    }

    private void ToggleFlashlight()
    {
        _isOn = !_isOn;
        if (flashlightLight != null)
            flashlightLight.enabled = _isOn;
    }

    private void UpdateMouseControl()
    {
        if (Input.GetMouseButton(0)) // Зажата ЛКМ
        {
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorldPos.z = 0;
            Vector2 direction = (mouseWorldPos - _playerTransform.position).normalized;
            _currentDirection = direction;
        }
    }

    private void UpdateFlashlightPosition()
    {
        Vector2 offset = _currentDirection.normalized * lightDistance;
        transform.position = (Vector2)_playerTransform.position + offset;
    }

    // Публичные методы для управления из Player.cs
    public void TurnOn()
    {
        _isOn = true;
        if (flashlightLight != null) flashlightLight.enabled = true;
    }

    public void TurnOff()
    {
        _isOn = false;
        if (flashlightLight != null) flashlightLight.enabled = false;
    }

    public bool IsOn() => _isOn;
}