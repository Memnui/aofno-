using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class TVManager : MonoBehaviour
{
    public static TVManager Instance;

    private class TVProgress
    {
        public int progIndex = 0;
        public int slideIndex = 0;
        public double videoTime = 0;
        public bool isPowerOn = false; // Сохраняем состояние питания
    }

    [Header("UI элементы")]
    public GameObject tvUIPanel;
    public CanvasGroup mainCanvasGroup;
    public Image slideDisplay;
    public RawImage videoDisplay;
    public TextMeshProUGUI dialogueText;

    [Header("Элементы питания")]
    public CanvasGroup offScreenCanvasGroup; // CanvasGroup на черном Image
    public TextMeshProUGUI powerHintText;

    [Header("Компоненты")]
    public VideoPlayer videoPlayer;

    [Header("Настройки")]
    public float fadeSpeed = 3f;

    private bool _isWatching = false;
    private bool _isPowerOn = false;
    private TVBroadcast _activeBroadcast;
    private int _progIndex = 0;
    private int _slideIndex = 0;

    private Dictionary<TVBroadcast, TVProgress> _broadcastHistory = new Dictionary<TVBroadcast, TVProgress>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (tvUIPanel != null) tvUIPanel.SetActive(false);
        if (mainCanvasGroup != null) mainCanvasGroup.alpha = 0;
    }

    public void StartTV(List<TVBroadcast> availableBroadcasts)
    {
        if (_isWatching) return;

        int currentDay = DayNightSystem.Instance.DaysCount;
        int currentHour = DayNightSystem.Instance.Hours;

        _activeBroadcast = availableBroadcasts.Find(b =>
            b.day == currentDay &&
            currentHour >= b.startHour &&
            currentHour < b.endHour);

        if (_activeBroadcast == null)
        {
            Player p = Object.FindFirstObjectByType<Player>();
            if (p != null) p.EndDialogueState();
            return;
        }

        // ЗАГРУЗКА ИЗ ИСТОРИИ
        if (_broadcastHistory.ContainsKey(_activeBroadcast))
        {
            var progress = _broadcastHistory[_activeBroadcast];
            _progIndex = progress.progIndex;
            _slideIndex = progress.slideIndex;
            _isPowerOn = progress.isPowerOn; // Помним, был ли он включен
        }
        else
        {
            _progIndex = 0;
            _slideIndex = 0;
            _isPowerOn = false; // ПЕРВЫЙ РАЗ ВСЕГДА ВЫКЛЮЧЕН
        }

        this.gameObject.SetActive(true);
        tvUIPanel.SetActive(true);
        _isWatching = true;

        // Настраиваем начальное состояние экрана перед показом панели
        offScreenCanvasGroup.alpha = _isPowerOn ? 0 : 1;
        powerHintText.gameObject.SetActive(!_isPowerOn);

        UpdateContentVisibility();

        StartCoroutine(TogglePanel(true));
    }

    private IEnumerator TogglePanel(bool open)
    {
        float target = open ? 1 : 0;
        while (!Mathf.Approximately(mainCanvasGroup.alpha, target))
        {
            mainCanvasGroup.alpha = Mathf.MoveTowards(mainCanvasGroup.alpha, target, Time.unscaledDeltaTime * fadeSpeed);
            yield return null;
        }

        if (open && _isPowerOn)
        {
            PlayCurrentProgram(true);
        }
        else if (!open)
        {
            SaveCurrentProgress();
            _isWatching = false;
            videoPlayer.Pause();
            tvUIPanel.SetActive(false);

            Player p = Object.FindFirstObjectByType<Player>();
            if (p != null) p.EndDialogueState();
        }
    }

    private void TogglePower()
    {
        _isPowerOn = !_isPowerOn;
        StopAllCoroutines(); // Чтобы не конфликтовать с плавным появлением
        StartCoroutine(AnimatePowerTransition(_isPowerOn));
    }

    private IEnumerator AnimatePowerTransition(bool turningOn)
    {
        if (turningOn)
        {
            // ПЛАВНОЕ ВКЛЮЧЕНИЕ
            powerHintText.gameObject.SetActive(false);
            UpdateContentVisibility();
            PlayCurrentProgram(true);

            while (offScreenCanvasGroup.alpha > 0)
            {
                offScreenCanvasGroup.alpha -= Time.unscaledDeltaTime * fadeSpeed;
                yield return null;
            }
        }
        else
        {
            // ПЛАВНОЕ ВЫКЛЮЧЕНИЕ
            SaveCurrentProgress();
            while (offScreenCanvasGroup.alpha < 1)
            {
                offScreenCanvasGroup.alpha += Time.unscaledDeltaTime * fadeSpeed;
                yield return null;
            }
            videoPlayer.Pause();
            powerHintText.gameObject.SetActive(true);
            UpdateContentVisibility();
        }
    }

    private void UpdateContentVisibility()
    {
        // Скрываем или показываем контент в зависимости от питания
        slideDisplay.gameObject.SetActive(_isPowerOn);
        videoDisplay.gameObject.SetActive(_isPowerOn);
        dialogueText.gameObject.SetActive(_isPowerOn);
    }

    private void SaveCurrentProgress()
    {
        if (_activeBroadcast == null) return;
        if (!_broadcastHistory.ContainsKey(_activeBroadcast))
            _broadcastHistory[_activeBroadcast] = new TVProgress();

        var progress = _broadcastHistory[_activeBroadcast];
        progress.progIndex = _progIndex;
        progress.slideIndex = _slideIndex;
        progress.isPowerOn = _isPowerOn; // СОХРАНЯЕМ СОСТОЯНИЕ ПИТАНИЯ

        if (videoPlayer.isPlaying || videoPlayer.isPaused)
            progress.videoTime = videoPlayer.time;
    }

    private void PlayCurrentProgram(bool resumeVideo = false)
    {
        if (!_isPowerOn || _progIndex >= _activeBroadcast.playlist.Count)
        {
            if (_progIndex >= _activeBroadcast.playlist.Count)
            {
                _broadcastHistory.Remove(_activeBroadcast);
                StartCoroutine(TogglePanel(false));
            }
            return;
        }

        var currentProgram = _activeBroadcast.playlist[_progIndex];

        if (currentProgram.isVideo)
        {
            slideDisplay.gameObject.SetActive(false);
            videoDisplay.gameObject.SetActive(true);
            dialogueText.text = "";

            videoPlayer.clip = currentProgram.videoClip;
            if (resumeVideo && _broadcastHistory.ContainsKey(_activeBroadcast))
                videoPlayer.time = _broadcastHistory[_activeBroadcast].videoTime;

            videoPlayer.Play();
            videoPlayer.loopPointReached += OnVideoFinished;
        }
        else
        {
            slideDisplay.gameObject.SetActive(true);
            videoDisplay.gameObject.SetActive(false);
            UpdateSlideUI();
        }
    }

    private void UpdateSlideUI()
    {
        if (!_isPowerOn) return;
        var currentProgram = _activeBroadcast.playlist[_progIndex];
        if (currentProgram.slides == null || currentProgram.slides.Count == 0) { NextProgram(); return; }

        if (_slideIndex >= currentProgram.slides.Count) _slideIndex = 0;

        var slide = currentProgram.slides[_slideIndex];
        slideDisplay.sprite = slide.image;
        dialogueText.text = slide.text;
    }

    void Update()
    {
        if (!_isWatching) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            TogglePower();
            return;
        }

        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Escape))
        {
            StartCoroutine(TogglePanel(false));
            return;
        }

        if (_isPowerOn && Input.GetKeyDown(KeyCode.E))
        {
            var currentProgram = _activeBroadcast.playlist[_progIndex];
            if (!currentProgram.isVideo)
            {
                _slideIndex++;
                if (_slideIndex < currentProgram.slides.Count) UpdateSlideUI();
                else NextProgram();
            }
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        videoPlayer.loopPointReached -= OnVideoFinished;
        if (_broadcastHistory.ContainsKey(_activeBroadcast))
            _broadcastHistory[_activeBroadcast].videoTime = 0;
        NextProgram();
    }

    private void NextProgram()
    {
        _progIndex++;
        _slideIndex = 0;
        if (_progIndex < _activeBroadcast.playlist.Count) PlayCurrentProgram();
        else { _broadcastHistory.Remove(_activeBroadcast); StartCoroutine(TogglePanel(false)); }
    }
}