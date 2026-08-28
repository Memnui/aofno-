using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Rendering.Universal;

public class TVController : MonoBehaviour
{
    [Header("Настройки")]
    public VideoPlayer videoPlayer;
    public GameObject screenObject; // Дочерний объект с видео-материалом
    public Light2D screenGlow;      // Свет от телевизора
    public float interactionDistance = 2f;

    private bool _isPlayerNear;
    private bool _isOn = false;
    private Transform _player;

    void Start()
    {
        // Ищем игрока (чтобы работало выключение потом)
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) _player = p.transform;

        // ВКЛЮЧАЕМ СРАЗУ
        TurnOnTV();
    }

    void Update()
    {
        if (_player == null) return;

        // Логика взаимодействия (если захочешь выключить телевизор на F)
        float dist = Vector2.Distance(transform.position, _player.position);
        _isPlayerNear = (dist <= interactionDistance);

        if (_isPlayerNear && Input.GetKeyDown(KeyCode.F))
        {
            if (_isOn) TurnOffTV(); else TurnOnTV();
        }
    }

    public void TurnOnTV()
    {
        _isOn = true;
        if (screenObject != null) screenObject.SetActive(true);
        if (videoPlayer != null) videoPlayer.Play();
        if (screenGlow != null) screenGlow.enabled = true;
    }

    public void TurnOffTV()
    {
        _isOn = false;
        if (videoPlayer != null) videoPlayer.Stop();
        if (screenObject != null) screenObject.SetActive(false);
        if (screenGlow != null) screenGlow.enabled = false;
    }
}