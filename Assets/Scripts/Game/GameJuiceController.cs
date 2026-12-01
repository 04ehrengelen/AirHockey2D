using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Provides celebratory goal/victory visuals, particles, camera shake, and cohesive scoreboard HUD styling.
/// </summary>
public class GameJuiceController : MonoBehaviour
{
    private static readonly Color CardSurface = new Color(0.031f, 0.125f, 0.310f, 0.94f);
    private static readonly Color BadgeSurface = new Color(0.047f, 0.157f, 0.369f, 0.92f);
    private static readonly Color P1Cyan = new Color(0.220f, 0.910f, 1f, 1f);
    private static readonly Color P2Coral = new Color(1f, 0.420f, 0.341f, 1f);
    private static readonly Color AmberAccent = new Color(1f, 0.722f, 0f, 1f);
    private static readonly Color MintAccent = new Color(0.071f, 0.910f, 0.643f, 1f);
    private static readonly Color CloudWhite = new Color(0.973f, 0.980f, 0.988f, 1f);
    private static readonly Color DarkInk = new Color(0.024f, 0.102f, 0.251f, 1f);

    private GameManager gameManager;
    private Transform canvasTransform;
    private TMP_FontAsset uiFont;
    private Sprite uiSprite;
    private Material baseSpriteMat;

    private Camera mainCamera;
    private Vector3 cameraBasePos;
    private Coroutine shakeCoroutine;
    private Coroutine bannerCoroutine;
    private Coroutine p1PopCoroutine;
    private Coroutine p2PopCoroutine;

    private ParticleSystem hitSparkPs;
    private ParticleSystem goalBurstPs;
    private ParticleSystem confettiLeftPs;
    private ParticleSystem confettiRightPs;

    private GameObject goalBannerObj;
    private RectTransform goalBannerRect;
    private TMP_Text goalMainText;
    private TMP_Text goalSubText;
    private UnityEngine.UI.Image goalEdgeFlashLeft;
    private UnityEngine.UI.Image goalEdgeFlashRight;
    private TMP_Text finalScoreText;

    private readonly System.Collections.Generic.List<UnityEngine.UI.Image> p1GoalPips = new System.Collections.Generic.List<UnityEngine.UI.Image>();
    private readonly System.Collections.Generic.List<UnityEngine.UI.Image> p2GoalPips = new System.Collections.Generic.List<UnityEngine.UI.Image>();
    private GameObject sidePanelsRoot;
    private RectTransform leftSidePanelRect;
    private RectTransform rightSidePanelRect;
    private float lastCanvasWidth = -1f;

    private static Texture2D cachedCircleTex;

    public void Initialize(GameManager manager, Transform canvas, TMP_FontAsset font)
    {
        gameManager = manager;
        canvasTransform = canvas;
        uiFont = font;

        mainCamera = Camera.main;
        if (mainCamera != null)
            cameraBasePos = mainCamera.transform.position;

        if (manager != null && manager.gameOverPanel != null)
        {
            var existingBtn = manager.gameOverPanel.GetComponentInChildren<UnityEngine.UI.Button>(true);
            if (existingBtn != null && existingBtn.TryGetComponent<UnityEngine.UI.Image>(out var img))
                uiSprite = img.sprite;
        }
        if (uiSprite == null)
            uiSprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject puckObj = GameObject.FindGameObjectWithTag("Puck");
        if (puckObj != null && puckObj.TryGetComponent<SpriteRenderer>(out var puckSr))
            baseSpriteMat = puckSr.sharedMaterial;

        if (baseSpriteMat == null)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
                baseSpriteMat = new Material(spriteShader);
        }

        BuildParticles();

        if (canvasTransform != null)
        {
            BuildScoreboardHUD();
            BuildSidePanels();
            BuildGoalBanner();
            UpgradeGameOverPanel();
        }
    }

    private void Update()
    {
        UpdateSidePanelLayout();
    }

    private void UpdateSidePanelLayout()
    {
        if (sidePanelsRoot == null || canvasTransform == null)
            return;

        float canvasWidth = ((RectTransform)canvasTransform).rect.width;
        if (canvasWidth <= 1f || Mathf.Approximately(canvasWidth, lastCanvasWidth))
            return;

        lastCanvasWidth = canvasWidth;
        float halfCanvas = canvasWidth * 0.5f;
        float halfRink = mainCamera != null
            ? (4.58f / (mainCamera.orthographicSize * 2f)) * 720f
            : 485f;

        float gapWidth = halfCanvas - halfRink;
        if (gapWidth < 68f)
        {
            sidePanelsRoot.SetActive(false);
            return;
        }

        sidePanelsRoot.SetActive(true);
        float panelWidth = Mathf.Clamp(gapWidth - 24f, 48f, 84f);
        float centerX = halfRink + gapWidth * 0.5f;

        if (leftSidePanelRect != null)
        {
            leftSidePanelRect.anchoredPosition = new Vector2(-centerX, -14f);
            leftSidePanelRect.sizeDelta = new Vector2(panelWidth, 456f);
        }

        if (rightSidePanelRect != null)
        {
            rightSidePanelRect.anchoredPosition = new Vector2(centerX, -14f);
            rightSidePanelRect.sizeDelta = new Vector2(panelWidth, 456f);
        }
    }

    public void UpdateGoalPips(int p1Score, int p2Score)
    {
        Color dimPip = new Color(0.08f, 0.22f, 0.45f, 0.9f);
        for (int i = 0; i < p1GoalPips.Count; i++)
        {
            if (p1GoalPips[i] != null)
                p1GoalPips[i].color = (i < p1Score) ? P1Cyan : dimPip;
        }
        for (int i = 0; i < p2GoalPips.Count; i++)
        {
            if (p2GoalPips[i] != null)
                p2GoalPips[i].color = (i < p2Score) ? P2Coral : dimPip;
        }
    }

    public Material GetBaseSpriteMaterial()
    {
        return baseSpriteMat;
    }

    public void SpawnHitSparks(Vector2 worldPos, float speed)
    {
        if (hitSparkPs == null)
            return;

        hitSparkPs.transform.position = new Vector3(worldPos.x, worldPos.y, -0.5f);
        var main = hitSparkPs.main;
        main.startColor = speed > 9f ? AmberAccent : CloudWhite;
        hitSparkPs.Emit(speed > 9f ? 14 : 8);

        if (speed > 9.5f)
            TriggerCameraShake(0.045f, 0.09f);
    }

    public void PlayGoalCelebration(bool isPlayer1Scorer, Vector3 worldPos, int winningScore)
    {
        Color scorerColor = isPlayer1Scorer ? P1Cyan : P2Coral;

        if (goalBurstPs != null)
        {
            goalBurstPs.transform.position = new Vector3(worldPos.x, worldPos.y, -0.5f);
            var main = goalBurstPs.main;
            main.startColor = new ParticleSystem.MinMaxGradient(scorerColor, AmberAccent);
            goalBurstPs.Emit(48);
        }

        TriggerCameraShake(0.12f, 0.24f);

        if (gameManager != null)
        {
            TMP_Text scoreText = isPlayer1Scorer ? gameManager.playerScoreText : gameManager.aiScoreText;
            if (scoreText != null)
            {
                if (isPlayer1Scorer)
                {
                    if (p1PopCoroutine != null) StopCoroutine(p1PopCoroutine);
                    p1PopCoroutine = StartCoroutine(PopTransform(scoreText.rectTransform, 1.48f, 0.35f));
                }
                else
                {
                    if (p2PopCoroutine != null) StopCoroutine(p2PopCoroutine);
                    p2PopCoroutine = StartCoroutine(PopTransform(scoreText.rectTransform, 1.48f, 0.35f));
                }
            }
        }

        if (goalBannerObj != null)
        {
            string scorerName = isPlayer1Scorer
                ? "PLAYER 1"
                : (GameSettings.gameMode == GameMode.PlayerVsAI ? "AI" : "PLAYER 2");

            goalMainText.text = "GOAL!";
            goalMainText.color = AmberAccent;
            goalSubText.text = scorerName + " SCORES!";
            goalSubText.color = scorerColor;

            if (bannerCoroutine != null)
                StopCoroutine(bannerCoroutine);
            bannerCoroutine = StartCoroutine(AnimateGoalBanner(isPlayer1Scorer));
        }
    }

    public void PlayVictoryCelebration(bool player1Won, int p1Score, int p2Score)
    {
        if (confettiLeftPs != null)
            confettiLeftPs.Play();
        if (confettiRightPs != null)
            confettiRightPs.Play();

        if (finalScoreText != null)
            finalScoreText.text = p1Score + "  -  " + p2Score;

        if (gameManager != null && gameManager.winnerText != null)
            gameManager.winnerText.color = player1Won ? P1Cyan : P2Coral;

        if (gameManager != null && gameManager.gameOverPanel != null)
        {
            Transform card = gameManager.gameOverPanel.transform.Find("VictoryCard");
            if (card != null)
                StartCoroutine(PopTransform(card as RectTransform, 1.06f, 0.32f, startScale: 0.72f));
        }
    }

    private void TriggerCameraShake(float magnitude, float duration)
    {
        if (mainCamera == null)
            return;

        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(DoCameraShake(magnitude, duration));
    }

    private IEnumerator DoCameraShake(float magnitude, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float damper = 1f - Mathf.Clamp01(elapsed / duration);
            Vector2 offset = Random.insideUnitCircle * (magnitude * damper);
            mainCamera.transform.position = cameraBasePos + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }
        mainCamera.transform.position = cameraBasePos;
        shakeCoroutine = null;
    }

    private IEnumerator PopTransform(RectTransform target, float peakScale, float duration, float startScale = 1f)
    {
        if (target == null)
            yield break;

        float half = duration * 0.4f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            target.localScale = Vector3.one * Mathf.Lerp(startScale, peakScale, t);
            yield return null;
        }

        elapsed = 0f;
        float secondHalf = duration - half;
        while (elapsed < secondHalf)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / secondHalf);
            target.localScale = Vector3.one * Mathf.Lerp(peakScale, 1f, t);
            yield return null;
        }

        target.localScale = Vector3.one;
    }

    private IEnumerator AnimateGoalBanner(bool isPlayer1Scorer)
    {
        goalBannerObj.SetActive(true);
        UnityEngine.UI.Image flashEdge = isPlayer1Scorer ? goalEdgeFlashRight : goalEdgeFlashLeft;
        Color flashBase = isPlayer1Scorer ? P1Cyan : P2Coral;

        float elapsed = 0f;
        const float duration = 0.85f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float scale = t < 0.22f
                ? Mathf.Lerp(0.45f, 1.12f, t / 0.22f)
                : (t < 0.38f ? Mathf.Lerp(1.12f, 1f, (t - 0.22f) / 0.16f) : 1f);
            goalBannerRect.localScale = Vector3.one * scale;

            if (flashEdge != null)
            {
                float flashAlpha = t < 0.45f ? (1f - t / 0.45f) * 0.48f : 0f;
                flashEdge.color = new Color(flashBase.r, flashBase.g, flashBase.b, flashAlpha);
            }
            yield return null;
        }

        if (flashEdge != null)
            flashEdge.color = new Color(flashBase.r, flashBase.g, flashBase.b, 0f);

        goalBannerObj.SetActive(false);
        bannerCoroutine = null;
    }

    private void BuildScoreboardHUD()
    {
        if (canvasTransform.Find("ScoreboardHUDDecor") != null)
            return;

        GameObject decorRoot = CreateUIObject("ScoreboardHUDDecor", canvasTransform);
        decorRoot.transform.SetSiblingIndex(0);
        StretchFull(decorRoot.GetComponent<RectTransform>());

        CreateBadge(decorRoot.transform, "P1ScoreBadge", new Vector2(-335f, -48f), new Vector2(84f, 50f), P1Cyan);
        CreateBadge(decorRoot.transform, "P2ScoreBadge", new Vector2(335f, -48f), new Vector2(84f, 50f), P2Coral);

        CreateTeamPill(decorRoot.transform, "P1NamePlate", new Vector2(-185f, -66f), new Vector2(176f, 34f), P1Cyan);
        CreateTeamPill(decorRoot.transform, "P2NamePlate", new Vector2(185f, -66f), new Vector2(176f, 34f), P2Coral);

        int targetScore = gameManager != null ? gameManager.winningScore : 5;
        GameObject targetLabel = CreateUIObject("TargetScoreLabel", decorRoot.transform);
        RectTransform targetRect = targetLabel.GetComponent<RectTransform>();
        targetRect.anchorMin = new Vector2(0.5f, 1f);
        targetRect.anchorMax = new Vector2(0.5f, 1f);
        targetRect.anchoredPosition = new Vector2(0f, -60f);
        targetRect.sizeDelta = new Vector2(150f, 24f);

        var tmp = targetLabel.AddComponent<TextMeshProUGUI>();
        if (uiFont != null)
            tmp.font = uiFont;
        tmp.text = "FIRST TO " + targetScore;
        tmp.fontSize = 15f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = MintAccent;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private void BuildSidePanels()
    {
        if (canvasTransform.Find("SidePanelsDecor") != null)
            return;

        sidePanelsRoot = CreateUIObject("SidePanelsDecor", canvasTransform);
        sidePanelsRoot.transform.SetSiblingIndex(1);
        StretchFull(sidePanelsRoot.GetComponent<RectTransform>());

        int totalGoals = Mathf.Max(1, gameManager != null ? gameManager.winningScore : 5);
        string rightTag = GameSettings.gameMode == GameMode.PlayerVsAI ? "AI" : "P2";

        leftSidePanelRect = CreateSidePanel(sidePanelsRoot.transform, "LeftSidePanel", -526f, true, "P1", P1Cyan, totalGoals, p1GoalPips);
        rightSidePanelRect = CreateSidePanel(sidePanelsRoot.transform, "RightSidePanel", 526f, false, rightTag, P2Coral, totalGoals, p2GoalPips);

        lastCanvasWidth = -1f;
        UpdateSidePanelLayout();
    }

    private RectTransform CreateSidePanel(
        Transform parent,
        string name,
        float xPos,
        bool isLeft,
        string teamTag,
        Color teamColor,
        int pipCount,
        System.Collections.Generic.List<UnityEngine.UI.Image> pipList)
    {
        GameObject panel = CreateUIObject(name, parent);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(xPos, -14f);
        rect.sizeDelta = new Vector2(76f, 456f);

        var bg = panel.AddComponent<UnityEngine.UI.Image>();
        bg.sprite = uiSprite;
        bg.type = UnityEngine.UI.Image.Type.Sliced;
        bg.color = BadgeSurface;
        bg.raycastTarget = false;

        var outline = panel.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(teamColor.r, teamColor.g, teamColor.b, 0.48f);
        outline.effectDistance = new Vector2(2f, -2f);

        // Side team accent bar along the outer edge of the panel
        GameObject edgeBar = CreateUIObject("TeamEdgeBar", panel.transform);
        RectTransform edgeRect = edgeBar.GetComponent<RectTransform>();
        edgeRect.anchorMin = new Vector2(isLeft ? 0f : 1f, 0.08f);
        edgeRect.anchorMax = new Vector2(isLeft ? 0f : 1f, 0.92f);
        edgeRect.pivot = new Vector2(isLeft ? 0f : 1f, 0.5f);
        edgeRect.anchoredPosition = Vector2.zero;
        edgeRect.sizeDelta = new Vector2(5f, 0f);
        var edgeImg = edgeBar.AddComponent<UnityEngine.UI.Image>();
        edgeImg.color = teamColor;
        edgeImg.raycastTarget = false;

        CreateBannerText(panel.transform, "TeamTag", new Vector2(0f, 186f), new Vector2(68f, 34f), 20f, teamColor).text = teamTag;
        CreateBannerText(panel.transform, "GoalsTag", new Vector2(0f, -190f), new Vector2(68f, 24f), 12f, new Color(0.65f, 0.78f, 0.92f, 1f)).text = "GOALS";

        pipList.Clear();
        float topY = 120f;
        float bottomY = -132f;
        float step = pipCount > 1 ? (topY - bottomY) / (pipCount - 1) : 0f;

        // Build pips from bottom (goal 1) to top (winning goal)
        for (int i = 0; i < pipCount; i++)
        {
            float y = bottomY + i * step;
            GameObject pipObj = CreateUIObject("GoalPip_" + (i + 1), panel.transform);
            RectTransform pipRect = pipObj.GetComponent<RectTransform>();
            pipRect.anchorMin = new Vector2(0.5f, 0.5f);
            pipRect.anchorMax = new Vector2(0.5f, 0.5f);
            pipRect.anchoredPosition = new Vector2(0f, y);
            pipRect.sizeDelta = new Vector2(36f, 24f);

            var pipImg = pipObj.AddComponent<UnityEngine.UI.Image>();
            pipImg.sprite = uiSprite;
            pipImg.type = UnityEngine.UI.Image.Type.Sliced;
            pipImg.color = new Color(0.08f, 0.22f, 0.45f, 0.9f);
            pipImg.raycastTarget = false;

            var pipOutline = pipObj.AddComponent<UnityEngine.UI.Outline>();
            pipOutline.effectColor = new Color(teamColor.r, teamColor.g, teamColor.b, 0.35f);
            pipOutline.effectDistance = new Vector2(1.5f, -1.5f);

            pipList.Add(pipImg);
        }

        return rect;
    }

    private void CreateBadge(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color borderColor)
    {
        GameObject badge = CreateUIObject(name, parent);
        RectTransform rect = badge.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        var img = badge.AddComponent<UnityEngine.UI.Image>();
        img.sprite = uiSprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = BadgeSurface;
        img.raycastTarget = false;

        var outline = badge.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private void CreateTeamPill(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color teamColor)
    {
        GameObject pill = CreateUIObject(name, parent);
        RectTransform rect = pill.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        var img = pill.AddComponent<UnityEngine.UI.Image>();
        img.sprite = uiSprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = new Color(teamColor.r, teamColor.g, teamColor.b, 0.14f);
        img.raycastTarget = false;
    }

    private void BuildGoalBanner()
    {
        if (canvasTransform.Find("GoalBanner") != null)
            return;

        goalEdgeFlashLeft = CreateGoalEdgeFlash("GoalFlashLeft", true);
        goalEdgeFlashRight = CreateGoalEdgeFlash("GoalFlashRight", false);

        goalBannerObj = CreateUIObject("GoalBanner", canvasTransform);
        goalBannerRect = goalBannerObj.GetComponent<RectTransform>();
        goalBannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        goalBannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        goalBannerRect.anchoredPosition = new Vector2(0f, -12f);
        goalBannerRect.sizeDelta = new Vector2(440f, 140f);

        var cardImg = goalBannerObj.AddComponent<UnityEngine.UI.Image>();
        cardImg.sprite = uiSprite;
        cardImg.type = UnityEngine.UI.Image.Type.Sliced;
        cardImg.color = CardSurface;
        cardImg.raycastTarget = false;

        var outline = goalBannerObj.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = AmberAccent;
        outline.effectDistance = new Vector2(2.5f, -2.5f);

        goalMainText = CreateBannerText(goalBannerObj.transform, "GoalTitle", new Vector2(0f, 20f), new Vector2(400f, 70f), 54f, AmberAccent);
        goalSubText = CreateBannerText(goalBannerObj.transform, "GoalSubTitle", new Vector2(0f, -34f), new Vector2(400f, 36f), 22f, CloudWhite);

        goalBannerObj.SetActive(false);
    }

    private UnityEngine.UI.Image CreateGoalEdgeFlash(string name, bool isLeft)
    {
        GameObject obj = CreateUIObject(name, canvasTransform);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(isLeft ? 0f : 1f, 0f);
        rect.anchorMax = new Vector2(isLeft ? 0f : 1f, 1f);
        rect.pivot = new Vector2(isLeft ? 0f : 1f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(42f, 0f);

        var img = obj.AddComponent<UnityEngine.UI.Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = false;
        return img;
    }

    private TMP_Text CreateBannerText(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        var tmp = obj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null)
            tmp.font = uiFont;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void UpgradeGameOverPanel()
    {
        if (gameManager == null || gameManager.gameOverPanel == null)
            return;

        Transform panelTransform = gameManager.gameOverPanel.transform;
        if (panelTransform.Find("VictoryCard") != null)
            return;

        GameObject card = CreateUIObject("VictoryCard", panelTransform);
        card.transform.SetSiblingIndex(0);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(480f, 380f);

        var cardImg = card.AddComponent<UnityEngine.UI.Image>();
        cardImg.sprite = uiSprite;
        cardImg.type = UnityEngine.UI.Image.Type.Sliced;
        cardImg.color = CardSurface;
        cardImg.raycastTarget = false;

        var cardOutline = card.AddComponent<UnityEngine.UI.Outline>();
        cardOutline.effectColor = AmberAccent;
        cardOutline.effectDistance = new Vector2(2.5f, -2.5f);

        if (gameManager.winnerText != null)
        {
            RectTransform winRect = gameManager.winnerText.rectTransform;
            winRect.anchoredPosition = new Vector2(0f, 125f);
            winRect.sizeDelta = new Vector2(440f, 64f);
            gameManager.winnerText.fontSize = 40f;
            gameManager.winnerText.fontStyle = FontStyles.Bold;
            gameManager.winnerText.raycastTarget = false;
        }

        finalScoreText = CreateBannerText(panelTransform, "FinalScoreText", new Vector2(0f, 64f), new Vector2(360f, 44f), 32f, AmberAccent);
        finalScoreText.transform.SetSiblingIndex(1);

        StyleGameOverButton(panelTransform.Find("RestartButton"), "PLAY AGAIN", new Vector2(0f, -22f), new Vector2(260f, 58f), AmberAccent, DarkInk);
        StyleGameOverButton(panelTransform.Find("QuitButton"), "MAIN MENU", new Vector2(0f, -98f), new Vector2(260f, 54f), CloudWhite, DarkInk);
    }

    private void StyleGameOverButton(Transform btnTransform, string label, Vector2 pos, Vector2 size, Color bgColor, Color textColor)
    {
        if (btnTransform == null)
            return;

        RectTransform rect = btnTransform.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        if (btnTransform.TryGetComponent<UnityEngine.UI.Image>(out var img))
            img.color = bgColor;

        TMP_Text tmp = btnTransform.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = label;
            tmp.color = textColor;
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.raycastTarget = false;
        }
    }

    private void BuildParticles()
    {
        Material circleMat = baseSpriteMat != null
            ? new Material(baseSpriteMat) { mainTexture = GetCircleTexture() }
            : null;

        Material confettiMat = baseSpriteMat != null ? new Material(baseSpriteMat) : null;

        hitSparkPs = CreateBurstParticle("HitSparkParticles", circleMat, 0.28f, 0.14f, 4.5f, 1.2f);
        goalBurstPs = CreateBurstParticle("GoalBurstParticles", circleMat, 0.72f, 0.24f, 6.5f, 2.2f);

        confettiLeftPs = CreateConfettiEmitter("ConfettiLeft", confettiMat, new Vector3(-4.5f, 3.0f, -1f), new Vector3(1f, 0.35f, 0f));
        confettiRightPs = CreateConfettiEmitter("ConfettiRight", confettiMat, new Vector3(4.5f, 3.0f, -1f), new Vector3(-1f, 0.35f, 0f));
    }

    private ParticleSystem CreateBurstParticle(string name, Material mat, float lifetime, float size, float speed, float gravity)
    {
        GameObject obj = new GameObject(name);
        obj.SetActive(false);
        obj.transform.SetParent(transform, false);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.08f;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 6;
        if (mat != null)
            renderer.sharedMaterial = mat;

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        obj.SetActive(true);
        return ps;
    }

    private ParticleSystem CreateConfettiEmitter(string name, Material mat, Vector3 worldPos, Vector3 aimDir)
    {
        GameObject obj = new GameObject(name);
        obj.SetActive(false);
        obj.transform.SetParent(transform, false);
        obj.transform.position = worldPos;
        obj.transform.rotation = Quaternion.LookRotation(aimDir);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.6f, 6.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.20f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.72f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(P1Cyan, 0f),
                new GradientColorKey(AmberAccent, 0.33f),
                new GradientColorKey(P2Coral, 0.66f),
                new GradientColorKey(MintAccent, 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );
        var startColor = new ParticleSystem.MinMaxGradient(grad);
        startColor.mode = ParticleSystemGradientMode.RandomColor;
        main.startColor = startColor;

        var emission = ps.emission;
        emission.rateOverTime = 24f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 32f;
        shape.radius = 0.6f;

        var rotOverLife = ps.rotationOverLifetime;
        rotOverLife.enabled = true;
        rotOverLife.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 6;
        if (mat != null)
            renderer.sharedMaterial = mat;

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        obj.SetActive(true);
        return ps;
    }

    private static Texture2D GetCircleTexture()
    {
        if (cachedCircleTex != null)
            return cachedCircleTex;

        const int size = 64;
        cachedCircleTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        cachedCircleTex.filterMode = FilterMode.Bilinear;
        float center = (size - 1) * 0.5f;
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01((radius - dist) * 1.4f);
                cachedCircleTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        cachedCircleTex.Apply();
        return cachedCircleTex;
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
