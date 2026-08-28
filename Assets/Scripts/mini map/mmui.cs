using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

/// <summary>
/// UI миникарты. Появляется когда в инвентаре выбран предмет с isMinimap = true.
/// Поддерживает несколько этажей с анимацией смены и туманом для "чужого" этажа.
///
/// НАСТРОЙКА В UNITY:
///  1) Создай Canvas → Panel "MinimapPanel" — вся панель миникарты.
///  2) Внутри Panel:
///     - Image "MapImage"       — спрайт карты текущего этажа
///     - Image "FogImage"       — чёрный/серый спрайт на весь MapImage (для тумана)
///     - Image "PlayerArrow"    — спрайт стрелки/точки игрока
///     - TextMeshProUGUI "FloorLabel" — текст "1F", "2F" и т.д.
///     - Button "PrevFloor"     — стрелка влево (смена этажа)
///     - Button "NextFloor"     — стрелка вправо (смена этажа)
///     (кнопки можно скрыть если этаж один)
///  3) MinimapPanel сделай неактивным по умолчанию.
///  4) Повесь этот скрипт на MinimapPanel и назначь все поля.
///  5) В Player.cs вызывай minimap.OnInventorySelectionChanged(selectedItem)
///     каждый раз, когда игрок меняет выбранный слот инвентаря.
/// </summary>
public class MinimapUI : MonoBehaviour
{
    [Header("UI элементы")]
    [SerializeField] private Image mapImage;
    [SerializeField] private Image fogImage;
    [SerializeField] private RectTransform playerArrow;
    [SerializeField] private TextMeshProUGUI floorLabel;

    [Header("Туман")]
    [SerializeField] private float fogAlphaOnSameFloor = 0f;    // прозрачность тумана на своём этаже
    [SerializeField] private float fogAlphaOnOtherFloor = 0.65f; // прозрачность тумана на чужом этаже

    [Header("Анимация смены этажа")]
    [SerializeField] private float switchDuration = 0.35f;

    [Header("Анимация выезда панели")]
    [Tooltip("Откуда выезжает панель по X (например 300 = справа, -300 = слева)")]
    [SerializeField] private float slideOffsetX = 300f;
    [SerializeField] private float slideDuration = 0.25f;

    [Header("Управление")]
    [SerializeField] private Key prevFloorKey = Key.LeftArrow;
    [SerializeField] private Key nextFloorKey = Key.RightArrow;

    private MinimapData currentMapData;
    private int viewedFloorIndex;
    private bool isVisible;
    private bool isSwitching;
    private bool isMapActive; // true только когда карта реально есть в инвентаре
    private Player player;
    private RectTransform panelRect;
    private Vector2 shownPosition;
    private Coroutine slideCoroutine;

    // Защита от внешнего отключения (например, триггеры в мире)
    private void OnDisable()
    {
        if (Application.isPlaying && isMapActive)
            enabled = true;
    }

    private void Awake()
    {
        player = FindAnyObjectByType<Player>();
        panelRect = GetComponent<RectTransform>();

        // Запоминаем позицию как "показанную" (та, что настроена в редакторе)
        shownPosition = panelRect.anchoredPosition;

        gameObject.SetActive(false);

        if (fogImage != null)
        {
            Color c = fogImage.color;
            c.a = fogAlphaOnSameFloor;
            fogImage.color = c;
        }
    }

    private void Update()
    {
        if (!isVisible || currentMapData == null) return;

        UpdatePlayerArrow();
        UpdateFog();

        if (isSwitching) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool hasMultipleFloors = currentMapData.floors.Count > 1;
        if (!hasMultipleFloors) return;

        if (keyboard[prevFloorKey].wasPressedThisFrame)
            StartCoroutine(SwitchFloor(-1));
        else if (keyboard[nextFloorKey].wasPressedThisFrame)
            StartCoroutine(SwitchFloor(1));
    }

    /// <summary>Вызывается из Player.cs при смене выбранного слота инвентаря.</summary>
    public void OnInventorySelectionChanged(ItemData selectedItem)
    {
        if (selectedItem != null && selectedItem.isMinimap && selectedItem.minimapData != null)
        {
            ShowMap(selectedItem.minimapData);
        }
        else
        {
            HideMap();
        }
    }

    private void HideMap()
    {
        isVisible = false;
        isMapActive = false;
        currentMapData = null;

        // Если объект уже неактивен — корутину запустить нельзя, просто выключаем
        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(false);
            return;
        }

        if (slideCoroutine != null) StopCoroutine(slideCoroutine);
        slideCoroutine = StartCoroutine(SlidePanel(false));
    }

    private void ShowMap(MinimapData data)
    {
        currentMapData = data;
        isVisible = true;
        isMapActive = true;

        viewedFloorIndex = GetFloorIndexByPlayerFloor();

        // Активируем объект ДО запуска корутины
        gameObject.SetActive(true);

        ApplyFloor(viewedFloorIndex);

        if (slideCoroutine != null) StopCoroutine(slideCoroutine);
        slideCoroutine = StartCoroutine(SlidePanel(true));
    }

    private IEnumerator SlidePanel(bool show)
    {
        gameObject.SetActive(true);

        Vector2 hiddenPosition = shownPosition + new Vector2(slideOffsetX, 0f);
        Vector2 from = show ? hiddenPosition : shownPosition;
        Vector2 to = show ? shownPosition : hiddenPosition;

        panelRect.anchoredPosition = from;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            // Плавное замедление в конце
            t = 1f - (1f - t) * (1f - t);
            panelRect.anchoredPosition = Vector2.Lerp(from, to, t);
            yield return null;
        }

        panelRect.anchoredPosition = to;

        if (!show)
            gameObject.SetActive(false);
    }

    private void ApplyFloor(int index)
    {
        if (currentMapData == null || currentMapData.floors.Count == 0) return;

        index = Mathf.Clamp(index, 0, currentMapData.floors.Count - 1);
        var floor = currentMapData.floors[index];

        if (mapImage != null && floor.mapSprite != null)
            mapImage.sprite = floor.mapSprite;

        if (floorLabel != null)
            floorLabel.text = floor.floorName;

        UpdateFog();
    }

    private void UpdatePlayerArrow()
    {
        if (playerArrow == null || player == null || currentMapData == null) return;
        if (currentMapData.floors.Count == 0) return;

        int clampedIndex = Mathf.Clamp(viewedFloorIndex, 0, currentMapData.floors.Count - 1);
        var floor = currentMapData.floors[clampedIndex];

        // Показываем стрелку только если игрок на просматриваемом этаже
        bool playerOnViewedFloor = FloorTracker.CurrentFloorIndex == floor.floorIndex;
        playerArrow.gameObject.SetActive(playerOnViewedFloor);

        if (!playerOnViewedFloor) return;

        // Переводим мировую позицию игрока в позицию на UI карте
        Vector2 worldPos = player.transform.position;
        float tx = Mathf.InverseLerp(floor.worldMinX, floor.worldMaxX, worldPos.x);
        float ty = Mathf.InverseLerp(floor.worldMinY, floor.worldMaxY, worldPos.y);

        // anchoredPosition в пределах RectTransform карты
        Rect mapRect = mapImage.rectTransform.rect;
        float px = (tx - 0.5f) * mapRect.width;
        float py = (ty - 0.5f) * mapRect.height;

        playerArrow.anchoredPosition = new Vector2(px, py);
    }

    private void UpdateFog()
    {
        if (fogImage == null || currentMapData == null) return;
        if (currentMapData.floors.Count == 0) return;

        int clampedIndex = Mathf.Clamp(viewedFloorIndex, 0, currentMapData.floors.Count - 1);
        var floor = currentMapData.floors[clampedIndex];

        bool playerOnViewedFloor = FloorTracker.CurrentFloorIndex == floor.floorIndex;
        float targetAlpha = playerOnViewedFloor ? fogAlphaOnSameFloor : fogAlphaOnOtherFloor;

        Color c = fogImage.color;
        c.a = targetAlpha;
        fogImage.color = c;
    }

    private IEnumerator SwitchFloor(int direction)
    {
        isSwitching = true;

        int targetIndex = Mathf.Clamp(viewedFloorIndex + direction, 0, currentMapData.floors.Count - 1);
        if (targetIndex == viewedFloorIndex) { isSwitching = false; yield break; }

        // Анимация — плавное исчезновение карты
        float elapsed = 0f;
        CanvasGroup cg = mapImage.GetComponent<CanvasGroup>();
        if (cg == null) cg = mapImage.gameObject.AddComponent<CanvasGroup>();

        while (elapsed < switchDuration * 0.5f)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(1f, 0f, elapsed / (switchDuration * 0.5f));
            yield return null;
        }

        cg.alpha = 0f;

        // Меняем этаж
        viewedFloorIndex = targetIndex;
        ApplyFloor(viewedFloorIndex);

        // Плавное появление новой карты
        elapsed = 0f;
        while (elapsed < switchDuration * 0.5f)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(0f, 1f, elapsed / (switchDuration * 0.5f));
            yield return null;
        }

        cg.alpha = 1f;
        isSwitching = false;
    }

    /// <summary>Находит индекс записи floors, соответствующей текущему этажу игрока.</summary>
    private int GetFloorIndexByPlayerFloor()
    {
        if (currentMapData == null) return 0;

        int current = FloorTracker.CurrentFloorIndex;
        for (int i = 0; i < currentMapData.floors.Count; i++)
        {
            if (currentMapData.floors[i].floorIndex == current)
                return i;
        }

        return 0;
    }
}