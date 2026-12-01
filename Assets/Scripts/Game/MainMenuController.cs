
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene Settings")]
    public string gameSceneName = "MainGame";

    [Header("Game Mode Buttons")]
    public GameObject playerVsAIButton;
    public GameObject playerVsPlayerButton;

    private bool isModeMenuOpen = false;
    private GameObject playButton;
    private GameObject settingsButton;
    private GameObject quitButton;
    private GameObject modeBackButton;
    private SettingsController settingsController;

    private void Start()
    {
        settingsController = GetComponent<SettingsController>();
        if (settingsController != null)
        {
            playButton = settingsController.playButton;
            settingsButton = settingsController.settingsButton;
            quitButton = settingsController.quitButton;
        }

        MainMenuVisualController visual = GetComponent<MainMenuVisualController>();
        if (visual == null)
            visual = gameObject.AddComponent<MainMenuVisualController>();

        modeBackButton = visual.SetupMenu(this, settingsController);

        // Sembunyikan pilihan mode saat Main Menu dibuka
        HideGameModes();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsController != null && settingsController.IsSettingsOpen())
                settingsController.CloseSettings();
            else if (isModeMenuOpen)
                HideGameModes();
        }
    }

    public void ToggleGameModes()
    {
        if (isModeMenuOpen)
            HideGameModes();
        else
            ShowGameModes();
    }

    public void ShowGameModes()
    {
        isModeMenuOpen = true;

        SetMainButtonsActive(false);

        if (playerVsAIButton != null)
            playerVsAIButton.SetActive(true);

        if (playerVsPlayerButton != null)
            playerVsPlayerButton.SetActive(true);

        if (modeBackButton != null)
            modeBackButton.SetActive(true);

        Debug.Log("Pilihan Game Mode dibuka.");
    }

    public void HideGameModes()
    {
        isModeMenuOpen = false;

        if (playerVsAIButton != null)
            playerVsAIButton.SetActive(false);

        if (playerVsPlayerButton != null)
            playerVsPlayerButton.SetActive(false);

        if (modeBackButton != null)
            modeBackButton.SetActive(false);

        SetMainButtonsActive(true);
    }

    private void SetMainButtonsActive(bool active)
    {
        if (playButton != null)
            playButton.SetActive(active);

        if (settingsButton != null)
            settingsButton.SetActive(active);

        if (quitButton != null)
            quitButton.SetActive(active);
    }

    public void PlayAsAI()
    {
        GameSettings.gameMode = GameMode.PlayerVsAI;

        Debug.Log("Mode dipilih: Player vs AI");

        LoadGame();
    }

    public void PlayAsPlayer()
    {
        GameSettings.gameMode = GameMode.PlayerVsPlayer;

        Debug.Log("Mode dipilih: Player vs Player");

        LoadGame();
    }

    private void LoadGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Debug.Log("Keluar dari Air Hockey 2D.");
        Application.Quit();
    }
}
