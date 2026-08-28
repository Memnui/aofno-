using UnityEngine;
[CreateAssetMenu(fileName = "PlayerSprites", menuName = "Inventory/Player Sprites Collection")]
public class PlayerSprites : ScriptableObject
{
    [Header("Walk Sprites")]
    public Sprite walkRight;
    public Sprite walkLeft;
    public Sprite walkUp;
    public Sprite walkDown;
    public Sprite walkUpRight;
    public Sprite walkUpLeft;
    public Sprite walkDownRight;
    public Sprite walkDownLeft;
    [Header("Run Sprites")]
    public Sprite runRight;
    public Sprite runLeft;
    public Sprite runUp;
    public Sprite runDown;
    public Sprite runUpRight;
    public Sprite runUpLeft;
    public Sprite runDownRight;
    public Sprite runDownLeft;
    [Header("Crouch Sprites")]
    public Sprite crouchRight;
    public Sprite crouchLeft;
    public Sprite crouchUp;
    public Sprite crouchDown;
    public Sprite crouchUpRight;
    public Sprite crouchUpLeft;
    public Sprite crouchDownRight;
    public Sprite crouchDownLeft;
}