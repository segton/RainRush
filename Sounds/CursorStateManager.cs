using UnityEngine;
using UnityEngine.SceneManagement;

public class CursorStateManager : MonoBehaviour
{
    public static CursorStateManager Instance;

    [Header("Scene Names")]
    [SerializeField] private string[] menuSceneNames = { "MainMenu", "Menu" };
    [SerializeField] private string[] gameplaySceneNames = { "SampleScene", "PlayScene", "Race" };

    private PauseMenuController pauseMenu;
    private RaceEndScreenUI raceEndScreenUI;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;

        RefreshSceneReferences();
        UpdateCursorState();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        UpdateCursorState();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneReferences();
        UpdateCursorState();
    }

    private void RefreshSceneReferences()
    {
        pauseMenu = FindFirstObjectByType<PauseMenuController>();
        raceEndScreenUI = FindFirstObjectByType<RaceEndScreenUI>();
    }

    private void UpdateCursorState()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (IsSceneInList(sceneName, menuSceneNames))
        {
            ApplyCursor(true);
            return;
        }

        if (IsSceneInList(sceneName, gameplaySceneNames))
        {
            if (raceEndScreenUI != null && raceEndScreenUI.IsShowingResults)
            {
                ApplyCursor(true);
                return;
            }

            if (pauseMenu != null && pauseMenu.IsPaused)
            {
                ApplyCursor(true);
                return;
            }

            ApplyCursor(false);
            return;
        }

        ApplyCursor(true);
    }

    private bool IsSceneInList(string sceneName, string[] sceneList)
    {
        if (sceneList == null)
            return false;

        for (int i = 0; i < sceneList.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(sceneList[i]) && sceneList[i] == sceneName)
                return true;
        }

        return false;
    }

    public void ForceShowCursor()
    {
        ApplyCursor(true);
    }

    public void ForceHideCursor()
    {
        ApplyCursor(false);
    }

    private void ApplyCursor(bool visible)
    {
        Cursor.visible = visible;
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
    }
}