using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;

public class NotepadOpener : MonoBehaviour
{
   
    [Header("Сообщение")]
    [TextArea(5, 20)]
    public string noteText = "Дорогой дневник,\n\nСегодня я нашёл странную вещь...\n\nНе могу объяснить что это.";

    [Header("Имя файла")]
    public string fileName = "note.txt";



    public void OpenNotepad()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        string path = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(path, noteText, System.Text.Encoding.UTF8);
        System.Diagnostics.Process.Start("notepad.exe", path);
#else
        Debug.LogWarning("NotepadOpener: Работает только на Windows!");
#endif
    }
}