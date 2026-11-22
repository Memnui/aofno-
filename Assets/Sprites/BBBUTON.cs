using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ButtonHoverBlink : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Sprite normalSprite;   // обычный спрайт кнопки
    [SerializeField] private Sprite hoverSprite;    // спрайт при наведении
    [SerializeField] private int blinkCount = 3;    // сколько раз мигнуть
    [SerializeField] private float blinkInterval = 0.08f; // время одного состояния мигания

    private Image _image;
    private Coroutine _routine;

    private void Awake()
    {
        _image = GetComponent<Image>();

        if (normalSprite == null)
            normalSprite = _image.sprite;

        _image.sprite = normalSprite;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        StartBlink(hoverSprite);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        StartBlink(normalSprite);
    }

    private void StartBlink(Sprite target)
    {
        if (target == null) return;

        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(BlinkRoutine(target));
    }

    private IEnumerator BlinkRoutine(Sprite target)
    {
        // Мигаем между целевым спрайтом и противоположным
        Sprite other = (target == hoverSprite) ? normalSprite : hoverSprite;

        for (int i = 0; i < blinkCount; i++)
        {
            _image.sprite = target;
            yield return new WaitForSecondsRealtime(blinkInterval);

            _image.sprite = other;
            yield return new WaitForSecondsRealtime(blinkInterval);
        }

        _image.sprite = target;
        _routine = null;
    }
}