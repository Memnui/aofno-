using UnityEngine;
using System.Collections;

public class NPCDialogue : MonoBehaviour
{
    [Header("Dialogue Data")]
    public DialogueChain dialogueChain;

    [Header("Visuals")]
    public SpriteRenderer npcSpriteRenderer;
    public Sprite idleSprite;
    public Sprite talkingSprite;

    [Header("Camera Settings")]
    public float dialogueZoomSize = 3.5f;
    [Range(0.1f, 2f)]
    public float smoothTime = 0.5f;
    public Vector3 cameraOffset = new Vector3(0, 0, -10);

    private Player _player;
    private bool _playerInRange;
    private bool _isInDialogue;
    private int _currentStageIndex = 0;
    private bool _hasCompletedAllDialogues;
    private bool _didJustBranch;

    private Camera _mainCamera;
    private float _originalOrthoSize;
    private Transform _cameraTarget;
    private Coroutine _cameraCoroutine;

    private Vector3 _cameraVelocity = Vector3.zero;
    private float _zoomVelocity = 0f;

    public bool IsDialogueActive => _isInDialogue;

    private void Awake()
    {
        _mainCamera = Camera.main;
        if (_mainCamera != null)
        {
            _originalOrthoSize = _mainCamera.orthographicSize;
        }
    }

    private void Update()
    {
        if (_playerInRange && !_isInDialogue && _player != null)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                // ПРОВЕРКА 1: Не закрывается ли диалог
                if (DialogueManager.Instance != null && DialogueManager.Instance.IsClosing())
                    return;

                // ПРОВЕРКА 2: Есть ли что сказать?
                if (CanInteract())
                {
                    StartDialogue();
                }
            }
        }
    }

    // НОВЫЙ МЕТОД: Проверяет, можно ли взаимодействовать с NPC
    private bool CanInteract()
    {
        if (dialogueChain == null) return false;

        // Если диалоги еще не закончились — можно говорить
        if (!_hasCompletedAllDialogues) return true;

        // Если все диалоги пройдены, проверяем наличие финального диалога
        return dialogueChain.finalConversation != null && dialogueChain.finalConversation.Length > 0;
    }

    public void StartDialogue()
    {
        if (dialogueChain == null) return;

        _isInDialogue = true;
        _didJustBranch = false;

        if (_player != null)
            _player.StartDialogueState();

        _cameraTarget = transform;
        _cameraVelocity = Vector3.zero;
        _zoomVelocity = 0f;

        DialogueManager.Instance.StartDialogue(dialogueChain, this);

        if (npcSpriteRenderer != null && talkingSprite != null)
            npcSpriteRenderer.sprite = talkingSprite;

        StopCameraRoutine();
        _cameraCoroutine = StartCoroutine(CameraDialogueLogic());
    }

    public void SetCameraFocus(bool isNPC)
    {
        if (isNPC)
            _cameraTarget = transform;
        else if (_player != null)
            _cameraTarget = _player.transform;
    }

    public void EndDialogue()
    {
        _isInDialogue = false;

        if (_player != null)
            _player.EndDialogueState();

        if (npcSpriteRenderer != null && idleSprite != null)
            npcSpriteRenderer.sprite = idleSprite;

        if (!_didJustBranch) AdvanceDialogue();
        _didJustBranch = false;

        StopCameraRoutine();
        _cameraCoroutine = StartCoroutine(ReturnCameraToPlayer());
    }

    private IEnumerator CameraDialogueLogic()
    {
        while (_isInDialogue)
        {
            if (_mainCamera != null && _cameraTarget != null)
            {
                Vector3 targetPos = _cameraTarget.position + cameraOffset;
                _mainCamera.transform.position = Vector3.SmoothDamp(_mainCamera.transform.position, targetPos, ref _cameraVelocity, smoothTime);
                _mainCamera.orthographicSize = Mathf.SmoothDamp(_mainCamera.orthographicSize, dialogueZoomSize, ref _zoomVelocity, smoothTime);
            }
            yield return null;
        }
    }

    private IEnumerator ReturnCameraToPlayer()
    {
        if (_mainCamera == null) yield break;

        Player targetPlayer = _player;
        if (targetPlayer == null) targetPlayer = Object.FindFirstObjectByType<Player>();
        if (targetPlayer == null) yield break;

        float timer = 0f;
        while (timer < 3f)
        {
            if (targetPlayer == null) break;

            Vector3 backPos = targetPlayer.transform.position + cameraOffset;

            _mainCamera.transform.position = Vector3.SmoothDamp(_mainCamera.transform.position, backPos, ref _cameraVelocity, smoothTime);
            _mainCamera.orthographicSize = Mathf.SmoothDamp(_mainCamera.orthographicSize, _originalOrthoSize, ref _zoomVelocity, smoothTime);

            if (Vector3.Distance(_mainCamera.transform.position, backPos) < 0.05f &&
                Mathf.Abs(_mainCamera.orthographicSize - _originalOrthoSize) < 0.05f) break;

            timer += Time.deltaTime;
            yield return null;
        }

        if (targetPlayer != null && _mainCamera != null)
        {
            _mainCamera.transform.position = targetPlayer.transform.position + cameraOffset;
            _mainCamera.orthographicSize = _originalOrthoSize;
        }
    }

    private void StopCameraRoutine()
    {
        if (_cameraCoroutine != null) StopCoroutine(_cameraCoroutine);
    }

    public DialogueChain.DialogueStage GetCurrentStage()
    {
        if (_hasCompletedAllDialogues || dialogueChain.stages == null || _currentStageIndex >= dialogueChain.stages.Length)
            return null;
        return dialogueChain.stages[_currentStageIndex];
    }

    private void AdvanceDialogue()
    {
        if (_hasCompletedAllDialogues) return;
        DialogueChain.DialogueStage stage = GetCurrentStage();
        if (stage == null || stage.canRepeat) return;
        if (stage.isLastDialogue) { _hasCompletedAllDialogues = true; return; }
        _currentStageIndex++;
        if (_currentStageIndex >= dialogueChain.stages.Length) _hasCompletedAllDialogues = true;
    }

    public void ChangeDialogueChain(DialogueChain newChain)
    {
        dialogueChain = newChain;
        _currentStageIndex = 0;
        _hasCompletedAllDialogues = false;
        _didJustBranch = true;
        EndDialogue();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = true;
            _player = other.GetComponent<Player>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerInRange = false;
        }
    }
}