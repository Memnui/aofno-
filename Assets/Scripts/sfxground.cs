using UnityEngine;

public enum SurfaceType
{
    Floor,        // Обычный пол
    Grass,        // Трава
    SqueakyFloor, // Скрипящий пол
    Concrete,     // Бетон
    Wood          // Деревянный пол
}

public class GroundSurface : MonoBehaviour
{
    public SurfaceType surfaceType = SurfaceType.Floor;
}