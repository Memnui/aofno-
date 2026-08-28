using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class RCRemoteController : MonoBehaviour
{
    [Header("Настройки")]
    public Key connectKey = Key.Space;
    public Key controlKey = Key.F;
    public float connectRadius = 2.5f;
    public string remoteItemId = "rc_remote";

    [Header("Ограничение расстояния")]
    public bool limitDistance = true;
    public float maxDistance = 20f;

    [Header("Спрайты пульта")]
    public Sprite remoteOffSprite;
    public Sprite remoteOnSprite;

    [Header("Камера")]
    public float cameraSmoothSpeed = 5f;

    private Player _player;
    private Camera _mainCamera;
    private RCCarController _connectedCar;
    private bool _isControlling = false;
    private bool _remoteIsOn = false;

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _player = playerObj.GetComponent<Player>();

        _mainCamera = Camera.main;

        Debug.Log($"[RCRemote] Start: Player={_player != null}, Camera={_mainCamera != null}");
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (_player == null) return;

        bool holdingRemote = IsHoldingRemote();

        // Если пульт не в руках — не обрабатываем ничего
        if (!holdingRemote)
        {
            if (_isControlling)
            {
                Debug.Log($"[RCRemote] Пульт убран — выхожу");
                ExitCarControl();
            }
            return;
        }

        // === SPACE ===
        if (keyboard[connectKey].wasPressedThisFrame && !_isControlling)
        {
            if (_player.IsMovementLocked || _player.IsInDialogue)
            {
                Debug.Log($"[RCRemote] SPACE — игрок заблокирован");
                return;
            }

            RCCarController nearestCar = FindNearestCar();

            if (nearestCar != null)
            {
                if (_connectedCar != null && _connectedCar != nearestCar)
                {
                    Debug.Log($"[RCRemote] Отключаю старую машинку '{_connectedCar.gameObject.name}'");
                    _connectedCar.Disconnect();
                }

                _connectedCar = nearestCar;
                _connectedCar.Connect();
                _remoteIsOn = true;
                UpdateRemoteSprite();
                Debug.Log($"[RCRemote] Подключён к '{_connectedCar.gameObject.name}'");
            }
            else
            {
                if (_connectedCar != null)
                {
                    Debug.Log($"[RCRemote] Отключаю '{_connectedCar.gameObject.name}'");
                    _connectedCar.Disconnect();
                }

                _connectedCar = null;
                _remoteIsOn = false;
                UpdateRemoteSprite();
                Debug.Log($"[RCRemote] Пульт ВЫКЛЮЧЕН");
            }
        }

        // === F ===
        if (keyboard[controlKey].wasPressedThisFrame)
        {
            if (_isControlling)
            {
                Debug.Log($"[RCRemote] F — выхожу из управления");
                ExitCarControl();
            }
            else if (_connectedCar != null && _connectedCar.IsConnected)
            {
                Debug.Log($"[RCRemote] F — начинаю управление '{_connectedCar.gameObject.name}'");
                EnterCarControl();
            }
            else
            {
                Debug.Log($"[RCRemote] F — нет подключённой машинки");
            }
        }

        // === Ограничение расстояния ===
        if (_isControlling && _connectedCar != null && limitDistance)
        {
            float dist = Vector2.Distance(_player.transform.position, _connectedCar.transform.position);
            if (dist >= maxDistance)
            {
                Vector2 dirFromPlayer = ((Vector2)_connectedCar.transform.position - (Vector2)_player.transform.position).normalized;
                Vector2 maxPos = (Vector2)_player.transform.position + dirFromPlayer * maxDistance;
                _connectedCar.transform.position = new Vector3(maxPos.x, maxPos.y, _connectedCar.transform.position.z);
            }
        }
    }

    void LateUpdate()
    {
        if (!_isControlling) return;
        if (_connectedCar == null) return;
        if (_mainCamera == null) return;

        _mainCamera.transform.position = new Vector3(
            _connectedCar.transform.position.x,
            _connectedCar.transform.position.y,
            _mainCamera.transform.position.z
        );
    }

    private void EnterCarControl()
    {
        if (_player.IsMovementLocked || _player.IsInDialogue)
        {
            Debug.Log($"[RCRemote] EnterCarControl ОТКАЗ — игрок заблокирован");
            return;
        }

        _isControlling = true;
        _player.isMovementLocked = true;
        _connectedCar.StartControl();
        Debug.Log($"[RCRemote] === УПРАВЛЕНИЕ НАЧАТО ===");
    }

    private void ExitCarControl()
    {
        _isControlling = false;
        _player.isMovementLocked = false;

        if (_connectedCar != null)
            _connectedCar.StopControl();

        Debug.Log($"[RCRemote] === УПРАВЛЕНИЕ ЗАВЕРШЕНО ===");
    }

    private bool IsHoldingRemote()
    {
        if (_player == null) return false;

        ItemData currentItem = _player.GetCurrentSelectedItem();
        if (currentItem == null) return false;

        return currentItem.itemId == remoteItemId;
    }

    private RCCarController FindNearestCar()
    {
        RCCarController[] allCars = FindObjectsByType<RCCarController>(FindObjectsSortMode.None);

        Debug.Log($"[RCRemote] Поиск машинок: найдено {allCars.Length} на сцене");

        RCCarController nearest = null;
        float minDist = float.MaxValue;

        foreach (RCCarController car in allCars)
        {
            float dist = Vector2.Distance(_player.transform.position, car.transform.position);
            Debug.Log($"[RCRemote]   '{car.gameObject.name}' расстояние={dist:F1}, радиус={connectRadius}");

            if (dist <= connectRadius && dist < minDist)
            {
                minDist = dist;
                nearest = car;
            }
        }

        return nearest;
    }

    private void UpdateRemoteSprite()
    {
        if (_player == null) return;

        ItemData currentItem = _player.GetCurrentSelectedItem();
        if (currentItem == null) return;
        if (currentItem.itemId != remoteItemId) return;

        if (currentItem.overridePlayerSprites != null) return;

        if (_remoteIsOn && remoteOnSprite != null)
            currentItem.icon = remoteOnSprite;
        else if (!_remoteIsOn && remoteOffSprite != null)
            currentItem.icon = remoteOffSprite;

        Debug.Log($"[RCRemote] Спрайт пульта обновлён: {(_remoteIsOn ? "ВКЛ" : "ВЫКЛ")}");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        if (_player != null)
            Gizmos.DrawWireSphere(_player.transform.position, connectRadius);
        else
            Gizmos.DrawWireSphere(transform.position, connectRadius);

        if (limitDistance && _player != null)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawWireSphere(_player.transform.position, maxDistance);
        }
    }
}