using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject — данные одной миникарты.
/// Один ассет = одна локация (дом, улица и т.д.)
/// Может содержать несколько этажей.
///
/// НАСТРОЙКА:
///  1) Assets → Create → Minimap → Minimap Data
///  2) Добавь записи в Floors — по одной на каждый этаж/уровень.
///  3) В каждой записи укажи спрайт карты и границы реального пространства
///     (минимальный и максимальный X/Y той территории в сцене).
///  4) Привяжи этот ассет к MinimapItem (в ItemData).
/// </summary>
[CreateAssetMenu(menuName = "Minimap/Minimap Data")]
public class MinimapData : ScriptableObject
{
    [System.Serializable]
    public class FloorData
    {
        [Tooltip("Название этажа (1F, 2F, Улица и т.п.) — отображается на UI")]
        public string floorName = "1F";

        [Tooltip("Спрайт карты этого этажа")]
        public Sprite mapSprite;

        [Tooltip("Минимальный X реального пространства этого этажа в сцене")]
        public float worldMinX = -10f;
        [Tooltip("Максимальный X реального пространства этого этажа в сцене")]
        public float worldMaxX = 10f;
        [Tooltip("Минимальный Y реального пространства этого этажа в сцене")]
        public float worldMinY = -10f;
        [Tooltip("Максимальный Y реального пространства этого этажа в сцене")]
        public float worldMaxY = 10f;

        [Tooltip("Индекс этажа (0 = первый, 1 = второй и т.д.) — должен совпадать с floorIndex на FloorZone")]
        public int floorIndex = 0;
    }

    public List<FloorData> floors = new List<FloorData>();
}