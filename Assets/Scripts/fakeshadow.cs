using UnityEngine;

public class FakeShadow : MonoBehaviour
{
    [Tooltip("Базовый масштаб X (ширина тени)")]
    [SerializeField] private float baseScaleX = 0.6f;
    [Tooltip("Сглаживание движения тени")]
    [SerializeField] private float smoothSpeed = 8f;

    private SpriteRenderer sr;
    private Vector3 targetScale;
    private Vector3 targetPos;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        var ctrl = DayNightShadowController.Instance;
        if (ctrl == null) return;

        // Позиция тени — смещение от родителя
        targetPos = new Vector3(ctrl.ShadowOffsetX, ctrl.ShadowOffsetY, 0f);

        // Масштаб — X фиксированный, Y зависит от времени
        targetScale = new Vector3(baseScaleX, ctrl.ShadowScaleY, 1f);

        // Плавное применение
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, smoothSpeed * Time.deltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, smoothSpeed * Time.deltaTime);

        // Прозрачность
        if (sr != null)
        {
            Color c = sr.color;
            c.a = Mathf.Lerp(c.a, ctrl.ShadowAlpha, smoothSpeed * Time.deltaTime);
            sr.color = c;
        }
    }
}