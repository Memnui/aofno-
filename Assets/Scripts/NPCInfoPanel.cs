using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CanvasGroup))]
public class NPCInfoPanel : MonoBehaviour
{
    public static NPCInfoPanel Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text factsText;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private string unknownValue = "???";

    [Header("Наведение")]
    [SerializeField] private LayerMask npcLayer;

    [Header("Отладка")]
    [Tooltip("Писать в Console при наведении и обновлении текста.")]
    [SerializeField] private bool debugLogs = true;

    private CanvasGroup _canvasGroup;
    private Camera _cam;
    private NPCProfile _current;
    private Coroutine _fadeRoutine;

    private void Awake()
    {
        Instance = this;
        _canvasGroup = GetComponent<CanvasGroup>();
        _cam = Camera.main;

        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;

        if (_cam == null && debugLogs)
            Debug.LogWarning("[NPCInfoPanel] Camera.main не найдена. Проверьте тег MainCamera.");
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Mouse.current == null || _cam == null) return;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = _cam.ScreenToWorldPoint(
            new Vector3(screenPos.x, screenPos.y, -_cam.transform.position.z));

        NPCProfile hovered = null;

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (!overUI)
        {
            Collider2D hit = Physics2D.OverlapPoint(worldPos, npcLayer);
            if (hit != null)
            {
                hovered = hit.GetComponent<NPCProfile>();
                if (debugLogs && hovered == null)
                    Debug.Log($"[NPCInfoPanel] Попадание в '{hit.name}', но на нём нет NPCProfile.");
            }
        }

        if (hovered == _current) return;

        if (hovered != null) Show(hovered);
        else Hide();
    }

    private void Show(NPCProfile npc)
    {
        if (debugLogs) Debug.Log($"[NPCInfoPanel] Show: '{npc.NpcId}'");

        if (_current != null) _current.FactRevealed -= OnFactRevealed;

        _current = npc;
        _current.FactRevealed += OnFactRevealed;

        Refresh();
        FadeTo(1f);
    }

    private void Hide()
    {
        if (_current != null) _current.FactRevealed -= OnFactRevealed;
        _current = null;

        FadeTo(0f);
    }

    private void OnFactRevealed(NPCProfile npc, string key)
    {
        if (debugLogs) Debug.Log($"[NPCInfoPanel] Получено открытие '{key}' у '{npc.NpcId}'");

        if (npc == _current) Refresh();
    }

    private void Refresh()
    {
        if (_current == null) return;

        if (debugLogs)
            Debug.Log($"[NPCInfoPanel] Refresh '{_current.NpcId}', factsText назначен: {factsText != null}");

        if (titleText != null)
            titleText.text = "Данные о жителе";

        if (factsText == null) return;

        StringBuilder sb = new StringBuilder();
        foreach (var fact in _current.Facts)
        {
            string value = fact.known ? fact.value : unknownValue;

            // Найденные в диалоге факты выделяем жирным
            if (fact.known && fact.highlighted)
                value = $"<b>{value}</b>";

            sb.AppendLine($"{fact.label}: {value}");
        }

        factsText.text = sb.ToString();
    }

    private void FadeTo(float target)
    {
        if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
        _fadeRoutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        float start = _canvasGroup.alpha;
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }

        _canvasGroup.alpha = target;
        _fadeRoutine = null;
    }
}