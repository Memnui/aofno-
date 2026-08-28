using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class OutdoorLadder : MonoBehaviour
{
    [Header("Точки лестницы")]
    [SerializeField] private Transform bottomPoint;
    [SerializeField] private Transform topPoint;

    [Header("Настройки")]
    [Tooltip("За сколько секунд камера проходит весь путь при зажатом F")]
    [SerializeField] private float climbDuration = 1f;

    [Header("Звук")]
    [SerializeField] private AudioClip climbSound;
    [Range(0f, 1f)][SerializeField] private float soundVolume = 1f;

    private bool playerNearby;
    private bool isClimbing;
    private Player playerController;
    private AudioSource audioSource;
    private SmoothCamera2D smoothCamera;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.playOnAwake = false;
        }
        smoothCamera = FindAnyObjectByType<SmoothCamera2D>();
    }

    private void Update()
    {
        if (!playerNearby || playerController == null || isClimbing) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current[Key.F].wasPressedThisFrame)
        {
            bool goingUp = IsPlayerNearBottom();
            StartCoroutine(ClimbRoutine(goingUp));
        }
    }

    private bool IsPlayerNearBottom()
    {
        if (bottomPoint == null || topPoint == null) return true;
        float distToBottom = Vector2.Distance(playerController.transform.position, bottomPoint.position);
        float distToTop = Vector2.Distance(playerController.transform.position, topPoint.position);
        return distToBottom <= distToTop;
    }

    private IEnumerator ClimbRoutine(bool goingUp)
    {
        isClimbing = true;
        playerController.isMovementLocked = true;

        Transform from = goingUp ? bottomPoint : topPoint;
        Transform to = goingUp ? topPoint : bottomPoint;

        if (from == null || to == null)
        {
            playerController.isMovementLocked = false;
            isClimbing = false;
            yield break;
        }

        if (climbSound != null)
            audioSource.PlayOneShot(climbSound, soundVolume);

        // Отцепляем камеру от игрока
        Vector3 camZ = new Vector3(0, 0, smoothCamera != null
            ? smoothCamera.transform.position.z : -10f);

        Vector3 camStart = new Vector3(from.position.x, from.position.y, 0f) + camZ;
        Vector3 camEnd = new Vector3(to.position.x, to.position.y, 0f) + camZ;

        if (smoothCamera != null)
            smoothCamera.SetCameraFreePosition(camStart);

        float elapsed = 0f;
        bool completed = false;

        while (elapsed < climbDuration)
        {
            // Если F отпустили — откатываем камеру обратно
            if (Keyboard.current == null || !Keyboard.current[Key.F].isPressed)
            {
                // Плавно возвращаем камеру назад
                yield return StartCoroutine(RevertCamera(camStart, elapsed / climbDuration));
                break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / climbDuration);
            float smooth = t * t * (3f - 2f * t); // smoothstep

            if (smoothCamera != null)
                smoothCamera.SetCameraFreePosition(Vector3.Lerp(camStart, camEnd, smooth));

            // Дошли до конца
            if (elapsed >= climbDuration)
            {
                completed = true;
                break;
            }

            yield return null;
        }

        if (completed)
        {
            // Телепортируем игрока
            playerController.SetPosition(to.position);
            yield return new WaitForSecondsRealtime(0.05f);
        }

        if (smoothCamera != null)
            smoothCamera.ReturnToPlayer();

        playerController.isMovementLocked = false;
        isClimbing = false;
    }

    // Если F отпустили — камера едет обратно к startPoint пропорционально
    private IEnumerator RevertCamera(Vector3 camStart, float progress)
    {
        if (smoothCamera == null) yield break;

        Vector3 currentPos = smoothCamera.transform.position;
        float revertDuration = progress * climbDuration; // откатываемся за то же время
        float elapsed = 0f;

        while (elapsed < revertDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / revertDuration);
            float smooth = t * t * (3f - 2f * t);
            smoothCamera.SetCameraFreePosition(Vector3.Lerp(currentPos, camStart, smooth));
            yield return null;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = true;
            playerController = collision.GetComponent<Player>();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = false;
            if (isClimbing)
            {
                StopAllCoroutines();
                if (smoothCamera != null) smoothCamera.ReturnToPlayer();
                if (playerController != null) playerController.isMovementLocked = false;
                isClimbing = false;
            }
        }
    }
}