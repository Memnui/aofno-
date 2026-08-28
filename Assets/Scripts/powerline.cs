using UnityEngine;

/// <summary>
/// Декоративный провисающий провод между двумя статичными точками
/// (например, между двумя электростолбами). Та же Verlet-техника, что и
/// PhoneCord, но без игрока — оба конца зафиксированы.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class PowerLineWire : MonoBehaviour
{
    [Header("Точки крепления")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;

    [Header("Параметры провода")]
    [SerializeField] private int segmentCount = 14;
    [SerializeField] private float gravity = 5f;
    [SerializeField, Range(0.9f, 1f)] private float damping = 0.98f;
    [SerializeField] private int constraintIterations = 12;
    [Tooltip("Во сколько раз провод длиннее прямой линии между точками — регулирует величину провиса")]
    [SerializeField] private float slack = 1.15f;

    [Header("Производительность")]
    [Tooltip("Остановить симуляцию после того, как провод осядет — экономит производительность при большом числе проводов")]
    [SerializeField] private bool freezeAfterSettling = true;
    [SerializeField] private float settleTime = 2f;

    private LineRenderer line;
    private Vector2[] points;
    private Vector2[] oldPoints;
    private float segmentLength;
    private float timer;
    private bool settled;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = segmentCount;
        line.useWorldSpace = true;

        float straightDistance = Vector2.Distance(pointA.position, pointB.position);
        segmentLength = (straightDistance * slack) / (segmentCount - 1);

        points = new Vector2[segmentCount];
        oldPoints = new Vector2[segmentCount];

        for (int i = 0; i < segmentCount; i++)
        {
            float t = (float)i / (segmentCount - 1);
            points[i] = Vector2.Lerp(pointA.position, pointB.position, t);
            oldPoints[i] = points[i];
        }
    }

    private void Update()
    {
        if (settled && freezeAfterSettling) return;

        SimulateRope();
        DrawRope();

        if (freezeAfterSettling)
        {
            timer += Time.deltaTime;
            if (timer >= settleTime) settled = true;
        }
    }

    private void SimulateRope()
    {
        for (int i = 1; i < segmentCount - 1; i++)
        {
            Vector2 current = points[i];
            Vector2 velocity = (current - oldPoints[i]) * damping;
            Vector2 next = current + velocity + Vector2.down * (gravity * Time.deltaTime * Time.deltaTime);
            oldPoints[i] = current;
            points[i] = next;
        }

        points[0] = pointA.position;
        points[segmentCount - 1] = pointB.position;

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
        if (pointA == null || pointB == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(pointA.position, pointB.position);
    }
#endif
}