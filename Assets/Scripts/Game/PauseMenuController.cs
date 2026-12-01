using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Builds and controls the in-game Pause button, Pause menu, and live Settings overlay.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.72f);
    private static readonly Color CardColor = new Color(0.031f, 0.125f, 0.310f, 0.96f);
    private static readonly Color BorderAccent = new Color(0f, 0.898f, 1f, 0.55f);
    private static readonly Color PrimaryButtonColor = new Color(1f, 0.722f, 0f, 1f);
    private static readonly Color SecondaryButtonColor = new Color(0.973f, 0.980f, 0.988f, 1f);
    private static readonly Color SegmentInactiveColor = new Color(0.08f, 0.22f, 0.46f, 1f);
    private static readonly Color DarkTextColor = new Color(0.024f, 0.102f, 0.251f, 1f);
    private static readonly Color LightTextColor = new Color(0.973f, 0.980f, 0.988f, 1f);
    private static readonly Color MutedTextColor = new Color(0.75f, 0.85f, 0.96f, 1f);

    private GameManager gameManager;
    private TMP_FontAsset uiFont;
    private Sprite uiSprite;

    private GameObject pauseButtonObj;
    private GameObject overlayObj;
    private GameObject pauseCardObj;
    private GameObject settingsCardObj;

    private TMP_Text sensitivityValueText;
    private UnityEngine.UI.Slider sensitivitySlider;
    private readonly UnityEngine.UI.Image[] difficultyButtonImages = new UnityEngine.UI.Image[3];
    private readonly TMP_Text[] difficultyButtonTexts = new TMP_Text[3];

    private bool isPaused;
    private bool isSettingsOpen;

    public void Initialize(GameManager manager, Transform canvasTransform, TMP_FontAsset font)
    {
        gameManager = manager;
        uiFont = font;

        if (manager != null && manager.gameOverPanel != null)
        {
            var existingButton = manager.gameOverPanel.GetComponentInChildren<UnityEngine.UI.Button>(true);
            if (existingButton != null && existingButton.TryGetComponent<UnityEngine.UI.Image>(out var btnImg))
                uiSprite = btnImg.sprite;
        }
        if (uiSprite == null)
            uiSprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

        if (canvasTransform == null || pauseButtonObj != null)
            return;

        BuildPauseButton(canvasTransform);
        BuildOverlay(canvasTransform);
        RefreshSettingsUI();
    }

    private void Update()
    {
        if (gameManager == null || gameManager.IsGameFinished())
        {
            if (pauseButtonObj != null && pauseButtonObj.activeSelf && gameManager != null && gameManager.IsGameFinished())
                pauseButtonObj.SetActive(false);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isSettingsOpen)
                ShowPauseMenu();
            else if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    public void PauseGame()
    {
        if (gameManager != null && gameManager.IsGameFinished())
            return;

        isPaused = true;
        isSettingsOpen = false;
        Time.timeScale = 0f;

        if (overlayObj != null)
            overlayObj.SetActive(true);
        if (pauseCardObj != null)
            pauseCardObj.SetActive(true);
        if (settingsCardObj != null)
            settingsCardObj.SetActive(false);
        if (pauseButtonObj != null)
            pauseButtonObj.SetActive(false);
    }

    public void ResumeGame()
    {
        isPaused = false;
        isSettingsOpen = false;
        Time.timeScale = 1f;

        if (overlayObj != null)
            overlayObj.SetActive(false);
        if (pauseButtonObj != null)
            pauseButtonObj.SetActive(true);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OpenSettings()
    {
        isSettingsOpen = true;
        RefreshSettingsUI();

        if (pauseCardObj != null)
            pauseCardObj.SetActive(false);
        if (settingsCardObj != null)
            settingsCardObj.SetActive(true);
    }

    public void ShowPauseMenu()
    {
        isSettingsOpen = false;

        if (settingsCardObj != null)
            settingsCardObj.SetActive(false);
        if (pauseCardObj != null)
            pauseCardObj.SetActive(true);
    }

    private void OnSensitivityChanged(float value)
    {
        GameSettings.sensitivity = value;

        if (sensitivityValueText != null)
            sensitivityValueText.text = value.ToString("0");

        foreach (var p1 in FindObjectsOfType<HandTrackingReceiver>())
            p1.RefreshSensitivity();

        foreach (var p2 in FindObjectsOfType<HandTrackingReceiverP2>())
            p2.RefreshSensitivity();
    }

    private void OnDifficultySelected(int level)
    {
        GameSettings.difficulty = level;

        foreach (var ai in FindObjectsOfType<AIController>())
            ai.SetDifficulty(level);

        UpdateDifficultyButtons(level);
    }

    private void RefreshSettingsUI()
    {
        if (sensitivitySlider != null)
            sensitivitySlider.SetValueWithoutNotify(GameSettings.sensitivity);

        if (sensitivityValueText != null)
            sensitivityValueText.text = GameSettings.sensitivity.ToString("0");

        UpdateDifficultyButtons(GameSettings.difficulty);
    }

    private void UpdateDifficultyButtons(int activeLevel)
    {
        for (int i = 0; i < difficultyButtonImages.Length; i++)
        {
            if (difficultyButtonImages[i] == null || difficultyButtonTexts[i] == null)
                continue;

            bool active = i == activeLevel;
            difficultyButtonImages[i].color = active ? PrimaryButtonColor : SegmentInactiveColor;
            difficultyButtonTexts[i].color = active ? DarkTextColor : LightTextColor;
        }
    }

    private void BuildPauseButton(Transform canvasTransform)
    {
        pauseButtonObj = CreateButton(
            canvasTransform,
            "PauseButton",
            "PAUSE",
            new Vector2(-70f, -34f),
            new Vector2(108f, 38f),
            new Color(0.05f, 0.17f, 0.38f, 0.95f),
            LightTextColor,
            18f,
            PauseGame
        );

        RectTransform rect = pauseButtonObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        UnityEngine.UI.Outline outline = pauseButtonObj.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = BorderAccent;
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private void BuildOverlay(Transform canvasTransform)
    {
        overlayObj = CreateUIObject("PauseOverlay", canvasTransform);
        RectTransform overlayRect = overlayObj.GetComponent<RectTransform>();
        StretchFull(overlayRect);

        UnityEngine.UI.Image backdrop = overlayObj.AddComponent<UnityEngine.UI.Image>();
        backdrop.color = BackdropColor;
        backdrop.raycastTarget = true;

        BuildPauseCard(overlayObj.transform);
        BuildSettingsCard(overlayObj.transform);

        overlayObj.SetActive(false);
    }

    private void BuildPauseCard(Transform parent)
    {
        pauseCardObj = CreateCard(parent, "PauseCard", new Vector2(360f, 390f));

        CreateLabel(
            pauseCardObj.transform,
            "PauseTitle",
            "PAUSED",
            new Vector2(0f, 145f),
            new Vector2(280f, 44f),
            30f,
            FontStyles.Bold,
            LightTextColor
        );

        CreateButton(
            pauseCardObj.transform,
            "ResumeButton",
            "RESUME",
            new Vector2(0f, 65f),
            new Vector2(240f, 50f),
            PrimaryButtonColor,
            DarkTextColor,
            20f,
            ResumeGame
        );

        CreateButton(
            pauseCardObj.transform,
            "SettingsButton",
            "SETTINGS",
            new Vector2(0f, 0f),
            new Vector2(240f, 50f),
            SecondaryButtonColor,
            DarkTextColor,
            20f,
            OpenSettings
        );

        CreateButton(
            pauseCardObj.transform,
            "PauseRestartButton",
            "RESTART",
            new Vector2(0f, -65f),
            new Vector2(240f, 50f),
            SecondaryButtonColor,
            DarkTextColor,
            20f,
            () => gameManager.RestartGame()
        );

        CreateButton(
            pauseCardObj.transform,
            "PauseMainMenuButton",
            "MAIN MENU",
            new Vector2(0f, -130f),
            new Vector2(240f, 50f),
            SecondaryButtonColor,
            DarkTextColor,
            20f,
            () => gameManager.QuitGame()
        );
    }

    private void BuildSettingsCard(Transform parent)
    {
        bool isVsAI = GameSettings.gameMode == GameMode.PlayerVsAI;
        float cardHeight = isVsAI ? 360f : 270f;
        settingsCardObj = CreateCard(parent, "InGameSettingsCard", new Vector2(420f, cardHeight));

        float topOffset = cardHeight * 0.5f;

        CreateLabel(
            settingsCardObj.transform,
            "SettingsTitle",
            "SETTINGS",
            new Vector2(0f, topOffset - 40f),
            new Vector2(300f, 40f),
            28f,
            FontStyles.Bold,
            LightTextColor
        );

        CreateLabel(
            settingsCardObj.transform,
            "SensitivityLabel",
            "Sensitivity",
            new Vector2(-80f, topOffset - 92f),
            new Vector2(180f, 30f),
            20f,
            FontStyles.Normal,
            MutedTextColor,
            TextAlignmentOptions.MidlineLeft
        );

        sensitivityValueText = CreateLabel(
            settingsCardObj.transform,
            "SensitivityValue",
            GameSettings.sensitivity.ToString("0"),
            new Vector2(130f, topOffset - 92f),
            new Vector2(60f, 30f),
            20f,
            FontStyles.Bold,
            PrimaryButtonColor,
            TextAlignmentOptions.MidlineRight
        );

        sensitivitySlider = CreateSlider(
            settingsCardObj.transform,
            new Vector2(0f, topOffset - 128f),
            new Vector2(320f, 26f)
        );
        sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);

        if (isVsAI)
        {
            CreateLabel(
                settingsCardObj.transform,
                "DifficultyLabel",
                "AI Difficulty",
                new Vector2(0f, topOffset - 178f),
                new Vector2(320f, 30f),
                20f,
                FontStyles.Normal,
                MutedTextColor
            );

            string[] labels = { "Easy", "Medium", "Hard" };
            float[] xOffsets = { -110f, 0f, 110f };
            for (int i = 0; i < 3; i++)
            {
                int level = i;
                GameObject btnObj = CreateButton(
                    settingsCardObj.transform,
                    "Diff" + labels[i],
                    labels[i].ToUpperInvariant(),
                    new Vector2(xOffsets[i], topOffset - 220f),
                    new Vector2(98f, 42f),
                    SegmentInactiveColor,
                    LightTextColor,
                    16f,
                    () => OnDifficultySelected(level)
                );
                difficultyButtonImages[i] = btnObj.GetComponent<UnityEngine.UI.Image>();
                difficultyButtonTexts[i] = btnObj.GetComponentInChildren<TMP_Text>();
            }
        }

        CreateButton(
            settingsCardObj.transform,
            "SettingsBackButton",
            "BACK",
            new Vector2(0f, -topOffset + 48f),
            new Vector2(220f, 48f),
            PrimaryButtonColor,
            DarkTextColor,
            20f,
            ShowPauseMenu
        );

        settingsCardObj.SetActive(false);
    }

    private GameObject CreateCard(Transform parent, string name, Vector2 size)
    {
        GameObject card = CreateUIObject(name, parent);
        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        UnityEngine.UI.Image img = card.AddComponent<UnityEngine.UI.Image>();
        img.sprite = uiSprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = CardColor;
        img.raycastTarget = false;

        UnityEngine.UI.Outline outline = card.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = BorderAccent;
        outline.effectDistance = new Vector2(2f, -2f);

        return card;
    }

    private GameObject CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        Vector2 size,
        Color bgColor,
        Color textColor,
        float fontSize,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreateUIObject(name, parent);
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        UnityEngine.UI.Image img = btnObj.AddComponent<UnityEngine.UI.Image>();
        img.sprite = uiSprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = bgColor;
        img.raycastTarget = true;

        UnityEngine.UI.Button btn = btnObj.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;
        UnityEngine.UI.ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.90f, 0.94f, 0.98f, 1f);
        colors.pressedColor = new Color(0.75f, 0.80f, 0.86f, 1f);
        colors.selectedColor = colors.highlightedColor;
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        CreateLabel(
            btnObj.transform,
            "Label",
            label,
            Vector2.zero,
            size,
            fontSize,
            FontStyles.Bold,
            textColor
        );

        btnObj.AddComponent<UIButtonBounce>();

        return btnObj;
    }

    private UnityEngine.UI.Slider CreateSlider(Transform parent, Vector2 position, Vector2 size)
    {
        GameObject sliderObj = CreateUIObject("SensitivitySlider", parent);
        RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = position;
        sliderRect.sizeDelta = size;

        UnityEngine.UI.Slider slider = sliderObj.AddComponent<UnityEngine.UI.Slider>();
        slider.minValue = 5f;
        slider.maxValue = 30f;
        slider.wholeNumbers = true;
        slider.value = GameSettings.sensitivity;

        GameObject bgObj = CreateUIObject("Background", sliderObj.transform);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.25f);
        bgRect.anchorMax = new Vector2(1f, 0.75f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = SegmentInactiveColor;
        bgImg.raycastTarget = true;

        GameObject fillArea = CreateUIObject("Fill Area", sliderObj.transform);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        StretchFull(fillAreaRect);

        GameObject fillObj = CreateUIObject("Fill", fillArea.transform);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0.25f);
        fillRect.anchorMax = new Vector2(0f, 0.75f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        UnityEngine.UI.Image fillImg = fillObj.AddComponent<UnityEngine.UI.Image>();
        fillImg.color = PrimaryButtonColor;
        fillImg.raycastTarget = false;
        slider.fillRect = fillRect;

        GameObject handleArea = CreateUIObject("Handle Slide Area", sliderObj.transform);
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        StretchFull(handleAreaRect);

        GameObject handleObj = CreateUIObject("Handle", handleArea.transform);
        RectTransform handleRect = handleObj.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(22f, 22f);
        UnityEngine.UI.Image handleImg = handleObj.AddComponent<UnityEngine.UI.Image>();
        handleImg.sprite = uiSprite;
        handleImg.color = SecondaryButtonColor;
        handleImg.raycastTarget = true;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImg;

        return slider;
    }

    private TMP_Text CreateLabel(
        Transform parent,
        string name,
        string text,
        Vector2 position,
        Vector2 size,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null)
            tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        obj.layer = 5;
        return obj;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
