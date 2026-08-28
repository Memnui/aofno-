using UnityEngine;
using System.Collections;

public class BirdIndividual : MonoBehaviour
{
    [Header("Настройки полета")]
    public Vector2 flyDirection = new Vector2(1f, 1f);
    public float flySpeed = 5f;
    public float minDelay = 0f;
    public float maxDelay = 0.4f;

    [Header("Настройки исчезновения")]
    public float startFadeAfter = 1.5f; // Через сколько секунд начать исчезать
    public float fadeDuration = 1.0f;   // Длительность самого процесса исчезновения

    private bool _isFlying = false;
    private SpriteRenderer _sr;
    private Animator _anim;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _anim = GetComponent<Animator>();
    }

    public void Scatter()
    {
        if (_isFlying) return;
        // Запуск взлета с задержкой
        StartCoroutine(TakeOffRoutine());
    }

    private IEnumerator TakeOffRoutine()
    {
        yield return new WaitForSeconds(Random.Range(minDelay, maxDelay));

        _isFlying = true;
        if (_anim != null) _anim.SetTrigger("Fly");
        if (_sr != null) _sr.flipX = flyDirection.x > 0;

        // Запускаем корутину плавного исчезновения
        StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator FadeOutRoutine()
    {
        // Ждем указанное время перед началом затухания
        yield return new WaitForSeconds(startFadeAfter);

        float elapsed = 0;
        Color originalColor = _sr.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float newAlpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            _sr.color = new Color(originalColor.r, originalColor.g, originalColor.b, newAlpha);
            yield return null;
        }

        // Когда птица полностью прозрачна — удаляем её
        Destroy(gameObject);
    }

    void Update()
    {
        if (_isFlying)
        {
            // Полет
            transform.Translate(flyDirection.normalized * flySpeed * Time.deltaTime, Space.World);

            // Анимация взмахов (наклон корпуса)
            float flutter = Mathf.Sin(Time.time * 25f) * 5f;
            transform.rotation = Quaternion.Euler(0, 0, flutter);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, (Vector3)flyDirection.normalized * 2f);
    }
}