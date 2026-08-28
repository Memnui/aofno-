using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class IndoorDoor : MonoBehaviour
{
    [Header("Спрайты")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;

    [Header("Коллайдеры")]
    [SerializeField] private Collider2D doorBlocker;
    [SerializeField] private Collider2D safeZone;
    [Tooltip("Маленький триггер со стороны комнаты A")]
    [SerializeField] private Collider2D sideATrigger;
    [Tooltip("Маленький триггер со стороны комнаты B")]
    [SerializeField] private Collider2D sideBTrigger;

    [Header("Комнаты")]
    [SerializeField] private RoomFog roomA;
    [SerializeField] private RoomFog roomB;

    [Header("Звуки")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private float soundVolume = 1f;

    [Header("Настройки")]
    [SerializeField] private bool startsOpen = false;
    [SerializeField] private float autoCloseDelay = 0.3f;

    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;
    private bool isOpen;
    private bool playerNearby;
    private float cooldown;
    private Player playerController;
    private bool waitingForPassThrough;
    private bool playerInSafeZone;
    private bool playerOnSideA = true;
    private bool playerOnSideB = false;
    private float roomSwitchCooldown = 0f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
        }
        if (doorBlocker == null)
            doorBlocker = GetComponent<Collider2D>();

        if (sideATrigger != null) sideATrigger.isTrigger = true;
        if (sideBTrigger != null) sideBTrigger.isTrigger = true;
        if (safeZone != null) safeZone.isTrigger = true;
    }

    private void Start()
    {
        isOpen = startsOpen;
        UpdateDoorVisuals();
    }

    private void Update()
    {
        if (!playerNearby || playerController == null) return;
        if (cooldown > 0) { cooldown -= Time.deltaTime; return; }
        if (roomSwitchCooldown > 0) roomSwitchCooldown -= Time.deltaTime;

        if (Keyboard.current != null && Keyboard.current[Key.F].wasPressedThisFrame)
        {
            isOpen = !isOpen;
            waitingForPassThrough = isOpen;
            UpdateDoorVisuals();
            cooldown = 0.3f;
        }

        // Игрок прошёл на другую сторону
        if (waitingForPassThrough && roomSwitchCooldown <= 0f)
        {
            // Если игрок был на A и теперь касается B — прошёл
            if (playerOnSideA && IsPlayerTouching(sideBTrigger))
            {
                waitingForPassThrough = false;
                roomSwitchCooldown = 0.2f;
                NotifyRooms(fromA: true);
                StartCoroutine(AutoCloseDoor());
            }
            // Если игрок был на B и теперь касается A — прошёл обратно
            else if (playerOnSideB && IsPlayerTouching(sideATrigger))
            {
                waitingForPassThrough = false;
                roomSwitchCooldown = 0.2f;
                NotifyRooms(fromA: false);
                StartCoroutine(AutoCloseDoor());
            }
        }
    }

    private bool IsPlayerTouching(Collider2D trigger)
    {
        if (trigger == null || playerController == null) return false;
        return trigger.bounds.Contains(playerController.transform.position);
    }

    private void NotifyRooms(bool fromA)
    {
        if (roomA == null || roomB == null) return;
        if (fromA) { roomA.Hide(); roomB.Show(); }
        else { roomB.Hide(); roomA.Show(); }
    }

    private void UpdateDoorVisuals()
    {
        if (spriteRenderer != null)
            spriteRenderer.sprite = isOpen ? openSprite : closedSprite;
        if (doorBlocker != null)
            doorBlocker.enabled = !isOpen;
        AudioClip clip = isOpen ? openSound : closeSound;
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip, soundVolume);
    }

    private IEnumerator AutoCloseDoor()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        if (playerInSafeZone) yield break;
        if (isOpen) { isOpen = false; UpdateDoorVisuals(); }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        if (safeZone != null && collision == safeZone) { playerInSafeZone = true; return; }

        // Определяем через какой боковой триггер вошёл игрок
        if (sideATrigger != null && collision == sideATrigger)
        {
            playerOnSideA = true; playerOnSideB = false; return;
        }
        if (sideBTrigger != null && collision == sideBTrigger)
        {
            playerOnSideB = true; playerOnSideA = false; return;
        }

        // Основная зона взаимодействия
        playerNearby = true;
        playerController = collision.GetComponent<Player>();
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        if (safeZone != null && collision == safeZone) { playerInSafeZone = false; return; }
        if (sideATrigger != null && collision == sideATrigger) { playerOnSideA = false; return; }
        if (sideBTrigger != null && collision == sideBTrigger) { playerOnSideB = false; return; }
        playerNearby = false;
    }
}