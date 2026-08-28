using UnityEngine;

public class SurveillanceHUD : MonoBehaviour
{
    [Header("Визуал")]
    [SerializeField] private SpriteRenderer recIcon;
    [SerializeField] private TextMesh timeText;
    [SerializeField] private float recBlinkSpeed = 2f;

    private float _blinkTimer;
    private bool _recVisible = true;

    private void Update()
    {
        if (recIcon != null)
        {
            _blinkTimer += Time.deltaTime;
            if (_blinkTimer >= 1f / recBlinkSpeed)
            {
                _blinkTimer = 0f;
                _recVisible = !_recVisible;
                recIcon.enabled = _recVisible;
            }
        }

        if (timeText != null)
        {
            System.DateTime now = System.DateTime.Now;
            timeText.text = now.ToString("HH:mm:ss");
        }
    }
}