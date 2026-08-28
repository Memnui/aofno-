using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class CameraSlot : MonoBehaviour
{
    [Header("Спрайты")]
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite withCameraSprite;

    [Header("Настройки")]
    [SerializeField] private string slotName = "Игрушка";
    [SerializeField] private Key interactKey = Key.Space;

    [Header("Позиция камеры")]
    [SerializeField] private Transform cameraViewPoint;
    [SerializeField] private Vector3 cameraViewOffset = new Vector3(1f, 0f, 0f);
    [SerializeField] private float cameraSize = 3f;
    [SerializeField] private float maxLookDistance = 4f;

    [Header("Звуки")]
    [SerializeField] private AudioClip placeCameraSound;
    [SerializeField] private AudioClip removeCameraSound;

    private SpriteRenderer _sr;
    private Player _player;
    private bool _playerInRange = false;
    private bool _hasCamera = false;
    private PlacedCamera _placedCamera;
    private AudioSource _audioSource;
    private float _cooldown = 0f;

    public bool HasCamera => _hasCamera;
    public PlacedCamera PlacedCam => _placedCamera;

    private void Start()
    {
        _sr = GetComponent<SpriteRenderer>();

        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _player = playerObj.GetComponent<Player>();

        GetComponent<Collider2D>().isTrigger = true;

        if (_sr != null && normalSprite != null)
            _sr.sprite = normalSprite;
    }

    private void Update()
    {
        if (_player == null) return;
        if (Time.timeScale == 0f) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        if (_cooldown > 0f)
        {
            _cooldown -= Time.deltaTime;
            return;
        }

        if (!_playerInRange) return;
        if (Dresser.AnyDresserOpen) return;
        if (_player.IsInDialogue) return;
        if (_player.IsHiding) return;
        if (PauseMenu.IsGamePaused) return;
        if (TabletPanel.IsOpen) return;

        if (kb[interactKey].wasPressedThisFrame)
        {
            if (_hasCamera)
                TryRemoveCamera();
            else
                TryPlaceCamera();

            _cooldown = 0.3f;
        }
    }

    private void TryPlaceCamera()
    {
        if (_player == null) return;

        ItemData selected = _player.GetCurrentSelectedItem();
        if (selected == null || !selected.isCamera) return;

        int slotIndex = -1;
        for (int i = 0; i < _player.InventorySize; i++)
        {
            if (_player.GetInventorySlot(i) == selected)
            {
                slotIndex = i;
                break;
            }
        }
        if (slotIndex < 0) return;

        _player.RemoveItemFromInventory(slotIndex);

        _placedCamera = gameObject.AddComponent<PlacedCamera>();
        _placedCamera.cameraItemData = selected;
        _placedCamera.parentSlot = this;
        _placedCamera.SetupCamera(slotName, cameraViewPoint, cameraSize, maxLookDistance);

        _hasCamera = true;

        if (_sr != null && withCameraSprite != null)
            _sr.sprite = withCameraSprite;

        if (CameraManager.Instance != null)
            CameraManager.Instance.RegisterCamera(_placedCamera);

        PlaySound(placeCameraSound);
    }

    private void TryRemoveCamera()
    {
        if (_placedCamera == null) return;

        if (!_player.HasFreeSlot())
        {
            Debug.Log("Инвентарь полон!");
            return;
        }

        ItemData data = _placedCamera.ExtractCamera();

        _placedCamera = null;
        _hasCamera = false;

        if (data != null)
            _player.AddItemToInventory(data);

        PlaySound(removeCameraSound);
    }

    public void OnCameraRemoved()
    {
        _hasCamera = false;
        _placedCamera = null;

        if (_sr != null && normalSprite != null)
            _sr.sprite = normalSprite;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audioSource != null)
            _audioSource.PlayOneShot(clip);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            _playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            _playerInRange = false;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 camPos = cameraViewPoint != null
            ? cameraViewPoint.position
            : transform.position + cameraViewOffset;

        Gizmos.color = _hasCamera ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.5f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(camPos, 0.3f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, camPos);

        Gizmos.color = new Color(0, 1, 1, 0.2f);
        Gizmos.DrawWireSphere(camPos, maxLookDistance);
    }
#endif
}