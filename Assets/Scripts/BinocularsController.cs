using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class BinocularsController : MonoBehaviour
{
    [Header("Target")]
    public Player player;

    [Header("Zoom Settings")]
    public Key zoomKey = Key.Z;
    public float defaultZoom = 5f;
    public float zoomedValue = 8f;
    public float zoomSpeed = 5f;

    private Camera _cam;
    private float _targetSize;

    private void Start()
    {
        _cam = GetComponent<Camera>();

        // Если забыл привязать игрока - находим сами
        if (player == null)
            player = FindFirstObjectByType<Player>();

        if (_cam != null)
        {
            defaultZoom = _cam.orthographicSize;
            _targetSize = defaultZoom;
        }
    }

    private void LateUpdate()
    {
        if (_cam == null || player == null) return;

        HandleZoomLogic();

        // Плавный зум
        _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, _targetSize, Time.deltaTime * zoomSpeed);
    }

    private void HandleZoomLogic()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // 1. Спрашиваем у игрока, какой ПРЕДМЕТ (ItemData) сейчас выбран в рамке
        ItemData currentItem = player.GetCurrentSelectedItem();

        // 2. Проверяем условия (НИКАКИХ ТЕГОВ, только данные)
        bool canZoom = false;

        if (currentItem != null)
        {
            // Если предмет есть, и у него стоит галочка "Is Binoculars"
            if (currentItem.isBinoculars)
            {
                // И если нажата кнопка Z
                if (keyboard[zoomKey].isPressed)
                {
                    // И если игрок не занят диалогом или прятками
                    if (!player.IsInDialogue && !player.IsHiding)
                    {
                        canZoom = true;
                    }
                }
            }
        }

        // 3. Применяем
        _targetSize = canZoom ? zoomedValue : defaultZoom;
    }
}