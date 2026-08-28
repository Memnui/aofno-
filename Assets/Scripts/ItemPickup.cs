using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ItemPickup : MonoBehaviour
{
    public ItemData itemData;

    [HideInInspector] public bool isPickedUp = false;

    private SpriteRenderer _sr;

    private void Start()
    {
        GetComponent<Collider2D>().isTrigger = true;
        UpdateVisuals();
    }

    public void Init(ItemData data)
    {
        itemData = data;
        isPickedUp = false;
        UpdateVisuals();
    }

    public void ResetPickup()
    {
        isPickedUp = false;
    }

    private void OnValidate()
    {
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (_sr == null)
            _sr = GetComponentInParent<SpriteRenderer>();

        if (_sr != null && itemData != null)
        {
            _sr.sprite = itemData.worldSprite != null ? itemData.worldSprite : itemData.icon;
        }
    }
}