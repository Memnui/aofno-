using UnityEngine;
using UnityEngine.Video;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "TV/Broadcast")]
public class TVBroadcast : ScriptableObject
{
    [System.Serializable]
    public class Slide
    {
        public Sprite image;
        [TextArea(2, 5)] public string text;
    }

    [System.Serializable]
    public class Program
    {
        public string programName;
        public bool isVideo;

        [Header("Для обычного шоу (слайды)")]
        public List<Slide> slides;

        [Header("Для видео-шоу")]
        public VideoClip videoClip;
    }

    [Header("Условия включения")]
    [Range(1, 10)] public int day = 1;
    public int startHour;
    public int endHour;

    [Header("Очередность (Программа -> Видео -> Программа...)")]
    public List<Program> playlist;
}