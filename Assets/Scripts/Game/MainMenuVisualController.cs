using UnityEngine;
using TMPro;

/// <summary>
/// Builds the cheerful Bright Arcade Rink backdrop (animated mini rink with puck and paddles)
/// and applies consistent arcade styling and layout to the Main Menu UI.
/// </summary>
public class MainMenuVisualController : MonoBehaviour
{
    private static readonly Color DeepNavyBg = new Color(0.039f, 0.145f, 0.345f, 1f);
    private static readonly Color RinkFill = new Color(0.071f, 0.910f, 0.643f, 0.14f);
    private static readonly Color RinkLine = new Color(0f, 0.898f, 1f, 0.32f);
    private static readonly Color CardSurface = new Color(0.031f, 0.125f, 0.310f, 0.92f);
    private static readonly Color CardBorder = new Color(0f, 0.898f, 1f, 0.55f);
    private static readonly Color AmberAccent = new Color(1f, 0.722f, 0f, 1f);
    private static readonly Color CloudWhite = new Color(0.973f, 0.980f, 0.988f, 1f);
    private static readonly Color DarkInk = new Color(0.024f, 0.102f, 0.251f, 1f);
    private static readonly Color MintText = new Color(0.071f, 0.910f, 0.643f, 1f);
    private static readonly Color BluePaddle = new Color(0.118f, 0.420f, 1f, 0.80f);
    private static readonly Color CoralPaddle = new Color(1f, 0.302f, 0.220f, 0.80f);
    private static readonly Color SliderTrack = new Color(0.08f, 0.22f, 0.46f, 1f);

    private RectTransform puckRect;
    private RectTransform leftPaddleRect;
    private RectTransform rightPaddleRect;

    private Vector2 puckPos = new Vector2(-80f, 30f);
    private Vector2 puckVel = new Vector2(290f, 210f);
    private readonly Vector2 rinkHalfSize = new Vector2(520f, 270f);
    private float puckRadius = 18f;
    private float paddleRadius = 36f;

    private static Sprite cachedCircleSprite;

    public GameObject SetupMenu(
        MainMenuController menuController,
        SettingsController settingsController)
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
            return null;

        Transform canvasTransform = canvas.transform;
        Transform backgroundTransform = canvasTransform.Find("Background");
        if (backgroundTransform != null)
        {
            var bgImage = backgroundTransform.GetComponent<UnityEngine.UI.Image>();
            if (bgImage != null)
            {
                bgImage.color = DeepNavyBg;
                bgImage.raycastTarget = false;
            }
            BuildAnimatedMiniRink(backgroundTransform);
        }

        TMP_FontAsset uiFont = null;
        Transform titleTransform = canvasTransform.Find("TitleText");
        if (titleTransform != null && titleTransform.TryGetComponent<TMP_Text>(out var titleTmp))
        {
            uiFont = titleTmp.font;
            titleTmp.color = CloudWhite;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.raycastTarget = false;
            RectTransform titleRect = titleTransform.GetComponent<RectTransform>();
            titleRect.anchoredPosition = new Vector2(0f, 178f);
        }

        Sprite btnSprite = GetButtonSprite(canvasTransform);

        // Elevated center menu card behind menu buttons
        GameObject menuCard = CreateCard(canvasTransform, "MenuBackdropCard", new Vector2(460f, 470f), btnSprite);
        int insertIndex = backgroundTransform != null ? backgroundTransform.GetSiblingIndex() + 1 : 0;
        menuCard.transform.SetSiblingIndex(insertIndex);

        // Subtitle beneath AIR HOCKEY 2D
        if (titleTransform != null)
        {
            CreateSubtitle(canvasTransform, titleTransform.GetSiblingIndex() + 1, uiFont);
        }

        // Style main menu buttons
        StyleButton(canvasTransform.Find("PlayButton"), "PLAY", new Vector2(0f, 30f), new Vector2(340f, 70f), AmberAccent, DarkInk, 26f);
        StyleButton(canvasTransform.Find("SettingsButton"), "SETTINGS", new Vector2(0f, -54f), new Vector2(300f, 56f), CloudWhite, DarkInk, 22f);
        StyleButton(canvasTransform.Find("QuitButton"), "QUIT", new Vector2(0f, -124f), new Vector2(300f, 56f), CloudWhite, DarkInk, 22f);

        // Style mode selection buttons (fix GameObject-name labels & overlap)
        StyleButton(canvasTransform.Find("PlayerVsAIButton"), "VS AI", new Vector2(0f, 30f), new Vector2(340f, 70f), AmberAccent, DarkInk, 25f);
        StyleButton(canvasTransform.Find("PlayerVsPlayerButton"), "2 PLAYERS", new Vector2(0f, -54f), new Vector2(300f, 56f), CloudWhite, DarkInk, 22f);

        GameObject modeBackObj = CreateModeBackButton(canvasTransform, btnSprite, uiFont, menuController);

        // Style SettingsPanel to match Bright Arcade Rink
        StyleSettingsPanel(canvasTransform.Find("SettingsPanel"), btnSprite);

        return modeBackObj;
    }

    private void Update()
    {
        if (puckRect == null || leftPaddleRect == null || rightPaddleRect == null)
            return;

        float dt = Time.unscaledDeltaTime;
        if (dt > 0.05f)
            dt = 0.05f;

        puckPos += puckVel * dt;

        float maxX = rinkHalfSize.x - puckRadius;
        float maxY = rinkHalfSize.y - puckRadius;

        if (puckPos.x > maxX)
        {
            puckPos.x = maxX;
            puckVel.x = -Mathf.Abs(puckVel.x);
        }
        else if (puckPos.x < -maxX)
        {
            puckPos.x = -maxX;
            puckVel.x = Mathf.Abs(puckVel.x);
        }

        if (puckPos.y > maxY)
        {
            puckPos.y = maxY;
            puckVel.y = -Mathf.Abs(puckVel.y);
        }
        else if (puckPos.y < -maxY)
        {
            puckPos.y = -maxY;
            puckVel.y = Mathf.Abs(puckVel.y);
        }

        // Smoothly move showcase paddles toward puck Y inside their own half
        Vector2 leftPos = leftPaddleRect.anchoredPosition;
        Vector2 rightPos = rightPaddleRect.anchoredPosition;

        float paddleMaxY = rinkHalfSize.y - paddleRadius - 12f;
        float targetLeftY = Mathf.Clamp(puckPos.y * 0.85f, -paddleMaxY, paddleMaxY);
        float targetRightY = Mathf.Clamp(puckPos.y * 0.85f, -paddleMaxY, paddleMaxY);

        float targetLeftX = puckPos.x < 0f ? Mathf.Clamp(puckPos.x - 50f, -rinkHalfSize.x + 65f, -80f) : -360f;
        float targetRightX = puckPos.x > 0f ? Mathf.Clamp(puckPos.x + 50f, 80f, rinkHalfSize.x - 65f) : 360f;

        leftPos = Vector2.Lerp(leftPos, new Vector2(targetLeftX, targetLeftY), dt * 4.5f);
        rightPos = Vector2.Lerp(rightPos, new Vector2(targetRightX, targetRightY), dt * 4.5f);

        BounceOffPaddle(leftPos);
        BounceOffPaddle(rightPos);

        puckRect.anchoredPosition = puckPos;
        leftPaddleRect.anchoredPosition = leftPos;
        rightPaddleRect.anchoredPosition = rightPos;
    }

    private void BounceOffPaddle(Vector2 paddlePos)
    {
        Vector2 delta = puckPos - paddlePos;
        float minDist = puckRadius + paddleRadius;
        float dist = delta.magnitude;
        if (dist < minDist && dist > 0.001f)
        {
            Vector2 normal = delta / dist;
            puckPos = paddlePos + normal * minDist;
            float speed = Mathf.Clamp(puckVel.magnitude * 1.02f, 260f, 420f);
            puckVel = Vector2.Reflect(puckVel, normal).normalized * speed;
        }
    }

    private void BuildAnimatedMiniRink(Transform bgTransform)
    {
        if (bgTransform.Find("MiniRinkContainer") != null)
            return;

        Sprite circleSprite = GetCircleSprite();
        GameObject rinkRoot = CreateUIObject("MiniRinkContainer", bgTransform);
        RectTransform rinkRootRect = rinkRoot.GetComponent<RectTransform>();
        rinkRootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rinkRootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rinkRootRect.anchoredPosition = Vector2.zero;
        rinkRootRect.sizeDelta = rinkHalfSize * 2f;

        // Mint rink floor
        GameObject floor = CreateUIObject("RinkFloor", rinkRoot.transform);
        StretchFull(floor.GetComponent<RectTransform>());
        var floorImg = floor.AddComponent<UnityEngine.UI.Image>();
        floorImg.color = RinkFill;
        floorImg.raycastTarget = false;

        var floorOutline = floor.AddComponent<UnityEngine.UI.Outline>();
        floorOutline.effectColor = RinkLine;
        floorOutline.effectDistance = new Vector2(4f, -4f);

        // Center divider line
        GameObject midLine = CreateUIObject("CenterLine", rinkRoot.transform);
        RectTransform midRect = midLine.GetComponent<RectTransform>();
        midRect.anchorMin = new Vector2(0.5f, 0f);
        midRect.anchorMax = new Vector2(0.5f, 1f);
        midRect.anchoredPosition = Vector2.zero;
        midRect.sizeDelta = new Vector2(4f, 0f);
        var midImg = midLine.AddComponent<UnityEngine.UI.Image>();
        midImg.color = RinkLine;
        midImg.raycastTarget = false;

        // Center face-off circle
        GameObject centerCircle = CreateUIObject("CenterCircle", rinkRoot.transform);
        RectTransform ccRect = centerCircle.GetComponent<RectTransform>();
        ccRect.anchorMin = new Vector2(0.5f, 0.5f);
        ccRect.anchorMax = new Vector2(0.5f, 0.5f);
        ccRect.anchoredPosition = Vector2.zero;
        ccRect.sizeDelta = new Vector2(150f, 150f);
        var ccImg = centerCircle.AddComponent<UnityEngine.UI.Image>();
        ccImg.sprite = circleSprite;
        ccImg.color = new Color(0f, 0.898f, 1f, 0.16f);
        ccImg.raycastTarget = false;

        // Left & right goal bars
        CreateGoalBar(rinkRoot.transform, "LeftGoal", new Vector2(-rinkHalfSize.x + 6f, 0f), BluePaddle);
        CreateGoalBar(rinkRoot.transform, "RightGoal", new Vector2(rinkHalfSize.x - 6f, 0f), CoralPaddle);

        // Paddles & Puck
        leftPaddleRect = CreateCirclePiece(rinkRoot.transform, "ShowcaseLeftPaddle", new Vector2(-360f, 0f), paddleRadius * 2f, BluePaddle, circleSprite);
        rightPaddleRect = CreateCirclePiece(rinkRoot.transform, "ShowcaseRightPaddle", new Vector2(360f, 0f), paddleRadius * 2f, CoralPaddle, circleSprite);
        puckRect = CreateCirclePiece(rinkRoot.transform, "ShowcasePuck", puckPos, puckRadius * 2f, AmberAccent, circleSprite);
    }

    private void CreateGoalBar(Transform parent, string name, Vector2 pos, Color color)
    {
        GameObject bar = CreateUIObject(name, parent);
        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(12f, 170f);
        var img = bar.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private RectTransform CreateCirclePiece(Transform parent, string name, Vector2 pos, float diameter, Color color, Sprite sprite)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(diameter, diameter);
        var img = obj.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return rect;
    }

    private GameObject CreateCard(Transform parent, string name, Vector2 size, Sprite sprite)
    {
        GameObject card = CreateUIObject(name, parent);
        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 18f);
        rect.sizeDelta = size;

        var img = card.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = CardSurface;
        img.raycastTarget = false;

        var outline = card.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = CardBorder;
        outline.effectDistance = new Vector2(2f, -2f);

        return card;
    }

    private void CreateSubtitle(Transform parent, int siblingIndex, TMP_FontAsset font)
    {
        GameObject obj = CreateUIObject("MenuSubtitle", parent);
        obj.transform.SetSiblingIndex(siblingIndex);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 118f);
        rect.sizeDelta = new Vector2(420f, 34f);

        var tmp = obj.AddComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;
        tmp.text = "WEBCAM HAND TRACKING";
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = MintText;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private void StyleButton(
        Transform btnTransform,
        string label,
        Vector2 position,
        Vector2 size,
        Color bgColor,
        Color textColor,
        float fontSize)
    {
        if (btnTransform == null)
            return;

        RectTransform rect = btnTransform.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        if (btnTransform.TryGetComponent<UnityEngine.UI.Image>(out var img))
        {
            img.color = bgColor;
        }

        if (btnTransform.TryGetComponent<UnityEngine.UI.Button>(out var btn))
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.96f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.84f, 0.90f, 1f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;
        }

        TMP_Text tmp = btnTransform.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = label;
            tmp.color = textColor;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        if (btnTransform.GetComponent<UIButtonBounce>() == null)
            btnTransform.gameObject.AddComponent<UIButtonBounce>();
    }

    private GameObject CreateModeBackButton(
        Transform parent,
        Sprite sprite,
        TMP_FontAsset font,
        MainMenuController menuController)
    {
        GameObject btnObj = CreateUIObject("ModeBackButton", parent);
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -124f);
        rect.sizeDelta = new Vector2(300f, 56f);

        var img = btnObj.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = SliderTrack;
        img.raycastTarget = true;

        var outline = btnObj.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = CardBorder;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var btn = btnObj.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(menuController.HideGameModes);

        GameObject lblObj = CreateUIObject("Label", btnObj.transform);
        StretchFull(lblObj.GetComponent<RectTransform>());
        var tmp = lblObj.AddComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;
        tmp.text = "BACK";
        tmp.fontSize = 20f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = CloudWhite;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        btnObj.AddComponent<UIButtonBounce>();
        btnObj.SetActive(false);

        return btnObj;
    }

    private void StyleSettingsPanel(Transform panelTransform, Sprite sprite)
    {
        if (panelTransform == null)
            return;

        if (panelTransform.TryGetComponent<UnityEngine.UI.Image>(out var panelImg))
        {
            panelImg.color = CardSurface;
            if (sprite != null && panelImg.sprite == null)
                panelImg.sprite = sprite;
        }

        if (panelTransform.GetComponent<UnityEngine.UI.Outline>() == null)
        {
            var outline = panelTransform.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = CardBorder;
            outline.effectDistance = new Vector2(2f, -2f);
        }

        Transform sliderTransform = panelTransform.Find("SensitivitySlider");
        if (sliderTransform != null)
        {
            Transform bg = sliderTransform.Find("Background");
            if (bg != null && bg.TryGetComponent<UnityEngine.UI.Image>(out var bgImg))
                bgImg.color = SliderTrack;

            Transform fill = sliderTransform.Find("Fill Area/Fill");
            if (fill != null && fill.TryGetComponent<UnityEngine.UI.Image>(out var fillImg))
                fillImg.color = AmberAccent;
        }

        Transform backBtn = panelTransform.Find("BackButton");
        StyleButton(backBtn, "BACK", new Vector2(0f, -170f), new Vector2(240f, 54f), AmberAccent, DarkInk, 22f);

        Transform dropdownTransform = panelTransform.Find("DifficultyDropdown");
        if (dropdownTransform != null)
        {
            if (dropdownTransform.TryGetComponent<UnityEngine.UI.Image>(out var ddImg))
                ddImg.color = SliderTrack;

            if (dropdownTransform.GetComponent<UnityEngine.UI.Outline>() == null)
            {
                var ddOutline = dropdownTransform.gameObject.AddComponent<UnityEngine.UI.Outline>();
                ddOutline.effectColor = CardBorder;
                ddOutline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            Transform ddLabel = dropdownTransform.Find("Label");
            if (ddLabel != null && ddLabel.TryGetComponent<TMP_Text>(out var ddTmp))
                ddTmp.color = CloudWhite;

            Transform template = dropdownTransform.Find("Template");
            if (template != null)
            {
                if (template.TryGetComponent<UnityEngine.UI.Image>(out var tmplImg))
                    tmplImg.color = CardSurface;

                Transform itemBg = template.Find("Viewport/Content/Item/Item Background");
                if (itemBg != null && itemBg.TryGetComponent<UnityEngine.UI.Image>(out var itemBgImg))
                    itemBgImg.color = SliderTrack;

                Transform itemLabel = template.Find("Viewport/Content/Item/Item Label");
                if (itemLabel != null && itemLabel.TryGetComponent<TMP_Text>(out var itemTmp))
                    itemTmp.color = CloudWhite;
            }
        }
    }

    private static Sprite GetButtonSprite(Transform canvasTransform)
    {
        var existingBtn = canvasTransform.GetComponentInChildren<UnityEngine.UI.Button>(true);
        if (existingBtn != null && existingBtn.TryGetComponent<UnityEngine.UI.Image>(out var img))
            return img.sprite;
        return null;
    }

    private static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null)
            return cachedCircleSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float center = (size - 1) * 0.5f;
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01((radius - dist) * 1.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        cachedCircleSprite = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f)
        );
        return cachedCircleSprite;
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
