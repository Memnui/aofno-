using UnityEngine;

public class HidingManager : MonoBehaviour
{
    public static HidingManager Instance { get; private set; }

    public bool IsPlayerHiding { get; private set; }
    public HidingSpot CurrentHidingSpot { get; private set; }

    public delegate void HidingStateChanged(bool isHiding);
    public event HidingStateChanged OnHidingStateChanged;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void SetHidingState(bool isHiding, HidingSpot spot = null)
    {
        IsPlayerHiding = isHiding;
        CurrentHidingSpot = spot;
        OnHidingStateChanged?.Invoke(isHiding);
    }
}