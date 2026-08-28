using UnityEngine;

public class ForegroundParallax : MonoBehaviour
{
    [Header("Настройки")]
    [Tooltip("Чем выше значение, тем быстрее объект пролетает мимо экрана")]
    public float parallaxStrength = 0.5f;

    private Transform _camera;
    private Vector3 _lastCameraPosition;

    void Start()
    {
        if (Camera.main != null) _camera = Camera.main.transform;
        _lastCameraPosition = _camera.position;
    }

    void LateUpdate()
    {
        // Вычисляем, насколько сдвинулась камера
        Vector3 deltaMovement = _camera.position - _lastCameraPosition;

        // Двигаем объект ПЕРЕДНЕГО плана в противоположную сторону 
        // или быстрее камеры для эффекта объема
        transform.position += new Vector3(deltaMovement.x * -parallaxStrength, deltaMovement.y * -parallaxStrength, 0);

        _lastCameraPosition = _camera.position;
    }
}