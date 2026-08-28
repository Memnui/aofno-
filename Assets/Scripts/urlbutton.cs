using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(Button))]
public class OpenLimk : MonoBehaviour
{
    public void OpenUrl(string url)
    {
        Application.OpenURL(url);
    }
}