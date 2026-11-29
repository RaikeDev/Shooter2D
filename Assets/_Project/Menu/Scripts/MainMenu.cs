using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Главное меню: продолжение с чек-поинта, новая игра, экран управления и выход.
/// Сцену собирает Tools → Dead Sibiria → Собрать главное меню.
/// </summary>
public class MainMenu : MonoBehaviour
{
    private const string SavedSceneKey = "SavedScene";

    [Header("Сцены")]
    [Tooltip("Точное имя первой сцены игры; сцена должна быть в Build Profiles")]
    [SerializeField] private string firstSceneName = "Level_01";

    [Header("Интерфейс")]
    [SerializeField] private Button continueButton;
    [SerializeField] private GameObject controlsPanel;

    private void Start()
    {
        // Без сохранения кнопка "Продолжить" неактивна
        if (continueButton != null)
            continueButton.interactable = PlayerPrefs.HasKey(SavedSceneKey);

        if (controlsPanel != null)
            controlsPanel.SetActive(false);
    }

    public void OnContinue()
    {
        if (PlayerPrefs.HasKey(SavedSceneKey))
            SceneManager.LoadScene(PlayerPrefs.GetString(SavedSceneKey));
    }

    public void OnNewGame()
    {
        PlayerPrefs.DeleteKey(SavedSceneKey);
        SceneManager.LoadScene(firstSceneName);
    }

    public void OnOpenControls()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(true);
    }

    public void OnCloseControls()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(false);
    }

    public void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Вызывай на чек-поинте в комнате с ультрафиолетом: MainMenu.SaveCheckpoint();
    /// </summary>
    public static void SaveCheckpoint()
    {
        PlayerPrefs.SetString(SavedSceneKey, SceneManager.GetActiveScene().name);
        PlayerPrefs.Save();
    }
}
