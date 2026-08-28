using UnityEngine;
using System.Collections.Generic;
[CreateAssetMenu(menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    public string itemId;
    public string displayName;
    public Sprite icon;
    public Sprite worldSprite;
    [Header("Направленные спрайты (необязательно)")]
    [Tooltip("Если заполнены — при выбрасывании предмет покажет спрайт по направлению игрока")]
    public bool hasDirectionalSprites = false;
    public Sprite spriteDown;
    public Sprite spriteDownLeft;
    public Sprite spriteLeft;
    public Sprite spriteUpLeft;
    public Sprite spriteUp;
    public Sprite spriteUpRight;
    public Sprite spriteRight;
    public Sprite spriteDownRight;
    [Header("Player Visuals")]
    public PlayerSprites overridePlayerSprites;
    [Header("Item Type Flags")]
    public bool isBinoculars;
    public bool isCamera;
    public int cameraId;
    public bool isTablet;
    public bool isCrowbar;
    public bool isBoard;
    public bool isBox;
    public bool isChair;
    public bool isFlashlight;
    public bool isTV; // ← НОВОЕ: предмет является телевизором
    public bool isFood; // ← НОВОЕ: предмет можно съесть
    public bool isMinimap;
    [Header("Minimap Settings")]
    public MinimapData minimapData;
    [Header("TV Settings")]
    public List<TVBroadcast> broadcasts; // ← НОВОЕ: список передач для этого ТВ
    [Header("Box Settings")]
    public Sprite boxSprite;
    [Header("Flashlight Settings")]
    public GameObject flashlightPrefab;
    [Header("Cassette Settings")]
    public bool isCassette;
    public AudioClip cassetteTape;
    [Header("Tape Recorder Settings")]
    public bool isTapeRecorder;
    public Sprite emptySprite;
    public Sprite withCassetteSprite;
    public Sprite playingSprite;
    [Header("Food Settings")]
    public float eatDuration = 1f;            // сколько секунд держать F, чтобы съесть
    public float speedBoostMultiplier = 2f;   // во сколько раз ускоряется игрок
    public float speedBoostDuration = 10f;    // на сколько секунд действует буст
    public float staminaRestoreAmount = 0f;   // сколько стамины восстанавливает при поедании (0 = не влияет)
    public AudioClip eatSound;
    [Header("World Settings")]
    public Vector3 worldScale = Vector3.one;
    public GameObject customPrefab;
    // Runtime Data
    [System.NonSerialized] public ItemData insertedCassette;
    [System.NonSerialized] public bool isPlaying;
    [System.NonSerialized] public GameObject worldInstance;
    [System.NonSerialized] public GameObject activeFlashlight;
}