using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillGachaPanel
{
    private readonly GameSceneUIStyler.SkillPanelRefs skillRefs;
    private readonly GameSceneUIStyler.GachaShopPanelRefs shopRefs;
    private readonly GameFlowView gameFlowView;
    private readonly MonoBehaviour coroutineHost;
    private readonly Func<Combat> getCombat;
    private readonly Action<string> updateUi;
    private readonly Action onPanelVisibilityChanged;

    private CombatSkillDefinition pendingRolledSkill;
    private Coroutine bannerIdleCoroutine;
    private Coroutine bannerRollCoroutine;
    private CombatSkillDefinition currentBannerSkill;
    private int bannerSkillIndex;
    private bool controlsBound;

    public SkillGachaPanel(
        GameSceneUIStyler.SkillPanelRefs skillRefs,
        GameSceneUIStyler.GachaShopPanelRefs shopRefs,
        GameFlowView gameFlowView,
        MonoBehaviour coroutineHost,
        Func<Combat> getCombat,
        Action<string> updateUi,
        Action onPanelVisibilityChanged = null)
    {
        this.skillRefs = skillRefs;
        this.shopRefs = shopRefs;
        this.gameFlowView = gameFlowView;
        this.coroutineHost = coroutineHost;
        this.getCombat = getCombat;
        this.updateUi = updateUi;
        this.onPanelVisibilityChanged = onPanelVisibilityChanged;
    }

    public SkillGachaPanel(
        GameSceneUIStyler.SkillPanelRefs skillRefs,
        GameFlowView gameFlowView,
        MonoBehaviour coroutineHost,
        Func<Combat> getCombat,
        Action<string> updateUi,
        Action onPanelVisibilityChanged = null)
        : this(skillRefs, null, gameFlowView, coroutineHost, getCombat, updateUi, onPanelVisibilityChanged)
    {
    }

    public SkillGachaPanel(GameObject combatPanelObject, TextMeshProUGUI textTemplate, Func<Combat> getCombat, Action<string> updateUi)
        : this(null, null, null, null, getCombat, updateUi)
    {
    }

    public void EnsureOpenButton()
    {
        if (controlsBound) return;
        controlsBound = true;

        Bind(skillRefs?.openButton, OpenSkillPanel);
        Bind(skillRefs?.closeButton, CloseSkillPanel);
        Bind(skillRefs?.classSkillButton, () => SelectSkillPanelSkill(GetCombat()?.GetClassExclusiveSkill(), "Class Skill"));
        Bind(skillRefs?.gachaSkillButton, () => SelectSkillPanelSkill(GetCombat()?.GetEquippedGachaSkill(), "Gacha Skill"));
        Bind(skillRefs?.soulSkillButton, () => SelectSkillPanelSkill(GetCombat()?.GetSoulExclusiveSkill(), "Soul Skill"));

        Bind(shopRefs?.openButton, OpenGachaShopPanel);
        Bind(shopRefs?.closeButton, CloseGachaShopPanel);
        Bind(shopRefs?.gachaButton, RollSkill);

        GameSceneUIStyler.GachaResultPopupRefs popup = shopRefs?.resultPopup;
        if (popup != null)
        {
            Bind(popup.keepButton, KeepRolledSkill);
            Bind(popup.discardButton, DiscardPendingSkill);
        }

        HideResultPopup();
        ConfigureTooltips();
        Refresh();
    }

    public void Open()
    {
        OpenSkillPanel();
    }

    public void Close()
    {
        CloseAll();
    }

    public void OpenSkillPanel()
    {
        EnsureOpenButton();
        if (gameFlowView != null) gameFlowView.ShowSkillPanel();
        else if (skillRefs?.panelObject != null) skillRefs.panelObject.SetActive(true);

        Refresh();
        onPanelVisibilityChanged?.Invoke();
    }

    public void CloseSkillPanel()
    {
        if (gameFlowView != null) gameFlowView.HideSkillPanel();
        else if (skillRefs?.panelObject != null) skillRefs.panelObject.SetActive(false);

        onPanelVisibilityChanged?.Invoke();
    }

    public void OpenGachaShopPanel()
    {
        EnsureOpenButton();
        if (gameFlowView != null) gameFlowView.ShowGachaShopPanel();
        else if (shopRefs?.panelObject != null) shopRefs.panelObject.SetActive(true);

        SetResultPopupRootVisible(pendingRolledSkill != null);
        Refresh();
        StartBannerIdleIfNeeded();
        onPanelVisibilityChanged?.Invoke();
    }

    public void CloseGachaShopPanel()
    {
        if (gameFlowView != null) gameFlowView.HideGachaShopPanel();
        else if (shopRefs?.panelObject != null) shopRefs.panelObject.SetActive(false);

        StopBannerIdle();
        if (pendingRolledSkill == null) HideResultPopup();
        else SetResultPopupRootVisible(false);
        onPanelVisibilityChanged?.Invoke();
    }

    public void CloseAll()
    {
        CloseSkillPanel();
        CloseGachaShopPanel();
    }

    public void RefreshLiveVisuals()
    {
        if (!IsAnyPanelVisible()) return;
        Refresh();
    }

    public void ClearPendingRoll()
    {
        pendingRolledSkill = null;
        StopBannerRoll();
        HideResultPopup();
        Refresh();
    }

    private void Refresh()
    {
        Combat combat = GetCombat();
        if (combat == null) return;

        RefreshSkillPanel(combat);
        RefreshGachaShop();
    }

    private void RefreshSkillPanel(Combat combat)
    {
        if (skillRefs == null) return;

        SetSlot(skillRefs.classSkillButton, skillRefs.classSkillImage, skillRefs.classSkillEmptyText, combat.GetClassExclusiveSkill());
        SetSlot(skillRefs.gachaSkillButton, skillRefs.gachaSkillImage, skillRefs.gachaSkillEmptyText, combat.GetEquippedGachaSkill());
        SetSlot(skillRefs.soulSkillButton, skillRefs.soulSkillImage, skillRefs.soulSkillEmptyText, combat.GetSoulExclusiveSkill());
        ConfigureTooltips();

        if (string.IsNullOrWhiteSpace(GetSkillPanelDetailNameText()))
        {
            SelectFirstAvailableSkillPanelSlot(combat);
        }
    }

    private void RefreshGachaShop()
    {
        if (shopRefs == null) return;

        Combat combat = GetCombat();
        if (shopRefs.priceText != null)
        {
            if (combat != null && combat.IsFirstGachaRollAvailable())
            {
                shopRefs.priceText.text = "FREE";
            }
            else
            {
                int cost = combat != null ? combat.GetCurrentGachaRollCost() : CombatSkillUtility.ActiveGachaRollCost;
                shopRefs.priceText.text = $"Cost: {cost} Gold";
            }
        }

        if (shopRefs.walletText != null)
        {
            shopRefs.walletText.text = combat != null ? $"Gold: {combat.Coins}" : "Gold: 0";
        }

        if (shopRefs.gachaButton != null)
        {
            shopRefs.gachaButton.interactable = pendingRolledSkill == null && bannerRollCoroutine == null;
        }

        ConfigureTooltips();
        StartBannerIdleIfNeeded();
    }

    private void RollSkill()
    {
        Combat combat = GetCombat();
        if (combat == null) return;

        if (pendingRolledSkill != null)
        {
            SetNotice("Choose Keep or Discard first.");
            return;
        }

        SetNotice(string.Empty);

        if (!combat.TryRollSkillGacha(out CombatSkillDefinition rolledSkill, out bool isNewSkill, out string message))
        {
            SetNotice(message);
            updateUi?.Invoke(message);
            Refresh();
            return;
        }

        pendingRolledSkill = rolledSkill;
        updateUi?.Invoke(message);
        HideResultPopup();
        StopBannerIdle();
        StartBannerRoll(rolledSkill, isNewSkill);
        Refresh();
    }

    private void StartBannerRoll(CombatSkillDefinition rolledSkill, bool isNewSkill)
    {
        if (rolledSkill == null) return;

        StopBannerRoll();
        if (coroutineHost != null && shopRefs?.bannerImage != null)
        {
            bannerRollCoroutine = coroutineHost.StartCoroutine(PlayBannerRoll(rolledSkill, isNewSkill));
            return;
        }

        SetBannerSkill(rolledSkill);
        ShowResultPopup(rolledSkill, isNewSkill);
    }

    private IEnumerator PlayBannerRoll(CombatSkillDefinition rolledSkill, bool isNewSkill)
    {
        List<CombatSkillDefinition> skills = CombatSkillUtility.GetGeneralPool();
        float duration = shopRefs != null ? Mathf.Max(0.1f, shopRefs.rollSpinSeconds) : 2f;
        float startInterval = shopRefs != null ? Mathf.Max(0.01f, shopRefs.rollSpinStartInterval) : 0.04f;
        float endInterval = shopRefs != null ? Mathf.Max(startInterval, shopRefs.rollSpinEndInterval) : 0.32f;
        float elapsed = 0f;

        while (elapsed < duration && skills.Count > 0)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t;
            SetBannerSkill(skills[bannerSkillIndex % skills.Count]);
            bannerSkillIndex++;

            float interval = Mathf.Lerp(startInterval, endInterval, eased);
            elapsed += interval;
            yield return new WaitForSeconds(interval);
        }

        SetBannerSkill(rolledSkill);
        ShowResultPopup(rolledSkill, isNewSkill);
        bannerRollCoroutine = null;
        Refresh();
    }

    private void StartBannerIdleIfNeeded()
    {
        if (shopRefs?.bannerImage == null || coroutineHost == null) return;
        if (!IsPanelVisible(shopRefs.panelObject) || pendingRolledSkill != null || bannerRollCoroutine != null) return;
        if (bannerIdleCoroutine != null) return;

        bannerIdleCoroutine = coroutineHost.StartCoroutine(PlayBannerIdle());
    }

    private IEnumerator PlayBannerIdle()
    {
        List<CombatSkillDefinition> skills = CombatSkillUtility.GetGeneralPool();
        while (IsPanelVisible(shopRefs?.panelObject) && pendingRolledSkill == null && bannerRollCoroutine == null)
        {
            if (skills.Count == 0)
            {
                GameSceneUIStyler.SetItemIcon(shopRefs.bannerImage, null);
            }
            else
            {
                SetBannerSkill(skills[bannerSkillIndex % skills.Count]);
                bannerSkillIndex++;
            }

            float interval = shopRefs != null ? Mathf.Max(0.1f, shopRefs.bannerIdleSeconds) : 1.25f;
            yield return new WaitForSeconds(interval);
        }

        bannerIdleCoroutine = null;
    }

    private void StopBannerIdle()
    {
        if (bannerIdleCoroutine != null && coroutineHost != null)
        {
            coroutineHost.StopCoroutine(bannerIdleCoroutine);
        }

        bannerIdleCoroutine = null;
    }

    private void StopBannerRoll()
    {
        if (bannerRollCoroutine != null && coroutineHost != null)
        {
            coroutineHost.StopCoroutine(bannerRollCoroutine);
        }

        bannerRollCoroutine = null;
    }

    private void SetBannerSkill(CombatSkillDefinition skill)
    {
        currentBannerSkill = skill;
        if (shopRefs?.bannerImage == null) return;
        GameSceneUIStyler.SetItemIcon(shopRefs.bannerImage, skill != null ? skill.icon : null);
    }

    private void ShowResultPopup(CombatSkillDefinition skill, bool isNewSkill)
    {
        if (shopRefs?.resultPopup == null || skill == null) return;

        GameSceneUIStyler.GachaResultPopupRefs popup = shopRefs.resultPopup;
        SetResultPopupRootVisible(true);
        GameSceneUIStyler.SetItemIcon(popup.skillIconImage, skill.icon);
        if (popup.skillNameText != null) popup.skillNameText.text = CombatSkillUtility.ResolveName(skill);
        if (popup.skillDescriptionText != null) popup.skillDescriptionText.text = BuildCompactSkillText(skill);
        ConfigureTooltips();

        SetDecisionButtonsVisible(true, true);
    }

    private void KeepRolledSkill()
    {
        Combat combat = GetCombat();
        if (combat == null || pendingRolledSkill == null) return;

        if (combat.EquipGachaSkill(pendingRolledSkill.skillId, CombatSkillUtility.GachaLoadoutSlotIndex, out string message))
        {
            updateUi?.Invoke(message);
            SetNotice(message);
            pendingRolledSkill = null;
            HideResultPopup();
            Refresh();
            StartBannerIdleIfNeeded();
        }
        else
        {
            SetNotice(message);
            updateUi?.Invoke(message);
        }
    }

    private void DiscardPendingSkill()
    {
        if (pendingRolledSkill == null) return;

        string message = $"Discarded {CombatSkillUtility.ResolveName(pendingRolledSkill)}.";
        pendingRolledSkill = null;
        HideResultPopup();
        SetNotice(message);
        updateUi?.Invoke(message);
        Refresh();
        StartBannerIdleIfNeeded();
    }

    private void HideResultPopup()
    {
        SetResultPopupRootVisible(false);
        SetDecisionButtonsVisible(false, false);
    }

    private void SetResultPopupRootVisible(bool visible)
    {
        if (shopRefs?.resultPopup?.panelObject != null) shopRefs.resultPopup.panelObject.SetActive(visible);
    }

    private void SetDecisionButtonsVisible(bool keep, bool discard)
    {
        if (shopRefs?.resultPopup == null) return;

        SetButtonVisible(shopRefs.resultPopup.keepButton, keep);
        SetButtonVisible(shopRefs.resultPopup.discardButton, discard);
    }

    private void SelectFirstAvailableSkillPanelSlot(Combat combat)
    {
        if (combat == null) return;

        CombatSkillDefinition classSkill = combat.GetClassExclusiveSkill();
        if (classSkill != null)
        {
            SelectSkillPanelSkill(classSkill, "Class Skill");
            return;
        }

        CombatSkillDefinition gachaSkill = combat.GetEquippedGachaSkill();
        if (gachaSkill != null)
        {
            SelectSkillPanelSkill(gachaSkill, "Gacha Skill");
            return;
        }

        CombatSkillDefinition soulSkill = combat.GetSoulExclusiveSkill();
        if (soulSkill != null) SelectSkillPanelSkill(soulSkill, "Soul Skill");
    }

    private void SelectSkillPanelSkill(CombatSkillDefinition skill, string fallbackName)
    {
        SetSkillDetail(skillRefs?.selectedSkillNameText, skillRefs?.selectedSkillDescriptionText, skill, fallbackName);
    }

    private void SetSkillDetail(TextMeshProUGUI nameText, TextMeshProUGUI descriptionText, CombatSkillDefinition skill, string fallbackName)
    {
        if (skill == null)
        {
            if (nameText != null) nameText.text = fallbackName;
            if (descriptionText != null) descriptionText.text = "Empty";
            return;
        }

        if (nameText != null) nameText.text = CombatSkillUtility.ResolveName(skill);
        if (descriptionText != null) descriptionText.text = BuildCompactSkillText(skill);
    }

    private void SetSlot(Button slotButton, Image slotImage, TextMeshProUGUI emptyText, CombatSkillDefinition skill)
    {
        bool hasSkill = skill != null;
        GameSceneUIStyler.SetItemIcon(slotImage, hasSkill ? skill.icon : null);
        if (slotButton != null)
        {
            ButtonChildGraphicState.Ensure(slotButton, true);
            slotButton.interactable = hasSkill;
        }
        if (emptyText != null)
        {
            emptyText.text = hasSkill ? string.Empty : "Empty";
            emptyText.gameObject.SetActive(!hasSkill);
        }
    }

    private Combat GetCombat()
    {
        return getCombat != null ? getCombat.Invoke() : null;
    }

    private string ShortDescription(CombatSkillDefinition skill)
    {
        if (skill == null) return string.Empty;
        return string.IsNullOrWhiteSpace(skill.description) ? CombatSkillUtility.Describe(skill) : skill.description.Trim();
    }

    private void ConfigureTooltips()
    {
        Combat combat = GetCombat();

        ConfigureSkillTooltip(skillRefs?.classSkillButton != null ? skillRefs.classSkillButton.gameObject : null, () => combat != null ? combat.GetClassExclusiveSkill() : null, "Class Skill");
        ConfigureSkillTooltip(skillRefs?.classSkillImage != null ? skillRefs.classSkillImage.gameObject : null, () => combat != null ? combat.GetClassExclusiveSkill() : null, "Class Skill");
        ConfigureSkillTooltip(skillRefs?.gachaSkillButton != null ? skillRefs.gachaSkillButton.gameObject : null, () => combat != null ? combat.GetEquippedGachaSkill() : null, "Gacha Skill");
        ConfigureSkillTooltip(skillRefs?.gachaSkillImage != null ? skillRefs.gachaSkillImage.gameObject : null, () => combat != null ? combat.GetEquippedGachaSkill() : null, "Gacha Skill");
        ConfigureSkillTooltip(skillRefs?.soulSkillButton != null ? skillRefs.soulSkillButton.gameObject : null, () => combat != null ? combat.GetSoulExclusiveSkill() : null, "Soul Skill");
        ConfigureSkillTooltip(skillRefs?.soulSkillImage != null ? skillRefs.soulSkillImage.gameObject : null, () => combat != null ? combat.GetSoulExclusiveSkill() : null, "Soul Skill");
        ConfigureSkillTooltip(skillRefs?.selectedSkillDescriptionText != null ? skillRefs.selectedSkillDescriptionText.gameObject : null, () => GetSelectedSkillForTooltip(combat), GetSkillPanelDetailNameText());

        ConfigureSkillTooltip(shopRefs?.bannerImage != null ? shopRefs.bannerImage.gameObject : null, () => currentBannerSkill, "Gacha Banner");
        ConfigureSkillTooltip(shopRefs?.resultPopup?.skillIconImage != null ? shopRefs.resultPopup.skillIconImage.gameObject : null, () => pendingRolledSkill, "Rolled Skill");
        ConfigureSkillTooltip(shopRefs?.resultPopup?.skillDescriptionText != null ? shopRefs.resultPopup.skillDescriptionText.gameObject : null, () => pendingRolledSkill, "Rolled Skill");
    }

    private CombatSkillDefinition GetSelectedSkillForTooltip(Combat combat)
    {
        if (combat == null || skillRefs == null || skillRefs.selectedSkillNameText == null) return null;

        string selectedName = skillRefs.selectedSkillNameText.text;
        CombatSkillDefinition[] candidates =
        {
            combat.GetClassExclusiveSkill(),
            combat.GetEquippedGachaSkill(),
            combat.GetSoulExclusiveSkill()
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            CombatSkillDefinition candidate = candidates[i];
            if (candidate == null) continue;
            if (string.Equals(CombatSkillUtility.ResolveName(candidate), selectedName, StringComparison.OrdinalIgnoreCase)) return candidate;
        }

        return null;
    }

    private void ConfigureSkillTooltip(GameObject target, Func<CombatSkillDefinition> skillResolver, string fallbackTitle)
    {
        if (target == null) return;

        Graphic graphic = target.GetComponent<Graphic>();
        if (graphic != null) graphic.raycastTarget = true;

        HoverTooltipTarget tooltip = target.GetComponent<HoverTooltipTarget>() ?? target.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() =>
        {
            CombatSkillDefinition skill = skillResolver != null ? skillResolver.Invoke() : null;
            if (skill == null) return new TooltipContent(fallbackTitle, "Empty.");
            return new TooltipContent(CombatSkillUtility.ResolveName(skill), BuildFullSkillTooltip(skill));
        });
    }

    private string BuildCompactSkillText(CombatSkillDefinition skill)
    {
        if (skill == null) return "Empty";

        List<string> parts = new List<string>
        {
            $"Rarity {CombatSkillUtility.GetRarityLabel(skill.rarity)}",
            GetSkillEffectLabel(skill),
            $"Trigger {Mathf.RoundToInt(Mathf.Clamp01(skill.triggerChance) * 100f)}%",
            $"CD {GameTextFormatter.FormatSeconds(skill.cooldown)}"
        };

        return string.Join(" | ", parts);
    }

    private string BuildFullSkillTooltip(CombatSkillDefinition skill)
    {
        if (skill == null) return string.Empty;

        List<string> lines = new List<string>
        {
            string.IsNullOrWhiteSpace(skill.description) ? GetSkillEffectLabel(skill) : skill.description.Trim(),
            $"Rarity: {CombatSkillUtility.GetRarityLabel(skill.rarity)}",
            $"Effect: {GetSkillEffectLabel(skill)}",
            $"Trigger: {Mathf.RoundToInt(Mathf.Clamp01(skill.triggerChance) * 100f)}%",
            $"Cooldown: {GameTextFormatter.FormatSeconds(skill.cooldown)}",
            $"Cast: {GameTextFormatter.FormatSeconds(skill.castDuration)}"
        };

        if (skill.hitCount > 1) lines.Add($"Hits: {skill.hitCount}");
        if (skill.powerMultiplier > 0f) lines.Add($"Power: x{skill.powerMultiplier:0.##}");
        if (skill.statusEffect != StatusEffectType.None)
        {
            lines.Add($"Status: {skill.statusEffect}");
            if (skill.statusDuration > 0f) lines.Add($"Duration: {GameTextFormatter.FormatSeconds(skill.statusDuration)}");
            if (skill.statusMagnitude > 0f) lines.Add($"Magnitude: {GameTextFormatter.FormatWholeNonZero(skill.statusMagnitude)}");
        }

        return string.Join("\n", lines);
    }

    private string GetSkillEffectLabel(CombatSkillDefinition skill)
    {
        if (skill == null) return "Unknown";

        switch (skill.effectType)
        {
            case CombatSkillEffectType.Heal:
                return "Heal";
            case CombatSkillEffectType.ApplyStatus:
                return skill.statusEffect == StatusEffectType.None ? "Status" : skill.statusEffect.ToString();
            case CombatSkillEffectType.CleanseSelf:
                return "Cleanse";
            case CombatSkillEffectType.BuffSelf:
                return skill.statusEffect == StatusEffectType.None ? "Buff" : skill.statusEffect.ToString();
            case CombatSkillEffectType.MultiHit:
                return $"{Mathf.Max(1, skill.hitCount)} Hits";
            default:
                return "Damage";
        }
    }

    private string GetSkillPanelDetailNameText()
    {
        return skillRefs != null && skillRefs.selectedSkillNameText != null ? skillRefs.selectedSkillNameText.text : string.Empty;
    }

    private void SetNotice(string message)
    {
        if (shopRefs != null && shopRefs.noticeText != null) shopRefs.noticeText.text = message ?? string.Empty;
    }

    private void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        ButtonChildGraphicState.Ensure(button);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private void SetButtonVisible(Button button, bool visible)
    {
        if (button == null) return;
        ButtonChildGraphicState.Ensure(button);
        button.gameObject.SetActive(visible);
        button.interactable = visible;
    }

    private void SetObjectVisible(GameObject target, bool visible)
    {
        if (target != null) target.SetActive(visible);
    }

    private bool IsAnyPanelVisible()
    {
        return IsPanelVisible(skillRefs?.panelObject) || IsPanelVisible(shopRefs?.panelObject);
    }

    private bool IsPanelVisible(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }
}
