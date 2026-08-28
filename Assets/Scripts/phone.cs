using UnityEngine;

/// <summary>
/// Провод трубки: физическая Verlet-верёвка между будкой и спрайтом трубки
/// у игрока. Жёстко ограничивает игрока радиусом maxLength — дальше пройти
/// нельзя, без оттягивания.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class PhoneCord : MonoBehaviour
{
    [Header("Точки крепления")]
    [SerializeField] private Transform anchorPoint;   // точка на будке, откуда идёт провод
    private Transform player;                          // для расчёта радиуса ограничения
    private Transform holdPoint;                       // спрайт трубки у головы игрока — сюда цепляется провод

    [Header("Параметры провода")]
    [SerializeField] private float maxLength = 4f;
    [SerializeField] private int segmentCount = 18;
    [SerializeField] private float gravity = 6f;
    [SerializeField, Range(0.9f, 1f)] private float damping = 0.98f;
    [SerializeField] private int constraintIterations = 12;

    private LineRenderer line;
    private Vector2[] points;
    private Vector2[] oldPoints;
    private float segmentLength;

    public bool IsActive { get; private set; }

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = segmentCount;
        line.useWorldSpace = true;
        line.enabled = false;

        segmentLength = maxLength / (segmentCount - 1);
    }

    /// <summary>
    /// Вызывать при поднятии трубки.
    /// playerBody — сам игрок (для ограничения радиуса хождения).
    /// phoneHoldPoint — точка у головы игрока, куда визуально цепляется провод (спрайт трубки).
    /// </summary>
    public void PickUp(Transform playerBody, Transform phoneHoldPoint)
    {
        player = playerBody;
        holdPoint = phoneHoldPoint;
        IsActive = true;
        line.enabled = true;

        points = new Vector2[segmentCount];
        oldPoints = new Vector2[segmentCount];

        Vector2 start = anchorPoint.position;
        Vector2 end = holdPoint.position;
        for (int i = 0; i < segmentCount; i++)
        {
            float t = (float)i / (segmentCount - 1);
            points[i] = Vector2.Lerp(start, end, t);
            oldPoints[i] = points[i];
        }
    }

    /// <summary>Вызывать, когда игрок кладёт трубку обратно.</summary>
    public void HangUp()
    {
        IsActive = false;
        line.enabled = false;
        player = null;
        holdPoint = null;
    }

    private void FixedUpdate()
    {
        if (!IsActive) return;

        // Ограничение синхронизировано с физикой (а не с рендером), иначе
        // на высоком FPS коррекция вызывается чаще, чем Rigidbody2D реально
        // двигается, и забивает движение игрока.
        ConstrainPlayerDistance();
    }

    private void Update()
    {
        if (!IsActive) return;

        SimulateRope();
        DrawRope();
    }

    private void ConstrainPlayerDistance()
    {
        Vector2 anchor = anchorPoint.position;
        Vector2 playerPos = player.position;
        float distance = Vector2.Distance(anchor, playerPos);

        if (distance <= maxLength) return;

        // Жёсткий клэмп — дальше maxLength пройти нельзя, без оттягивания.
        Vector2 dir = (playerPos - anchor).normalized;
        Vector2 clamped = anchor + dir * maxLength;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.MovePosition(clamped);
        else
            player.position = clamped;
    }

    private void SimulateRope()
    {
        // Verlet-интеграция для внутренних точек (концы фиксированы отдельно)
        for (int i = 1; i < segmentCount - 1; i++)
        {
            Vector2 current = points[i];
            Vector2 velocity = (current - oldPoints[i]) * damping;
            Vector2 next = current + velocity + Vector2.down * (gravity * Time.deltaTime * Time.deltaTime);
            oldPoints[i] = current;
            points[i] = next;
        }

        points[0] = anchorPoint.position;
        points[segmentCount - 1] = holdPoint.position;

        // Решаем constraint'ы длины сегментов несколько итераций подряд
        for (int iter = 0; iter < constraintIterations; iter++)
        {
            for (int i = 0; i < segmentCount - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                Vector2 delta = b - a;
                float dist = delta.magnitude;
                if (dist < 0.0001f) continue;

                float diff = (dist - segmentLength) / dist;
                bool aFixed = i == 0;
                bool bFixed = i + 1 == segmentCount - 1;

                if (aFixed && bFixed) continue;

                if (aFixed) b -= delta * diff;
                else if (bFixed) a += delta * diff;
                else
                {
                    a += delta * diff * 0.5f;
                    b -= delta * diff * 0.5f;
                }

                points[i] = a;
                points[i + 1] = b;
            }
        }
    }

    private void DrawRope()
    {
        for (int i = 0; i < segmentCount; i++)
            line.SetPosition(i, points[i]);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (anchorPoint == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(anchorPoint.position, 0.1f);
        Gizmos.DrawWireSphere(anchorPoint.position, maxLength);
    }
#endif
}