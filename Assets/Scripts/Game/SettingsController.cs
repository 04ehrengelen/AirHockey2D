using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsController : MonoBehaviour
{
    [Header("Panel References")]
    public GameObject settingsPanel;

    [Header("Main Menu References")]
    public GameObject titleText;
    public GameObject playButton;
    public GameObject settingsButton;
    public GameObject quitButton;
    public GameObject playerVsAIButton;
    public GameObject playerVsPlayerButton;

    [Header("Sensitivity Settings")]
    public Slider sensitivitySlider;
    public TMP_Text sensitivityValueText;

    [Header("AI Difficulty Settings")]
    public TMP_Dropdown difficultyDropdown;

    private void Start()
    {
        settingsPanel.SetActive(false);

        if (sensitivitySlider != null)
        {
            sensitivitySlider.value = GameSettings.sensitivity;
            SetSensitivity(sensitivitySlider.value);
        }

        if (difficultyDropdown != null)
        {
            difficultyDropdown.value = GameSettings.difficulty;
            SetDifficulty(GameSettings.difficulty);
            difficultyDropdown.onValueChanged.AddListener(SetDifficulty);
        }
    }

    private GameObject menuCard;
    private GameObject menuSubtitle;

    public bool IsSettingsOpen()
    {
        return settingsPanel != null && settingsPanel.activeSelf;
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        CacheDecorElements();

        if (titleText != null) titleText.SetActive(false);
        if (menuSubtitle != null) menuSubtitle.SetActive(false);
        if (menuCard != null) menuCard.SetActive(false);
        if (playButton != null) playButton.SetActive(false);
        if (settingsButton != null) settingsButton.SetActive(false);
        if (quitButton != null) quitButton.SetActive(false);
        if (playerVsAIButton != null) playerVsAIButton.SetActive(false);
        if (playerVsPlayerButton != null) playerVsPlayerButton.SetActive(false);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        CacheDecorElements();

        if (titleText != null) titleText.SetActive(true);
        if (menuSubtitle != null) menuSubtitle.SetActive(true);
        if (menuCard != null) menuCard.SetActive(true);

        MainMenuController menuController = GetComponent<MainMenuController>();
        if (menuController != null)
        {
            menuController.HideGameModes();
        }
        else
        {
            if (playButton != null) playButton.SetActive(true);
            if (settingsButton != null) settingsButton.SetActive(true);
            if (quitButton != null) quitButton.SetActive(true);
            if (playerVsAIButton != null) playerVsAIButton.SetActive(false);
            if (playerVsPlayerButton != null) playerVsPlayerButton.SetActive(false);
        }
    }

    private void CacheDecorElements()
    {
        if (titleText == null || titleText.transform.parent == null)
            return;

        Transform canvasTransform = titleText.transform.parent;
        if (menuCard == null)
        {
            Transform found = canvasTransform.Find("MenuBackdropCard");
            if (found != null) menuCard = found.gameObject;
        }
        if (menuSubtitle == null)
        {
            Transform found = canvasTransform.Find("MenuSubtitle");
            if (found != null) menuSubtitle = found.gameObject;
        }
    }

    public void SetSensitivity(float value)
    {
        GameSettings.sensitivity = value;

        if (sensitivityValueText != null)
            sensitivityValueText.text = value.ToString("0");

        Debug.Log("Sensitivity tersimpan: " + value);
    }

    public void SetDifficulty(int value)
    {
        GameSettings.difficulty = value;

        string difficulty = "Medium";

        switch (value)
        {
            case 0:
                difficulty = "Easy";
                break;

            case 1:
                difficulty = "Medium";
                break;

            case 2:
                difficulty = "Hard";
                break;
        }

        Debug.Log("AI Difficulty tersimpan: " + difficulty);
    }
}