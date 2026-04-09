using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PauseMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Settings UI")]
    [SerializeField] private AudioSettingsUI audioSettingsUI;

    [Header("Input System")]
    [SerializeField] private InputActionReference pauseAction;

    [Header("Availability")]
    [SerializeField] private bool allowPauseMenu = true;

    [Header("Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isPaused;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        if (mainPanel != null)
            mainPanel.SetActive(true);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (pauseAction != null && pauseAction.action != null)
        {
            pauseAction.action.Enable();
            pauseAction.action.performed += OnPausePerformed;
        }
    }

    private void OnDisable()
    {
        if (pauseAction != null && pauseAction.action != null)
        {
            pauseAction.action.performed -= OnPausePerformed;
            pauseAction.action.Disable();
        }

        if (isPaused)
            ResumeGame();
    }

    private void OnPausePerformed(InputAction.CallbackContext context)
    {
        if (!allowPauseMenu)
            return;

        if (isPaused)
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
                OpenMainPanel();
            else
                ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.ResumeMusicFromMenu();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void PauseGame()
    {
        if (isPaused)
            return;

        isPaused = true;

        if (pauseRoot != null)
            pauseRoot.SetActive(true);

        OpenMainPanel();
        Time.timeScale = 0f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PauseMusicForMenu();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!isPaused)
            return;

        isPaused = false;

        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        Time.timeScale = 1f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.ResumeMusicFromMenu();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenSettingsPanel()
    {
        if (mainPanel != null)
            mainPanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        if (audioSettingsUI != null)
            audioSettingsUI.RefreshFromAudioManager();
    }

    public void OpenMainPanel()
    {
        if (mainPanel != null)
            mainPanel.SetActive(true);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    public void ReturnFromSettings()
    {
        OpenMainPanel();
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.ResumeMusicFromMenu();

        if (CursorStateManager.Instance != null)
            CursorStateManager.Instance.ForceShowCursor();
        else
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }
}