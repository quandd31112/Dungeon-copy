using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SoulPanel
{
    private const string LogPrefix = "[Soul]";

    private readonly GameSceneUIStyler.SoulPanelRefs refs;
    private readonly GameFlowView gameFlowView;
    private readonly Func<EnemyConfig[]> getAllEnemyConfigs;
    private readonly Func<string, int> getEnemyKillCount;
    private readonly Func<EnemyConfig, bool> isSoulUnlocked;
    private readonly Func<float> getMaxHp;
    private readonly Action<float> adjustHpAfterChange;
    private readonly Action<string> updateUi;
    private readonly Action onSoulChanged;

    private readonly Dictionary<EnemyConfig, GameObject> soulCardObjects = new Dictionary<EnemyConfig, GameObject>();
    private EnemyConfig selectedSoul;
    private EnemyConfig equippedSoul;
    private string pendingEquippedSoulId = string.Empty;
    private ScrollRect soulDetailScrollRect;
    private RectTransform soulDetailViewportRect;

    public SoulPanel(
        GameSceneUIStyler.SoulPanelRefs refs,
        GameFlowView gameFlowView,
        Func<EnemyConfig[]> getAllEnemyConfigs,
        Func<string, int> getEnemyKillCount,
        Func<EnemyConfig, bool> isSoulUnlocked,
        Func<float> getMaxHp,
        Action<float> adjustHpAfterChange,
        Action<string> updateUi,
        Action onSoulChanged)
    {
        this.refs = refs;
        this.gameFlowView = gameFlowView;
        this.getAllEnemyConfigs = getAllEnemyConfigs;
        this.getEnemyKillCount = getEnemyKillCount;
        this.isSoulUnlocked = isSoulUnlocked;
        this.getMaxHp = getMaxHp;
        this.adjustHpAfterChange = adjustHpAfterChange;
        this.updateUi = updateUi;
        this.onSoulChanged = onSoulChanged;

        ConfigureStaticTooltips();
        EnsureSoulDetailScrollView();
    }

    public void Open()
    {
        Debug.Log($"{LogPrefix} Open panel.");
        ResolveEquippedSoulFromPendingId();
        if (gameFlowView != null) gameFlowView.ShowSoulPanel();
        EnsureSoulDetailScrollView();
        EnsureSelection();
        UpdatePanel();
    }

    public void Close()
    {
        Debug.Log($"{LogPrefix} Close panel.");
        if (gameFlowView != null) gameFlowView.HideSoulPanel();
    }

    public void Reset()
    {
        Debug.Log($"{LogPrefix} Reset soul state.");
        selectedSoul = null;
        equippedSoul = null;
        pendingEquippedSoulId = string.Empty;
        UpdatePanel();
    }

    public void RefreshLiveVisuals()
    {
        if (refs == null || refs.panelObject == null || !refs.panelObject.activeInHierarchy) return;

        RefreshCollectionProgressText();
        RefreshSelectionUI();
        RefreshCardSelectionVisuals();
    }

    public void LoadSavedData(SavedSoulData savedSoul)
    {
        pendingEquippedSoulId = savedSoul != null ? savedSoul.soulId ?? string.Empty : string.Empty;
        equippedSoul = null;
        ResolveEquippedSoulFromPendingId();
        EnsureSelection();
        UpdatePanel();
    }

    public SavedSoulData GetSavedData()
    {
        return new SavedSoulData
        {
            soulId = GetEquippedSoulId()
        };
    }

    public string GetEquippedSoulId()
    {
        return equippedSoul != null ? EnemySoulUtility.GetSoulId(equippedSoul) : string.Empty;
    }

    public EnemyConfig GetEquippedSoulConfig() => equippedSoul;

    public float GetEquippedHpBonus() => GetEquippedSoulData().HpBonus;
    public float GetEquippedAttackBonus() => GetEquippedSoulData().AttackBonus;
    public float GetEquippedArmorBonus() => GetEquippedSoulData().ArmorBonus;
    public float GetEquippedArmorPenetrationBonus() => GetEquippedSoulData().ArmorPenetrationBonus;
    public float GetEquippedSpeedBonus() => GetEquippedSoulData().SpeedBonus;
    public float GetEquippedEffectResistanceBonus() => GetEquippedSoulData().EffectResistanceBonus;
    public WeaponEffect GetEquippedWeaponEffect() => GetEquippedSoulData().WeaponEffect;
    public float GetEquippedEffectChance() => GetEquippedSoulData().EffectChance;
    public float GetEquippedEffectMagnitude() => GetEquippedSoulData().EffectMagnitude;

    public bool SocketSelectedSoul()
    {
        if (selectedSoul == null)
        {
            UpdateNotice("Select a soul first.");
            return false;
        }

        if (!IsSoulUnlocked(selectedSoul))
        {
            UpdateNotice($"{EnemySoulUtility.Resolve(selectedSoul).DisplayName} is still locked.");
            return false;
        }

        if (equippedSoul == selectedSoul)
        {
            UpdateNotice($"{EnemySoulUtility.Resolve(selectedSoul).DisplayName} is already socketed.");
            return false;
        }

        float previousMaxHp = getMaxHp != null ? getMaxHp() : 1f;
        string replacedName = equippedSoul != null ? EnemySoulUtility.Resolve(equippedSoul).DisplayName : string.Empty;
        equippedSoul = selectedSoul;
        pendingEquippedSoulId = EnemySoulUtility.GetSoulId(equippedSoul);
        adjustHpAfterChange?.Invoke(previousMaxHp);
        onSoulChanged?.Invoke();

        Debug.Log($"{LogPrefix} Socketed soul: {EnemySoulUtility.Resolve(equippedSoul).DisplayName}.");
        UpdateNotice(string.IsNullOrWhiteSpace(replacedName)
            ? $"Socketed {EnemySoulUtility.Resolve(equippedSoul).DisplayName}. Only one soul can be socketed."
            : $"Replaced {replacedName} with {EnemySoulUtility.Resolve(equippedSoul).DisplayName}.");
        UpdatePanel();
        return true;
    }

    public bool UnsocketSelectedSoul()
    {
        if (selectedSoul == null || equippedSoul == null || selectedSoul != equippedSoul)
        {
            UpdateNotice("Select the socketed soul to remove it.");
            return false;
        }

        float previousMaxHp = getMaxHp != null ? getMaxHp() : 1f;
        string displayName = EnemySoulUtility.Resolve(equippedSoul).DisplayName;
        equippedSoul = null;
        pendingEquippedSoulId = string.Empty;
        adjustHpAfterChange?.Invoke(previousMaxHp);
        onSoulChanged?.Invoke();

        Debug.Log($"{LogPrefix} Unsocketed soul: {displayName}.");
        UpdateNotice($"Removed {displayName}.");
        UpdatePanel();
        return true;
    }

    private void UpdatePanel()
    {
        if (refs == null || refs.panelObject == null || !refs.panelObject.activeInHierarchy) return;

        ResolveEquippedSoulFromPendingId();
        RefreshCollectionProgressText();
        RebuildSoulGrid();
        RefreshSelectionUI();
    }

    private void RebuildSoulGrid()
    {
        if (refs.soulsGridParent == null) return;

        soulCardObjects.Clear();
        foreach (Transform child in refs.soulsGridParent)
        {
            GameObject.Destroy(child.gameObject);
        }

        foreach (EnemyConfig enemy in GetSortedSoulConfigs())
        {
            if (enemy == null) continue;

            GameObject cardRoot = CreateSoulCard(enemy);
            soulCardObjects[enemy] = cardRoot;
        }

        RefreshCardSelectionVisuals();
    }

    private List<EnemyConfig> GetSortedSoulConfigs()
    {
        List<EnemyConfig> souls = CollectSoulConfigs();
        souls.Sort((left, right) =>
        {
            bool leftUnlocked = IsSoulUnlocked(left);
            bool rightUnlocked = IsSoulUnlocked(right);
            if (leftUnlocked != rightUnlocked) return rightUnlocked.CompareTo(leftUnlocked);

            UpgradeRarity leftRarity = EnemySoulUtility.Resolve(left).Rarity;
            UpgradeRarity rightRarity = EnemySoulUtility.Resolve(right).Rarity;
            if (leftRarity != rightRarity) return rightRarity.CompareTo(leftRarity);

            int levelCompare = (left != null ? left.level : 0).CompareTo(right != null ? right.level : 0);
            if (levelCompare != 0) return levelCompare;

            string leftName = left != null ? left.enemyName : string.Empty;
            string rightName = right != null ? right.enemyName : string.Empty;
            return string.Compare(leftName, rightName, StringComparison.OrdinalIgnoreCase);
        });

        return souls;
    }

    private List<EnemyConfig> CollectSoulConfigs()
    {
        List<EnemyConfig> souls = new List<EnemyConfig>();
        EnemyConfig[] source = getAllEnemyConfigs != null ? getAllEnemyConfigs.Invoke() : Array.Empty<EnemyConfig>();
        HashSet<string> seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (source == null) return souls;

        for (int i = 0; i < source.Length; i++)
        {
            EnemyConfig enemy = source[i];
            if (enemy == null) continue;

            string soulId = EnemySoulUtility.GetSoulId(enemy);
            if (string.IsNullOrWhiteSpace(soulId) || !seenIds.Add(soulId)) continue;
            souls.Add(enemy);
        }

        return souls;
    }

    private void EnsureSelection()
    {
        if (selectedSoul != null) return;

        if (equippedSoul != null)
        {
            selectedSoul = equippedSoul;
            return;
        }

        List<EnemyConfig> souls = GetSortedSoulConfigs();
        if (souls.Count > 0) selectedSoul = souls[0];
    }

    private void ResolveEquippedSoulFromPendingId()
    {
        if (equippedSoul != null) return;
        if (string.IsNullOrWhiteSpace(pendingEquippedSoulId)) return;

        equippedSoul = EnemySoulUtility.FindBySoulId(pendingEquippedSoulId, getAllEnemyConfigs != null ? getAllEnemyConfigs.Invoke() : Array.Empty<EnemyConfig>());
        if (equippedSoul == null || !IsSoulUnlocked(equippedSoul))
        {
            equippedSoul = null;
            pendingEquippedSoulId = string.Empty;
        }
    }

    private GameObject CreateSoulCard(EnemyConfig enemy)
    {
        GameObject cardRoot = refs.soulCardPrefab != null
            ? GameObject.Instantiate(refs.soulCardPrefab, refs.soulsGridParent)
            : CreateFallbackSoulCard(refs.soulsGridParent);

        cardRoot.name = $"Soul_{EnemySoulUtility.GetSoulId(enemy)}";
        cardRoot.SetActive(true);

        ResolvedSoulData soul = EnemySoulUtility.Resolve(enemy);
        Image iconImage = FindCardIcon(cardRoot);
        TextMeshProUGUI nameText = FindCardNameText(cardRoot);
        TextMeshProUGUI progressText = FindCardProgressText(cardRoot);
        Image frameImage = FindCardFrameImage(cardRoot);
        Button button = cardRoot.GetComponent<Button>() ?? cardRoot.AddComponent<Button>();

        if (iconImage != null)
        {
            GameSceneUIStyler.SetItemIcon(iconImage, soul.Icon);
            bool unlocked = IsSoulUnlocked(enemy);
            iconImage.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.38f);
        }

        if (nameText != null)
        {
            nameText.text = soul.DisplayName.ToUpperInvariant();
            nameText.color = Color.black;
            nameText.outlineColor = Color.clear;
            nameText.outlineWidth = 0f;
        }

        if (progressText != null)
        {
            progressText.text = BuildCardProgressText(enemy);
            progressText.color = IsSoulUnlocked(enemy) ? new Color32(0x18, 0x18, 0x18, 0xFF) : new Color32(0x9E, 0x18, 0x18, 0xFF);
            progressText.outlineColor = Color.clear;
            progressText.outlineWidth = 0f;
        }

        ApplyCardFrame(cardRoot, frameImage, soul.Rarity, selectedSoul == enemy, equippedSoul == enemy);
        ConfigureSoulTooltip(cardRoot, enemy);
        ApplyButtonMotion(button);

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            selectedSoul = enemy;
            Debug.Log($"{LogPrefix} Select soul: {soul.DisplayName}.");
            RefreshSelectionUI();
            RefreshCardSelectionVisuals();
        });

        return cardRoot;
    }

    private void RefreshCardSelectionVisuals()
    {
        foreach (KeyValuePair<EnemyConfig, GameObject> pair in soulCardObjects)
        {
            ResolvedSoulData soul = EnemySoulUtility.Resolve(pair.Key);
            ApplyCardFrame(pair.Value, FindCardFrameImage(pair.Value), soul.Rarity, pair.Key == selectedSoul, pair.Key == equippedSoul);

            TextMeshProUGUI progressText = FindCardProgressText(pair.Value);
            if (progressText != null)
            {
                progressText.text = BuildCardProgressText(pair.Key);
            }
        }
    }

    private void RefreshSelectionUI()
    {
        SetGroupVisible(refs.detailGroup, selectedSoul != null);
        if (selectedSoul == null)
        {
            if (refs.selectedSoulName != null) refs.selectedSoulName.text = "";
            if (refs.selectedSoulStats != null) refs.selectedSoulStats.text = "";
            if (refs.selectedSoulImage != null) GameSceneUIStyler.SetItemIcon(refs.selectedSoulImage, null);
            if (refs.socketButton != null) refs.socketButton.interactable = false;
            if (refs.unsocketButton != null) refs.unsocketButton.interactable = false;
            return;
        }

        ResolvedSoulData soul = EnemySoulUtility.Resolve(selectedSoul);
        bool unlocked = IsSoulUnlocked(selectedSoul);
        bool isEquipped = equippedSoul == selectedSoul;

        if (refs.selectedSoulImage != null)
        {
            GameSceneUIStyler.SetItemIcon(refs.selectedSoulImage, soul.Icon);
            refs.selectedSoulImage.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            ConfigureSoulTooltip(refs.selectedSoulImage.gameObject, selectedSoul);
        }

        if (refs.selectedSoulName != null)
        {
            string status = isEquipped ? " [Socketed]" : unlocked ? string.Empty : " [Locked]";
            refs.selectedSoulName.text = $"{soul.DisplayName}{status}";
            refs.selectedSoulName.color = Color.black;
            refs.selectedSoulName.outlineColor = Color.clear;
            refs.selectedSoulName.outlineWidth = 0f;
        }

        if (refs.selectedSoulStats != null)
        {
            refs.selectedSoulStats.text = BuildSoulSummaryText(selectedSoul);
            ConfigureSelectedSoulDetailTooltip(selectedSoul);
            ResetSoulDetailScroll();
        }

        if (refs.socketButton != null)
        {
            refs.socketButton.interactable = unlocked && !isEquipped;
            SetButtonLabel(refs.socketButton, equippedSoul != null && !isEquipped ? "Replace" : "Socket");
        }

        if (refs.unsocketButton != null)
        {
            refs.unsocketButton.interactable = isEquipped;
            SetButtonLabel(refs.unsocketButton, "Remove");
        }
    }

    private string BuildCardProgressText(EnemyConfig enemy)
    {
        if (enemy == null) return string.Empty;
        if (equippedSoul == enemy) return "SOCKETED";

        int kills = Mathf.Max(0, getEnemyKillCount != null ? getEnemyKillCount(enemy.enemyName) : 0);
        if (IsSoulUnlocked(enemy)) return "AWAKENED";
        return $"{EnemySoulUtility.FormatUnlockChancePercent(EnemySoulUtility.GetUnlockChance(enemy, kills))} DROP";
    }

    private string BuildSoulDetailText(EnemyConfig enemy)
    {
        if (enemy == null) return string.Empty;

        ResolvedSoulData soul = EnemySoulUtility.Resolve(enemy);
        bool unlocked = IsSoulUnlocked(enemy);
        int kills = Mathf.Max(0, getEnemyKillCount != null ? getEnemyKillCount(enemy.enemyName) : 0);

        List<string> lines = new List<string>
        {
            $"Source: {soul.SourceEnemyName}",
            $"Rarity: {EnemySoulUtility.GetRarityLabel(soul.Rarity)}",
            $"Kills: {kills}",
            $"Awaken Chance: {EnemySoulUtility.FormatUnlockChancePercent(EnemySoulUtility.GetUnlockChance(enemy, kills))} per duel",
            "Socket Rule: Only one soul can be active at a time."
        };

        if (!string.IsNullOrWhiteSpace(soul.Description))
        {
            lines.Add("");
            lines.Add(soul.Description);
        }

        lines.Add("");
        lines.Add("Soul Bonus:");

        List<string> statLines = new List<string>();
        AddStatLine(statLines, "HP", soul.HpBonus);
        AddStatLine(statLines, "ATK", soul.AttackBonus);
        AddStatLine(statLines, "DEF", soul.ArmorBonus);
        AddStatLine(statLines, "PEN", soul.ArmorPenetrationBonus);
        AddStatLine(statLines, "SPD", soul.SpeedBonus);
        AddPercentStatLine(statLines, "RES", soul.EffectResistanceBonus);

        if (statLines.Count > 0) lines.AddRange(statLines);
        else lines.Add("- No flat stat bonus");

        if (soul.HasEffect)
        {
            lines.Add("");
            lines.Add("Soul Effect:");
            lines.Add($"- {EnemySoulUtility.DescribeWeaponEffect(soul)}");
        }

        lines.Add("");
        lines.Add("Current Socket Total:");
        lines.AddRange(BuildSoulTotalLines(GetEquippedSoulData()));

        if (unlocked && equippedSoul != enemy)
        {
            lines.Add("");
            lines.Add(equippedSoul != null ? "After Replace:" : "After Socket:");
            lines.AddRange(BuildSoulTotalLines(soul));
        }

        lines.Add("");
        lines.Add(unlocked ? (equippedSoul == enemy ? "Status: Socketed" : "Status: Ready to socket") : "Status: Not awakened yet");
        return string.Join("\n", lines);
    }

    private string BuildSoulSummaryText(EnemyConfig enemy)
    {
        if (enemy == null) return string.Empty;

        ResolvedSoulData soul = EnemySoulUtility.Resolve(enemy);
        bool unlocked = IsSoulUnlocked(enemy);
        int kills = Mathf.Max(0, getEnemyKillCount != null ? getEnemyKillCount(enemy.enemyName) : 0);
        string status = equippedSoul == enemy ? "Socketed" : unlocked ? "Ready" : "Locked";

        List<string> lines = new List<string>
        {
            $"Source: {soul.SourceEnemyName} | {EnemySoulUtility.GetRarityLabel(soul.Rarity)}",
            $"Kills: {kills} | Drop: {EnemySoulUtility.FormatUnlockChancePercent(EnemySoulUtility.GetUnlockChance(enemy, kills))}",
            $"Bonus: {BuildCompactSoulTotal(soul)}",
            $"Status: {status}"
        };

        if (soul.HasEffect)
        {
            lines.Add($"Effect: {EnemySoulUtility.DescribeWeaponEffect(soul)}");
        }

        return string.Join("\n", lines);
    }

    private void ConfigureSoulTooltip(GameObject target, EnemyConfig enemy)
    {
        if (target == null || enemy == null) return;

        Graphic graphic = target.GetComponent<Graphic>();
        if (graphic != null) graphic.raycastTarget = true;

        HoverTooltipTarget tooltip = target.GetComponent<HoverTooltipTarget>() ?? target.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() =>
        {
            ResolvedSoulData soul = EnemySoulUtility.Resolve(enemy);
            return new TooltipContent(soul.DisplayName, BuildSoulDetailText(enemy));
        });
    }

    private void ConfigureSelectedSoulDetailTooltip(EnemyConfig enemy)
    {
        if (enemy == null) return;

        ConfigureSoulTooltip(refs.selectedSoulName != null ? refs.selectedSoulName.gameObject : null, enemy);
        if (soulDetailScrollRect != null) ConfigureSoulTooltip(soulDetailScrollRect.gameObject, enemy);
        else ConfigureSoulTooltip(refs.selectedSoulStats != null ? refs.selectedSoulStats.gameObject : null, enemy);
    }

    private bool IsSoulUnlocked(EnemyConfig enemy)
    {
        if (enemy == null) return false;
        return isSoulUnlocked != null && isSoulUnlocked.Invoke(enemy);
    }

    private ResolvedSoulData GetEquippedSoulData()
    {
        return equippedSoul != null ? EnemySoulUtility.Resolve(equippedSoul) : default;
    }

    private void RefreshCollectionProgressText()
    {
        if (refs.collectionProgressText == null) return;

        List<EnemyConfig> souls = CollectSoulConfigs();
        int unlocked = 0;
        for (int i = 0; i < souls.Count; i++)
        {
            if (IsSoulUnlocked(souls[i])) unlocked++;
        }

        refs.collectionProgressText.text = $"Souls: {unlocked}/{souls.Count} unlocked";
        if (equippedSoul != null)
        {
            refs.collectionProgressText.text += $"\nSocketed: {EnemySoulUtility.Resolve(equippedSoul).DisplayName}";
            refs.collectionProgressText.text += $"\nTotal: {BuildCompactSoulTotal(GetEquippedSoulData())}";
        }
        else
        {
            refs.collectionProgressText.text += "\nSocketed: None\nTotal: No soul bonus";
        }
    }

    private void ConfigureStaticTooltips()
    {
        if (refs == null) return;

        RemoveButtonTooltip(refs.openButton);
        RemoveButtonTooltip(refs.closeButton);
        RemoveButtonTooltip(refs.socketButton);
        RemoveButtonTooltip(refs.unsocketButton);
    }

    private void EnsureSoulDetailScrollView()
    {
        if (refs == null || refs.selectedSoulStats == null) return;
        if (soulDetailScrollRect != null) return;

        ScrollRect existingScrollRect = FindExistingSoulDetailScrollRect();
        if (existingScrollRect != null)
        {
            soulDetailScrollRect = existingScrollRect;
            soulDetailViewportRect = existingScrollRect.viewport;
            ConfigureSoulDetailScrollRect(soulDetailScrollRect);
            ConfigureSoulDetailTextForScroll();
            UpdateSoulDetailContentHeight();
            return;
        }

        RectTransform statsRect = refs.selectedSoulStats.rectTransform;
        Transform originalParent = statsRect.parent;
        if (originalParent == null) return;

        int originalSiblingIndex = statsRect.GetSiblingIndex();
        Vector2 anchorMin = statsRect.anchorMin;
        Vector2 anchorMax = statsRect.anchorMax;
        Vector2 anchoredPosition = statsRect.anchoredPosition;
        Vector2 sizeDelta = statsRect.sizeDelta;
        Vector2 pivot = statsRect.pivot;
        Vector2 offsetMin = statsRect.offsetMin;
        Vector2 offsetMax = statsRect.offsetMax;
        LayoutElement sourceLayout = refs.selectedSoulStats.GetComponent<LayoutElement>();

        GameObject scrollObject = new GameObject("SoulDetailScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
        scrollObject.transform.SetParent(originalParent, false);
        scrollObject.transform.SetSiblingIndex(originalSiblingIndex);

        RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = anchorMin;
        scrollRectTransform.anchorMax = anchorMax;
        scrollRectTransform.anchoredPosition = anchoredPosition;
        scrollRectTransform.sizeDelta = sizeDelta;
        scrollRectTransform.pivot = pivot;
        scrollRectTransform.offsetMin = offsetMin;
        scrollRectTransform.offsetMax = offsetMax;

        float fallbackHeight = Mathf.Max(statsRect.rect.height, Mathf.Abs(sizeDelta.y));
        CopyLayoutElement(sourceLayout, scrollObject, fallbackHeight);

        Image scrollImage = scrollObject.GetComponent<Image>();
        scrollImage.color = Color.clear;
        scrollImage.raycastTarget = true;

        GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
        viewportObject.transform.SetParent(scrollObject.transform, false);
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = Color.clear;
        viewportImage.raycastTarget = true;

        statsRect.SetParent(viewportObject.transform, false);
        statsRect.anchorMin = new Vector2(0f, 1f);
        statsRect.anchorMax = new Vector2(1f, 1f);
        statsRect.pivot = new Vector2(0.5f, 1f);
        statsRect.anchoredPosition = Vector2.zero;
        statsRect.sizeDelta = new Vector2(-20f, Mathf.Max(600f, fallbackHeight));

        ConfigureSoulDetailTextForScroll();

        soulDetailScrollRect = scrollObject.GetComponent<ScrollRect>();
        soulDetailViewportRect = viewportRect;
        soulDetailScrollRect.viewport = viewportRect;
        soulDetailScrollRect.content = statsRect;
        ConfigureSoulDetailScrollRect(soulDetailScrollRect);
        UpdateSoulDetailContentHeight();
    }

    private ScrollRect FindExistingSoulDetailScrollRect()
    {
        if (refs == null || refs.selectedSoulStats == null) return null;

        Transform current = refs.selectedSoulStats.transform;
        while (current != null)
        {
            ScrollRect scrollRect = current.GetComponent<ScrollRect>();
            if (scrollRect != null) return scrollRect;
            if (refs.detailGroup != null && current == refs.detailGroup.transform) break;
            current = current.parent;
        }

        return null;
    }

    private void ConfigureSoulDetailScrollRect(ScrollRect scrollRect)
    {
        if (scrollRect == null) return;

        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.scrollSensitivity = 24f;
    }

    private void ConfigureSoulDetailTextForScroll()
    {
        if (refs == null || refs.selectedSoulStats == null) return;

        refs.selectedSoulStats.textWrappingMode = TextWrappingModes.Normal;
        refs.selectedSoulStats.overflowMode = TextOverflowModes.Overflow;
        refs.selectedSoulStats.alignment = TextAlignmentOptions.TopLeft;
        refs.selectedSoulStats.color = Color.black;
        refs.selectedSoulStats.outlineColor = Color.clear;
        refs.selectedSoulStats.outlineWidth = 0f;
        refs.selectedSoulStats.raycastTarget = false;
    }

    private void CopyLayoutElement(LayoutElement source, GameObject targetObject, float fallbackHeight)
    {
        if (targetObject == null) return;

        LayoutElement target = targetObject.GetComponent<LayoutElement>() ?? targetObject.AddComponent<LayoutElement>();
        if (source != null)
        {
            target.ignoreLayout = source.ignoreLayout;
            target.minWidth = source.minWidth;
            target.minHeight = source.minHeight;
            target.preferredWidth = source.preferredWidth;
            target.preferredHeight = source.preferredHeight;
            target.flexibleWidth = source.flexibleWidth;
            target.flexibleHeight = source.flexibleHeight;
            target.layoutPriority = source.layoutPriority;
        }

        if (!target.ignoreLayout && target.preferredHeight < 0f)
        {
            target.preferredHeight = Mathf.Max(180f, fallbackHeight);
        }
    }

    private void ResetSoulDetailScroll()
    {
        if (soulDetailScrollRect == null) return;

        UpdateSoulDetailContentHeight();
        Canvas.ForceUpdateCanvases();
        soulDetailScrollRect.verticalNormalizedPosition = 1f;
    }

    private void UpdateSoulDetailContentHeight()
    {
        if (refs == null || refs.selectedSoulStats == null || soulDetailScrollRect == null) return;

        RectTransform contentRect = refs.selectedSoulStats.rectTransform;
        RectTransform viewportRect = soulDetailViewportRect != null ? soulDetailViewportRect : soulDetailScrollRect.viewport;
        float viewportHeight = viewportRect != null ? viewportRect.rect.height : 0f;
        float contentWidth = contentRect.rect.width;

        if (contentWidth <= 1f && viewportRect != null)
        {
            contentWidth = Mathf.Max(1f, viewportRect.rect.width - 20f);
        }

        if (contentWidth <= 1f)
        {
            contentWidth = Mathf.Max(1f, Mathf.Abs(contentRect.sizeDelta.x));
        }

        Vector2 preferred = refs.selectedSoulStats.GetPreferredValues(refs.selectedSoulStats.text, contentWidth, Mathf.Infinity);
        float targetHeight = Mathf.Max(viewportHeight, preferred.y + 24f, 120f);
        contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
        contentRect.anchoredPosition = Vector2.zero;
    }

    private void RemoveTooltipTarget(GameObject target)
    {
        if (target == null) return;

        HoverTooltipTarget tooltip = target.GetComponent<HoverTooltipTarget>();
        if (tooltip != null)
        {
            UnityEngine.Object.Destroy(tooltip);
        }
    }

    private void RemoveButtonTooltip(Button button)
    {
        if (button == null) return;

        RemoveTooltipTarget(button.gameObject);
    }

    private void UpdateNotice(string message)
    {
        if (updateUi != null) updateUi(message);
        if (refs != null && refs.soulNoticeText != null) refs.soulNoticeText.text = message;
    }

    private void ApplyButtonMotion(Button button)
    {
        ButtonChildGraphicState.Ensure(button);
    }

    private void SetGroupVisible(GameObject group, bool visible)
    {
        if (group == null) return;

        SmoothPanelMotion motion = group.GetComponent<SmoothPanelMotion>();
        if (motion != null)
        {
            if (visible) motion.Show();
            else motion.Hide();
        }
        else
        {
            group.SetActive(visible);
        }
    }

    private void AddStatLine(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        lines.Add($"- {label}: {FormatSigned(value)}");
    }

    private void AddPercentStatLine(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        lines.Add($"- {label}: {FormatSignedPercent(value)}");
    }

    private List<string> BuildSoulTotalLines(ResolvedSoulData soul)
    {
        List<string> lines = new List<string>();
        AddStatLine(lines, "HP", soul.HpBonus);
        AddStatLine(lines, "ATK", soul.AttackBonus);
        AddStatLine(lines, "DEF", soul.ArmorBonus);
        AddStatLine(lines, "PEN", soul.ArmorPenetrationBonus);
        AddStatLine(lines, "SPD", soul.SpeedBonus);
        AddPercentStatLine(lines, "RES", soul.EffectResistanceBonus);
        if (lines.Count == 0) lines.Add("- No soul bonus");
        if (soul.HasEffect) lines.Add($"- Effect: {EnemySoulUtility.DescribeWeaponEffect(soul)}");
        return lines;
    }

    private string BuildCompactSoulTotal(ResolvedSoulData soul)
    {
        List<string> parts = new List<string>();
        AddCompactStatPart(parts, "HP", soul.HpBonus);
        AddCompactStatPart(parts, "ATK", soul.AttackBonus);
        AddCompactStatPart(parts, "DEF", soul.ArmorBonus);
        AddCompactStatPart(parts, "PEN", soul.ArmorPenetrationBonus);
        AddCompactStatPart(parts, "SPD", soul.SpeedBonus);
        AddCompactPercentPart(parts, "RES", soul.EffectResistanceBonus);
        return parts.Count > 0 ? string.Join(" | ", parts) : "No soul bonus";
    }

    private void AddCompactStatPart(List<string> parts, string label, float value)
    {
        if (parts == null || Mathf.Approximately(value, 0f)) return;
        parts.Add($"{label} {FormatSigned(value)}");
    }

    private void AddCompactPercentPart(List<string> parts, string label, float value)
    {
        if (parts == null || Mathf.Approximately(value, 0f)) return;
        parts.Add($"{label} {FormatSignedPercent(value)}");
    }

    private void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null) text.text = label;
    }

    private string FormatSigned(float value)
    {
        return GameTextFormatter.FormatSignedWhole(value);
    }

    private string FormatSignedPercent(float value)
    {
        int percent = Mathf.RoundToInt(value * 100f);
        return percent >= 0 ? $"+{percent}%" : $"{percent}%";
    }

    private void ApplyCardFrame(GameObject root, Image frameImage, UpgradeRarity rarity, bool isSelected, bool isEquipped)
    {
        ItemSlotFrameVisual frameVisual = root != null ? root.GetComponent<ItemSlotFrameVisual>() : null;
        bool hasCustomFrameForState = frameVisual != null && frameVisual.ApplySelectedState(isSelected);
        Color rarityColor = GameSceneUIStyler.GetUpgradeRarityColor(rarity);

        if (frameImage != null && !hasCustomFrameForState)
        {
            frameImage.color = rarityColor;
        }

        Image rootImage = root != null ? root.GetComponent<Image>() : null;
        if (rootImage != null && !hasCustomFrameForState)
        {
            rootImage.color = isSelected ? new Color32(0xF6, 0xE6, 0xCC, 0xFF) : new Color32(0xE8, 0xD7, 0xBD, 0xFF);
        }

        Outline outline = root != null ? root.GetComponent<Outline>() ?? root.AddComponent<Outline>() : null;
        if (outline != null)
        {
            outline.effectColor = isEquipped ? new Color(1f, 0.92f, 0.35f, 1f) : rarityColor;
            outline.effectDistance = isSelected ? new Vector2(5f, -5f) : new Vector2(3f, -3f);
            outline.useGraphicAlpha = false;
            outline.enabled = isEquipped || !hasCustomFrameForState;
        }

        RectTransform rect = root != null ? root.transform as RectTransform : null;
        if (rect != null && frameVisual == null)
        {
            rect.localScale = isSelected ? Vector3.one * 1.04f : Vector3.one;
        }
    }

    private GameObject CreateFallbackSoulCard(Transform parent)
    {
        GameObject root = new GameObject("SoulCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        root.transform.SetParent(parent, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(180f, 220f);

        Image background = root.GetComponent<Image>();
        background.color = new Color32(0xE8, 0xD7, 0xBD, 0xFF);
        background.raycastTarget = true;

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObject.transform.SetParent(root.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.08f, 0.26f);
        iconRect.anchorMax = new Vector2(0.92f, 0.92f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        GameObject nameObject = new GameObject("NameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        nameObject.transform.SetParent(root.transform, false);
        TextMeshProUGUI nameText = nameObject.GetComponent<TextMeshProUGUI>();
        RectTransform nameRect = nameObject.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0.06f, 0.04f);
        nameRect.anchorMax = new Vector2(0.94f, 0.26f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.fontSize = 20f;
        nameText.enableAutoSizing = true;
        nameText.fontStyle = FontStyles.Bold;
        nameText.color = Color.black;
        nameText.textWrappingMode = TextWrappingModes.Normal;
        ApplyTextTemplate(nameText, refs != null ? refs.selectedSoulName : null);

        GameObject progressObject = new GameObject("ProgressText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        progressObject.transform.SetParent(root.transform, false);
        TextMeshProUGUI progressText = progressObject.GetComponent<TextMeshProUGUI>();
        RectTransform progressRect = progressObject.GetComponent<RectTransform>();
        progressRect.anchorMin = new Vector2(0.06f, 0.86f);
        progressRect.anchorMax = new Vector2(0.94f, 0.98f);
        progressRect.offsetMin = Vector2.zero;
        progressRect.offsetMax = Vector2.zero;
        progressText.alignment = TextAlignmentOptions.Center;
        progressText.fontSize = 16f;
        progressText.fontStyle = FontStyles.Bold;
        progressText.color = Color.black;
        progressText.textWrappingMode = TextWrappingModes.NoWrap;
        ApplyTextTemplate(progressText, refs != null ? refs.selectedSoulStats : null);

        return root;
    }

    private void ApplyTextTemplate(TextMeshProUGUI target, TextMeshProUGUI template)
    {
        if (target == null || template == null) return;

        target.font = template.font;
        target.fontSharedMaterial = template.fontSharedMaterial;
        target.outlineColor = template.outlineColor;
        target.outlineWidth = template.outlineWidth;
    }

    private Image FindCardIcon(GameObject root)
    {
        if (root == null) return null;

        ItemSlotFrameVisual frameVisual = root.GetComponent<ItemSlotFrameVisual>();
        if (frameVisual != null && frameVisual.ItemImage != null) return frameVisual.ItemImage;

        Transform icon = root.transform.Find("Icon") ?? root.transform.Find("Image") ?? root.transform.Find("SoulImage");
        if (icon != null)
        {
            Image image = icon.GetComponent<Image>();
            if (image != null && !IsCardFrameImage(frameVisual, image)) return image;
        }

        Image[] images = root.GetComponentsInChildren<Image>(true);
        Image rootImage = root.GetComponent<Image>();
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] != null && images[i] != rootImage && !IsCardFrameImage(frameVisual, images[i])) return images[i];
        }

        return rootImage;
    }

    private Image FindCardFrameImage(GameObject root)
    {
        if (root == null) return null;

        ItemSlotFrameVisual frameVisual = root.GetComponent<ItemSlotFrameVisual>();
        if (frameVisual != null && frameVisual.FrameImage != null) return frameVisual.FrameImage;

        Transform frame = root.transform.Find("Border") ?? root.transform.Find("Frame");
        return frame != null ? frame.GetComponent<Image>() : root.GetComponent<Image>();
    }

    private bool IsCardFrameImage(ItemSlotFrameVisual frameVisual, Image image)
    {
        return frameVisual != null && frameVisual.IsFrameImage(image);
    }

    private TextMeshProUGUI FindCardNameText(GameObject root)
    {
        if (root == null) return null;
        Transform text = root.transform.Find("NameText") ?? root.transform.Find("TitleText") ?? root.transform.Find("SoulNameText");
        if (text != null)
        {
            TextMeshProUGUI named = text.GetComponent<TextMeshProUGUI>();
            if (named != null) return named;
        }

        TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        return texts.Length > 0 ? texts[0] : null;
    }

    private TextMeshProUGUI FindCardProgressText(GameObject root)
    {
        if (root == null) return null;
        Transform text = root.transform.Find("ProgressText") ?? root.transform.Find("StatusText") ?? root.transform.Find("UnlockText");
        if (text != null)
        {
            TextMeshProUGUI named = text.GetComponent<TextMeshProUGUI>();
            if (named != null) return named;
        }

        TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        return texts.Length > 1 ? texts[1] : null;
    }
}
