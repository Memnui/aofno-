using UnityEngine;
using System.Collections;

/// <summary>
/// Прямое размытие того, что рендерит камера — через OnRenderImage (классический
/// image-эффект). Ничего не захватывается и не запоминается: каждый кадр камера
/// просто рендерится как обычно, а на выходе этот кадр пропускается через
/// Gaussian-подобный шейдер размытия перед выводом на экран.
///
/// ВАЖНО: OnRenderImage — механизм классического (Built-in) рендер-пайплайна.
/// Если проект на URP, эффект может не сработать без включённого
/// Render Pipeline Compatibility Mode (Project Settings → Graphics →
/// Render Pipeline Globals). Если экран остаётся резким при вызове Show() —
/// скорее всего, дело именно в этом; тогда лучше сделать через
/// ScriptableRendererFeature — напиши, если понадобится.
///
/// НАСТРОЙКА В UNITY:
///  1) Повесь этот компонент прямо на камеру, которая рендерит сцену меню.
///  2) В поле Blur Shader назначь шейдер "Hidden/ScreenBlur".
///  3) Вызывай Show()/Hide() при открытии/закрытии меню.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraBlur : MonoBehaviour
{
    [Header("Шейдер")]
    [SerializeField] private Shader blurShader; // Hidden/ScreenBlur

    [Header("Настройки размытия")]
    [SerializeField] private float maxBlurSize = 6f;
    [SerializeField] private float fadeDuration = 0.3f;

    private Material _blurMaterial;
    private float _currentBlurSize;
    private Coroutine _blurCoroutine;

    private void Awake()
    {
        if (blurShader != null)
            _blurMaterial = new Material(blurShader);
        else
            Debug.LogWarning("[CameraBlur] Blur Shader не назначен — назначь 'Hidden/ScreenBlur' в инспекторе.");
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (_blurMaterial == null || _currentBlurSize <= 0.001f)
        {
            Graphics.Blit(source, destination);
            return;
        }

        _blurMaterial.SetFloat("_BlurSize", _currentBlurSize);
        Graphics.Blit(source, destination, _blurMaterial);
    }

    /// <summary>Плавно включает размытие.</summary>
    public void Show()
    {
        StopBlurRoutine();
        _blurCoroutine = StartCoroutine(AnimateBlur(_currentBlurSize, maxBlurSize));
    }

    /// <summary>Плавно убирает размытие.</summary>
    public void Hide()
    {
        StopBlurRoutine();
        _blurCoroutine = StartCoroutine(AnimateBlur(_currentBlurSize, 0f));
    }

    private IEnumerator AnimateBlur(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            _currentBlurSize = Mathf.Lerp(from, to, t);
            yield return null;
        }
        _currentBlurSize = to;
    }

    private void StopBlurRoutine()
    {
        if (_blurCoroutine != null)
        {
            StopCoroutine(_blurCoroutine);
            _blurCoroutine = null;
        }
    }

    private void OnDestroy()
    {
        if (_blurMaterial != null) Destroy(_blurMaterial);
    }
}