using UnityEngine;

using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class LightSwitch : MonoBehaviour
{
    [SerializeField] private Light2D controlledLight;
    [SerializeField] private bool startsOn = true;
    [SerializeField] private Sprite spriteOn;
    [SerializeField] private Sprite spriteOff;
    [SerializeField] private AudioClip soundOn;
    [SerializeField] private AudioClip soundOff;
    [SerializeField] private float soundVolume = 1f;

    private bool isOn;
    private bool playerNearby;
    private float cooldown;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.playOnAwake = false;
        }

        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        isOn = startsOn;
        UpdateLight();
    }

    private void Update()
    {
        if (!playerNearby) return;
        if (cooldown > 0) { cooldown -= Time.deltaTime; return; }

        if (Keyboard.current != null && Keyboard.current[Key.F].wasPressedThisFrame)
        {
            isOn = !isOn;
            UpdateLight();
            cooldown = 0.3f;
        }
    }

    private void UpdateLight()
    {
        if (controlledLight != null)
        {
            controlledLight.enabled = isOn;
        }

        if (spriteRenderer != null)
        {
            if (isOn && spriteOn != null)
                spriteRenderer.sprite = spriteOn;
            else if (!isOn && spriteOff != null)
                spriteRenderer.sprite = spriteOff;
        }

        AudioClip clip = isOn ? soundOn : soundOff;
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, soundVolume);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = false;
        }
    }
}