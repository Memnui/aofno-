/// <summary>
/// Простое статичное хранилище текущего этажа игрока.
/// FloorZone пишет сюда, MinimapUI читает отсюда.
/// Не MonoBehaviour — не нужно вешать на объект.
/// </summary>
public static class FloorTracker
{
    public static int CurrentFloorIndex { get; set; } = 0;
}