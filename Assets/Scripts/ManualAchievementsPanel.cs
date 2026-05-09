using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum AchievementMetric
{
    HasCharacter,
    PlayerLevel,
    GoldOwned,
    TotalEnemyKills,
    UniqueEnemiesDefeated,
    AreaReached,
    BossesCleared,
    PerfectStrikes,
    SkillTreePointsEarned,
    PlayerDeaths,
    ShopPurchases,
    RareItemsReceived,
    EpicItemsReceived,
    AncientItemsReceived,
    MythicItemsReceived,
    RareSoulsReceived,
    EpicSoulsReceived,
    LegendSoulsReceived,
    AncientSoulsReceived,
    MythicSoulsReceived
}

[Serializable]
public class AchievementDefinition
{
    public string id;
    public string title;
    [TextArea(2, 4)] public string description;
    public Sprite icon;
    public AchievementMetric metric;
    public int targetValue = 1;
}

public struct AchievementViewData
{
    public string id;
    public string title;
    public string description;
    public Sprite icon;
    public bool isUnlocked;
    public int currentValue;
    public int targetValue;
    public string progressText;
}

public class ManualAchievementsPanel
{
    private const string GeneratedEntryPrefix = "GeneratedAchievementEntry_";

    private readonly Button openButton;
    private readonly GameObject panelObject;
    private readonly Button closeButton;
    private readonly Transform listParent;
    private readonly ScrollRect assignedScrollRect;
    private readonly GameObject entryPrefab;
    private readonly Func<IReadOnlyList<AchievementViewData>> getAchievements;
    private readonly Action playClick;

    private ScrollRect activeScrollRect;
    private bool isBound;
    private bool warnedMissingPanel;
    private bool warnedMissingListParent;
    private bool warnedMissingEntryPrefab;
    private bool warnedMissingScrollRect;
    private bool warnedEmptyAchievements;

    public ManualAchievementsPanel(
        Button openButton,
        GameObject panelObject,
        Button closeButton,
        Transform listParent,
        ScrollRect assignedScrollRect,
        GameObject entryPrefab,
        Func<IReadOnlyList<AchievementViewData>> getAchievements,
        Action playClick)
    {
        this.openButton = openButton;
        this.panelObject = panelObject;
        this.closeButton = closeButton;
        this.listParent = listParent;
        this.assignedScrollRect = assignedScrollRect;
        this.entryPrefab = entryPrefab;
        this.getAchievements = getAchievements;
        this.playClick = playClick;
    }

    public void Bind()
    {
        if (isBound) return;
        isBound = true;

        AddButtonListener(openButton, Show);
        AddButtonListener(closeButton, Hide);
        ConfigureScrollRect();

        if (panelObject != null) panelObject.SetActive(false);
    }

    public void Show()
    {
        if (panelObject == null)
        {
            WarnOnce(ref warnedMissingPanel, "Achievements panel is not assigned. Create the panel in the main scene and drag it into GameFlowController.");
            return;
        }

        panelObject.SetActive(true);
        panelObject.transform.SetAsLastSibling();
        RebuildList();
        RefreshScrollContentSize(true);
    }

    public void Hide()
    {
        if (panelObject != null) panelObject.SetActive(false);
    }

    private void AddButtonListener(Button button, Action action)
    {
        if (button == null) return;

        button.onClick.AddListener(() =>
        {
            playClick?.Invoke();
            action?.Invoke();
        });
    }

    private void RebuildList()
    {
        if (listParent == null)
        {
            WarnOnce(ref warnedMissingListParent, "Achievements list parent is not assigned. Drag the Content/List transform into GameFlowController.");
            return;
        }

        ClearGeneratedEntries();

        if (entryPrefab == null)
        {
            WarnOnce(ref warnedMissingEntryPrefab, "Achievement entry prefab is not assigned. Make one entry UI prefab and drag it into GameFlowController.");
            return;
        }

        IReadOnlyList<AchievementViewData> achievements = getAchievements != null ? getAchievements.Invoke() : null;
        if (achievements == null || achievements.Count == 0)
        {
            WarnOnce(ref warnedEmptyAchievements, "No achievements are configured.");
            return;
        }

        for (int i = 0; i < achievements.Count; i++)
        {
            CreateEntry(achievements[i], i);
        }

        RefreshScrollContentSize(true);
    }

    private void ConfigureScrollRect()
    {
        if (listParent == null) return;

        RectTransform contentRect = listParent as RectTransform;
        if (contentRect == null) return;

        activeScrollRect = assignedScrollRect != null
            ? assignedScrollRect
            : listParent.GetComponentInParent<ScrollRect>(true);

        if (activeScrollRect == null)
        {
            WarnOnce(ref warnedMissingScrollRect, "Achievements ScrollRect is not assigned. Put the list content inside a Scroll View or drag the ScrollRect into GameFlowController.");
            return;
        }

        activeScrollRect.content = contentRect;
        activeScrollRect.horizontal = false;
        activeScrollRect.vertical = true;
        activeScrollRect.movementType = ScrollRect.MovementType.Clamped;
        activeScrollRect.inertia = true;
        activeScrollRect.decelerationRate = 0.135f;
        activeScrollRect.scrollSensitivity = 28f;

        if (activeScrollRect.viewport == null)
        {
            RectTransform viewport = contentRect.parent as RectTransform;
            if (viewport != null) activeScrollRect.viewport = viewport;
        }

        EnsureContentLayoutForScrolling(contentRect);
    }

    private void EnsureContentLayoutForScrolling(RectTransform contentRect)
    {
        if (contentRect == null) return;

        if (contentRect.GetComponent<LayoutGroup>() == null)
        {
            VerticalLayoutGroup layout = contentRect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 10f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        ContentSizeFitter fitter = contentRect.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = contentRect.gameObject.AddComponent<ContentSizeFitter>();
        }

        if (fitter.verticalFit == ContentSizeFitter.FitMode.Unconstrained)
        {
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
    }

    private void RefreshScrollContentSize(bool resetToTop)
    {
        ConfigureScrollRect();

        if (activeScrollRect == null || listParent == null) return;

        RectTransform contentRect = listParent as RectTransform;
        if (contentRect == null) return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        RectTransform viewportRect = activeScrollRect.viewport != null
            ? activeScrollRect.viewport
            : contentRect.parent as RectTransform;

        if (viewportRect != null)
        {
            float preferredHeight = LayoutUtility.GetPreferredHeight(contentRect);
            float viewportHeight = viewportRect.rect.height;
            if (preferredHeight > 0f || viewportHeight > 0f)
            {
                contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewportHeight, preferredHeight));
            }
        }

        if (resetToTop) activeScrollRect.verticalNormalizedPosition = 1f;

        Canvas.ForceUpdateCanvases();
    }

    private void ClearGeneratedEntries()
    {
        for (int i = listParent.childCount - 1; i >= 0; i--)
        {
            Transform child = listParent.GetChild(i);
            if (child == null || !child.name.StartsWith(GeneratedEntryPrefix, StringComparison.Ordinal)) continue;
            DestroyObject(child.gameObject);
        }
    }

    private void CreateEntry(AchievementViewData data, int index)
    {
        GameObject entry = UnityEngine.Object.Instantiate(entryPrefab, listParent);
        entry.name = $"{GeneratedEntryPrefix}{index + 1:00}_{SanitizeName(data.title)}";
        entry.SetActive(true);

        TextMeshProUGUI[] texts = entry.GetComponentsInChildren<TextMeshProUGUI>(true);
        TextMeshProUGUI titleText = FindTextByName(texts, "title", "name");
        TextMeshProUGUI descriptionText = FindTextByName(texts, "description", "desc", "body");
        TextMeshProUGUI progressText = FindTextByName(texts, "progress", "status", "state");

        if (titleText == null) titleText = FirstUnusedText(texts);
        if (descriptionText == null) descriptionText = FirstUnusedText(texts, titleText);

        if (titleText != null) titleText.text = data.title ?? string.Empty;
        if (descriptionText != null) descriptionText.text = BuildAchievementSummary(data);
        HideProgressText(progressText);
        ReserveProgressBarSpace(entry, descriptionText);

        Image iconImage = FindIconImage(entry);
        if (iconImage != null && data.icon != null)
        {
            iconImage.sprite = data.icon;
            iconImage.preserveAspect = true;
            iconImage.enabled = true;
        }

        ConfigureProgressBar(entry, data);
        ConfigureAchievementTooltip(entry, titleText, descriptionText, progressText, data);
        ApplyEntryVisualState(entry, data.isUnlocked, titleText, descriptionText, progressText);
    }

    private static string BuildAchievementSummary(AchievementViewData data)
    {
        return string.Empty;
    }

    private static void ConfigureAchievementTooltip(
        GameObject entry,
        TextMeshProUGUI titleText,
        TextMeshProUGUI descriptionText,
        TextMeshProUGUI progressText,
        AchievementViewData data)
    {
        string title = string.IsNullOrWhiteSpace(data.title) ? "Achievement" : data.title.Trim();
        string body = string.IsNullOrWhiteSpace(data.description) ? GetProgressLabel(data) : $"{data.description.Trim()}\n{GetProgressLabel(data)}";

        ConfigureTooltipTarget(entry, title, body);
        ConfigureTooltipTarget(titleText != null ? titleText.gameObject : null, title, body);
        ConfigureTooltipTarget(descriptionText != null ? descriptionText.gameObject : null, title, body);
        if (progressText != null && progressText.gameObject.activeInHierarchy)
        {
            ConfigureTooltipTarget(progressText.gameObject, title, body);
        }
    }

    private static void ConfigureTooltipTarget(GameObject target, string title, string body)
    {
        if (target == null) return;

        Graphic graphic = target.GetComponent<Graphic>();
        if (graphic != null) graphic.raycastTarget = true;

        HoverTooltipTarget tooltip = target.GetComponent<HoverTooltipTarget>() ?? target.AddComponent<HoverTooltipTarget>();
        tooltip.SetStaticContent(title, body);
    }

    private static string GetProgressLabel(AchievementViewData data)
    {
        return data.isUnlocked ? "Unlocked" : data.progressText;
    }

    private static void HideProgressText(TextMeshProUGUI progressText)
    {
        if (progressText == null) return;

        progressText.text = string.Empty;
        progressText.raycastTarget = false;
        progressText.gameObject.SetActive(false);
    }

    private static float GetProgress01(AchievementViewData data)
    {
        int target = Mathf.Max(1, data.targetValue);
        int current = Mathf.Clamp(data.currentValue, 0, target);
        return Mathf.Clamp01((float)current / target);
    }

    private static void ApplyEntryVisualState(
        GameObject entry,
        bool isUnlocked,
        TextMeshProUGUI titleText,
        TextMeshProUGUI descriptionText,
        TextMeshProUGUI progressText)
    {
        if (entry == null) return;

        CanvasGroup canvasGroup = entry.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = entry.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        Color titleColor = isUnlocked ? new Color32(0x1B, 0x12, 0x08, 0xFF) : new Color32(0x2A, 0x25, 0x20, 0xFF);
        Color bodyColor = isUnlocked ? new Color32(0x25, 0x1B, 0x10, 0xFF) : new Color32(0x35, 0x32, 0x2D, 0xFF);
        Color progressColor = isUnlocked ? new Color32(0x2C, 0x6E, 0x20, 0xFF) : new Color32(0x72, 0x55, 0x2A, 0xFF);

        if (titleText != null) titleText.color = titleColor;
        if (descriptionText != null) descriptionText.color = bodyColor;
        if (progressText != null) progressText.color = progressColor;

        ConfigureLockedOverlay(entry, isUnlocked);
    }

    private static void ConfigureLockedOverlay(GameObject entry, bool isUnlocked)
    {
        if (entry == null) return;

        Transform existingOverlay = FindChildByExactName(entry.transform, "GeneratedLockedOverlay");
        GameObject overlayObject = existingOverlay != null ? existingOverlay.gameObject : null;

        if (overlayObject == null)
        {
            overlayObject = new GameObject("GeneratedLockedOverlay", typeof(RectTransform));
            overlayObject.layer = entry.layer;
            overlayObject.transform.SetParent(entry.transform, false);

            RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            Image overlayImage = overlayObject.AddComponent<Image>();
            overlayImage.color = new Color32(0x20, 0x20, 0x20, 0x38);
            overlayImage.raycastTarget = false;
        }

        overlayObject.SetActive(!isUnlocked);
        overlayObject.transform.SetAsLastSibling();
    }

    private static TextMeshProUGUI EnsureProgressText(GameObject entry, TextMeshProUGUI existing, TextMeshProUGUI template)
    {
        if (entry == null || existing != null) return existing;

        Transform found = FindChildByExactName(entry.transform, "GeneratedProgressText", "ProgressText", "Progress");
        TextMeshProUGUI progressText = found != null ? found.GetComponent<TextMeshProUGUI>() : null;
        if (progressText != null) return progressText;

        GameObject textObject = new GameObject("GeneratedProgressText", typeof(RectTransform));
        textObject.layer = entry.layer;
        textObject.transform.SetParent(entry.transform, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(190f, 8f);
        rect.offsetMax = new Vector2(-60f, 32f);

        progressText = textObject.AddComponent<TextMeshProUGUI>();
        if (template != null)
        {
            progressText.font = template.font;
            progressText.fontSharedMaterial = template.fontSharedMaterial;
            progressText.fontStyle = FontStyles.Bold;
            progressText.fontSize = Mathf.Clamp(template.fontSize * 0.6f, 18f, 24f);
        }
        else
        {
            progressText.fontStyle = FontStyles.Bold;
            progressText.fontSize = 20f;
        }

        progressText.alignment = TextAlignmentOptions.MidlineRight;
        progressText.textWrappingMode = TextWrappingModes.NoWrap;
        progressText.overflowMode = TextOverflowModes.Ellipsis;
        progressText.raycastTarget = false;
        progressText.margin = Vector4.zero;

        return progressText;
    }

    private static void ReserveProgressBarSpace(GameObject entry, TextMeshProUGUI descriptionText)
    {
        if (entry == null || descriptionText == null) return;

        RectTransform entryRect = entry.transform as RectTransform;
        RectTransform descriptionRect = descriptionText.rectTransform;
        if (entryRect == null || descriptionRect == null) return;

        float entryHeight = entryRect.rect.height;
        if (entryHeight <= 0f) entryHeight = entryRect.sizeDelta.y;
        if (entryHeight <= 0f) return;

        float entryBottomY = -entryHeight * entryRect.pivot.y;
        float reservedTopY = entryBottomY + 38f;
        float descriptionTopY = descriptionRect.anchoredPosition.y + descriptionRect.sizeDelta.y * (1f - descriptionRect.pivot.y);
        float descriptionBottomY = descriptionRect.anchoredPosition.y - descriptionRect.sizeDelta.y * descriptionRect.pivot.y;

        if (descriptionBottomY >= reservedTopY) return;

        float newHeight = Mathf.Max(28f, descriptionTopY - reservedTopY);
        descriptionRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, newHeight);
        descriptionRect.anchoredPosition = new Vector2(
            descriptionRect.anchoredPosition.x,
            reservedTopY + newHeight * descriptionRect.pivot.y);
    }

    private static void ConfigureProgressBar(GameObject entry, AchievementViewData data)
    {
        if (entry == null) return;

        Slider slider = FindProgressSlider(entry);
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = GetProgress01(data);
            slider.interactable = false;
            return;
        }

        Image fillImage = EnsureProgressFillImage(entry);
        if (fillImage == null) return;

        fillImage.fillAmount = GetProgress01(data);
        fillImage.color = data.isUnlocked
            ? new Color32(0x48, 0xA8, 0x3A, 0xFF)
            : new Color32(0xD2, 0x9A, 0x3B, 0xFF);
    }

    private static Slider FindProgressSlider(GameObject entry)
    {
        if (entry == null) return null;

        Slider[] sliders = entry.GetComponentsInChildren<Slider>(true);
        if (sliders == null) return null;

        for (int i = 0; i < sliders.Length; i++)
        {
            Slider slider = sliders[i];
            if (slider == null) continue;

            string objectName = slider.gameObject.name.ToLowerInvariant();
            if (objectName.Contains("progress") || objectName.Contains("bar")) return slider;
        }

        return sliders.Length > 0 ? sliders[0] : null;
    }

    private static Image EnsureProgressFillImage(GameObject entry)
    {
        Transform fillTransform = FindChildByExactName(entry.transform, "GeneratedProgressFill", "ProgressFill");
        Image fillImage = fillTransform != null ? fillTransform.GetComponent<Image>() : null;
        if (fillImage != null) return fillImage;

        Transform barTransform = FindChildByExactName(entry.transform, "GeneratedProgressBar", "ProgressBar");
        Image barBackground = barTransform != null ? barTransform.GetComponent<Image>() : null;

        if (barTransform == null)
        {
            GameObject barObject = new GameObject("GeneratedProgressBar", typeof(RectTransform));
            barObject.layer = entry.layer;
            barObject.transform.SetParent(entry.transform, false);
            barTransform = barObject.transform;
            barBackground = barObject.AddComponent<Image>();
        }
        else if (barBackground == null)
        {
            barBackground = barTransform.gameObject.AddComponent<Image>();
        }

        RectTransform barRect = barTransform as RectTransform;
        if (barRect == null) return null;

        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(1f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.offsetMin = new Vector2(190f, 12f);
        barRect.offsetMax = new Vector2(-60f, 26f);

        barBackground.color = new Color32(0x1B, 0x16, 0x10, 0xB8);
        barBackground.raycastTarget = false;

        GameObject fillObject = new GameObject("GeneratedProgressFill", typeof(RectTransform));
        fillObject.layer = entry.layer;
        fillObject.transform.SetParent(barTransform, false);

        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        fillImage = fillObject.AddComponent<Image>();
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;
        fillImage.raycastTarget = false;

        return fillImage;
    }

    private static TextMeshProUGUI FindTextByName(TextMeshProUGUI[] texts, params string[] nameParts)
    {
        if (texts == null || nameParts == null) return null;

        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];
            if (text == null) continue;

            string objectName = text.gameObject.name.ToLowerInvariant();
            for (int j = 0; j < nameParts.Length; j++)
            {
                if (objectName.Contains(nameParts[j])) return text;
            }
        }

        return null;
    }

    private static TextMeshProUGUI FirstUnusedText(TextMeshProUGUI[] texts, params TextMeshProUGUI[] used)
    {
        if (texts == null) return null;

        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];
            if (text == null || ContainsText(used, text)) continue;
            return text;
        }

        return null;
    }

    private static bool ContainsText(TextMeshProUGUI[] texts, TextMeshProUGUI target)
    {
        if (texts == null || target == null) return false;

        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == target) return true;
        }

        return false;
    }

    private static Image FindIconImage(GameObject entry)
    {
        if (entry == null) return null;

        Image[] images = entry.GetComponentsInChildren<Image>(true);
        if (images == null || images.Length == 0) return null;

        Image namedIcon = FindImageByName(images, entry, "icon", "badge", "image");
        if (namedIcon != null) return namedIcon;

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image != null && image.gameObject != entry) return image;
        }

        return null;
    }

    private static Image FindImageByName(Image[] images, GameObject root, params string[] nameParts)
    {
        if (images == null || nameParts == null) return null;

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null || image.gameObject == root) continue;

            string objectName = image.gameObject.name.ToLowerInvariant();
            for (int j = 0; j < nameParts.Length; j++)
            {
                if (objectName.Contains(nameParts[j])) return image;
            }
        }

        return null;
    }

    private static Transform FindChildByExactName(Transform root, params string[] names)
    {
        if (root == null || names == null) return null;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child == null) continue;

            for (int j = 0; j < names.Length; j++)
            {
                if (string.Equals(child.name, names[j], StringComparison.OrdinalIgnoreCase)) return child;
            }

            Transform nested = FindChildByExactName(child, names);
            if (nested != null) return nested;
        }

        return null;
    }

    private static string SanitizeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "Achievement";

        char[] chars = value.Trim().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
        }

        return new string(chars);
    }

    private static void DestroyObject(GameObject target)
    {
        if (target == null) return;

        if (Application.isPlaying) UnityEngine.Object.Destroy(target);
        else UnityEngine.Object.DestroyImmediate(target);
    }

    private static void WarnOnce(ref bool flag, string message)
    {
        if (flag) return;
        flag = true;
        Debug.LogWarning($"[Achievements] {message}");
    }
}
