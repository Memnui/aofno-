using UnityEngine;
using System.Collections.Generic;

public class CameraManager : MonoBehaviour
{
    public static CameraManager Instance { get; private set; }

    private List<PlacedCamera> _activeCameras = new List<PlacedCamera>();

    public List<PlacedCamera> ActiveCameras => _activeCameras;
    public int CameraCount => _activeCameras.Count;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void RegisterCamera(PlacedCamera cam)
    {
        if (cam == null || _activeCameras.Contains(cam)) return;
        _activeCameras.Add(cam);
    }

    public void UnregisterCamera(PlacedCamera cam)
    {
        if (cam == null) return;
        _activeCameras.Remove(cam);
    }

    public PlacedCamera GetCamera(int index)
    {
        if (index < 0 || index >= _activeCameras.Count) return null;
        return _activeCameras[index];
    }

    public void CleanupNulls()
    {
        _activeCameras.RemoveAll(c => c == null);
    }
}