using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Кнопка "Выйти из игры" с подтверждением и музыкальным переключением.
/// </summary>
public class QuitGameButton : MonoBehaviour
{
    [SerializeField] private Button quitButton;
    [SerializeField] private string confirmMessage = "Вы точно хотите выйти из игры?";

    [Header("Музыка")]
    [SerializeField] private AudioSource bgmSource;          // источник основной музыки (та, что уже играет)
    [SerializeField] private AudioSource dialogMusicSource;  // отдельный AudioSource для музыки окна (Loop = true)
    [SerializeField] private AudioClip dialogMusic;          // песня, которая играет в окне выхода
    [SerializeField] private AudioSource sfxSource;          // отдельный AudioSource для "микро звука"
    [SerializeField] private AudioClip switchSound;          // короткий звук переключения

    private Coroutine transitionRoutine;
    private bool isDialogOpen;

    private void Awake()
    {
        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(RequestQuit);
        }
    }

    public void RequestQuit()
    {
        if (ConfirmationDialog.Instance == null)
        {
            DoQuit();
            return;
        }

        if (isDialogOpen) return;
        isDialogOpen = true;

        // Окно открылось: основная музыка сразу встает на паузу, звук, потом музыка окна
        StopTransition();
        transitionRoutine = StartCoroutine(OpenDialogMusicRoutine());

        ConfirmationDialog.Instance.Show(
            confirmMessage,
            onConfirm: DoQuit,
            onCancel: OnQuitCancelled
        );
    }

    private void OnQuitCancelled()
    {
        isDialogOpen = false;

        // Окно закрыто без выхода: останавливаем музыку окна, звук, возвращаем основную музыку
        StopTransition();
        transitionRoutine = StartCoroutine(CloseDialogMusicRoutine());
    }

    private IEnumerator OpenDialogMusicRoutine()
    {
        bgmSource.Pause();                       // резко останавливаем основную музыку (позиция сохраняется)
        dialogMusicSource.Stop();

        if (switchSound != null)
        {
            sfxSource.PlayOneShot(switchSound);
            yield return new WaitForSeconds(switchSound.length);
        }

        if (dialogMusic != null)
        {
            dialogMusicSource.clip = dialogMusic;
            dialogMusicSource.Play();
        }

        transitionRoutine = null;
    }

    private IEnumerator CloseDialogMusicRoutine()
    {
        dialogMusicSource.Stop();                // резко останавливаем музыку окна

        if (switchSound != null)
        {
            sfxSource.PlayOneShot(switchSound);
            yield return new WaitForSeconds(switchSound.length);
        }

        bgmSource.UnPause();                     // продолжаем основную музыку с того же места

        transitionRoutine = null;
    }

    private void StopTransition()
    {
        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }
    }

    private void DoQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}