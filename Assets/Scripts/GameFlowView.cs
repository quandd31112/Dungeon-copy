using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameFlowView
{
    private GameObject mainMenuPanel;
    private GameObject saveLoadPanel;
    private GameObject classSelectionPanel;
    private GameObject combatPanel;
    private GameObject popupPanel;
    private GameObject skillTreePanel;
    private GameObject equipmentPanel;
    private GameObject shopPanel;
    private GameObject soulPanel;
    private GameObject skillPanel;
    private GameObject gachaShopPanel;
    private GameObject areaPreviewPanel;
    private GameObject endlessSavePanel;
    private GameObject endlessRunPanel;

    private TextMeshProUGUI popupTitleText;
    private TextMeshProUGUI popupBodyText;
    private Button choiceButton1;
    private Button choiceButton2;
    private Button choiceButton3;
    private TextMeshProUGUI choiceText1;
    private TextMeshProUGUI choiceText2;
    private TextMeshProUGUI choiceText3;
    private TextMeshProUGUI skillTreeInfoText;

    public GameFlowView(
        GameObject mainMenuPanel, GameObject saveLoadPanel, GameObject classSelectionPanel, 
        GameObject combatPanel, GameObject popupPanel, GameObject skillTreePanel,
        TextMeshProUGUI popupTitleText, TextMeshProUGUI popupBodyText,
        Button choiceButton1, Button choiceButton2, Button choiceButton3,
        TextMeshProUGUI choiceText1, TextMeshProUGUI choiceText2, TextMeshProUGUI choiceText3,
        TextMeshProUGUI skillTreeInfoText)
    {
        this.mainMenuPanel = mainMenuPanel;
        this.saveLoadPanel = saveLoadPanel;
        this.classSelectionPanel = classSelectionPanel;
        this.combatPanel = combatPanel;
        this.popupPanel = popupPanel;
        this.skillTreePanel = skillTreePanel;
        
        this.popupTitleText = popupTitleText;
        this.popupBodyText = popupBodyText;
        this.choiceButton1 = choiceButton1;
        this.choiceButton2 = choiceButton2;
        this.choiceButton3 = choiceButton3;
        this.choiceText1 = choiceText1;
        this.choiceText2 = choiceText2;
        this.choiceText3 = choiceText3;
        this.skillTreeInfoText = skillTreeInfoText;
    }

    public void SetEquipmentPanel(GameObject panel) => equipmentPanel = panel;
    public void SetShopPanel(GameObject panel) => shopPanel = panel;
    public void SetSoulPanel(GameObject panel) => soulPanel = panel;
    public void SetSkillPanel(GameObject panel) => skillPanel = panel;
    public void SetGachaShopPanel(GameObject panel) => gachaShopPanel = panel;
    public void SetAreaPreviewPanel(GameObject panel) => areaPreviewPanel = panel;
    public void SetEndlessSavePanel(GameObject panel) => endlessSavePanel = panel;
    public void SetEndlessRunPanel(GameObject panel) => endlessRunPanel = panel;

    public void ShowMenu() { ShowExclusivePanel(mainMenuPanel); }
    public void ShowSaveLoad() { ShowExclusivePanel(saveLoadPanel); }
    public void ShowClassSelection() { ShowExclusivePanel(classSelectionPanel); }
    public void ShowCombat() { ShowExclusivePanel(combatPanel); }
    public void ShowSkillTree() { ShowPanel(skillTreePanel); }
    public void HideSkillTree() { HidePanel(skillTreePanel); }
    public void ShowEquipmentPanel() { ShowPanel(equipmentPanel); }
    public void HideEquipmentPanel() { HidePanel(equipmentPanel); }
    public void ShowShopPanel() { ShowPanel(shopPanel); }
    public void HideShopPanel() { HidePanel(shopPanel); }
    public void ShowSoulPanel() { ShowPanel(soulPanel); }
    public void HideSoulPanel() { HidePanel(soulPanel); }
    public void ShowSkillPanel() { ShowPanel(skillPanel); }
    public void HideSkillPanel() { HidePanel(skillPanel); }
    public void ShowGachaShopPanel() { ShowPanel(gachaShopPanel); }
    public void HideGachaShopPanel() { HidePanel(gachaShopPanel); }
    public void ShowAreaPreviewPanel() { ShowPanel(areaPreviewPanel); }
    public void HideAreaPreviewPanel() { HidePanel(areaPreviewPanel); }
    public void ShowEndlessSave() { ShowExclusivePanel(endlessSavePanel); }
    public void ShowEndlessRun() { ShowExclusivePanel(endlessRunPanel); }

    public void ShowUpgradeChoices(IReadOnlyList<UpgradeOption> upgrades)
    {
        ShowPopupPanel();
        SetPopupText(popupTitleText, "LEVEL UP!", true);
        if (popupBodyText != null)
        {
            SetPopupText(
                popupBodyText,
                "Choose your upgrade:\n<size=72%><color=#0B5D1E>COMMON</color>  <color=#003A8C>RARE</color>  <color=#4B1478>EPIC</color>  <color=#7A4A00>LEGEND</color></size>",
                true);
        }

        ApplyUpgradeChoice(choiceButton1, choiceText1, upgrades.Count > 0 ? upgrades[0] : null);
        ApplyUpgradeChoice(choiceButton2, choiceText2, upgrades.Count > 1 ? upgrades[1] : null);
        ApplyUpgradeChoice(choiceButton3, choiceText3, upgrades.Count > 2 ? upgrades[2] : null);
    }

    public void ShowChoicePanel(string title, string body, IReadOnlyList<ChoicePanelOption> choices)
    {
        ShowPopupPanel();
        SetPopupText(popupTitleText, string.IsNullOrWhiteSpace(title) ? "CHOOSE ONE" : title, true);
        SetPopupText(popupBodyText, string.IsNullOrWhiteSpace(body) ? "Choose one reward." : body, popupBodyText != null);

        ApplyChoicePanelOption(choiceButton1, choiceText1, choices != null && choices.Count > 0 ? choices[0] : null);
        ApplyChoicePanelOption(choiceButton2, choiceText2, choices != null && choices.Count > 1 ? choices[1] : null);
        ApplyChoicePanelOption(choiceButton3, choiceText3, choices != null && choices.Count > 2 ? choices[2] : null);
    }

    private void ApplyUpgradeChoice(Button button, TextMeshProUGUI text, UpgradeOption option)
    {
        bool hasOption = option != null;
        ConfigurePopupButton(button, text, hasOption, hasOption ? FormatUpgrade(option) : string.Empty, hasOption ? GetUpgradeRarityButtonColor(option.rarity) : Color.white);
    }

    private void ApplyChoicePanelOption(Button button, TextMeshProUGUI text, ChoicePanelOption option)
    {
        bool hasOption = option != null;
        ConfigurePopupButton(button, text, hasOption, hasOption ? FormatChoicePanelOption(option) : string.Empty, hasOption ? GetChoicePanelButtonColor(option) : Color.white);
    }

    private string FormatChoicePanelOption(ChoicePanelOption option)
    {
        if (option == null) return string.Empty;

        string rarityLabel = FormatChoicePanelRarityLabel(option);
        string title = string.IsNullOrWhiteSpace(option.title) ? "Reward" : option.title.Trim();
        string description = string.IsNullOrWhiteSpace(option.description) ? string.Empty : option.description.Trim();
        return string.IsNullOrEmpty(description)
            ? $"{rarityLabel} {title}"
            : $"{rarityLabel} {title}\n<size=72%>{description}</size>";
    }

    private string FormatChoicePanelRarityLabel(ChoicePanelOption option)
    {
        if (option == null) return string.Empty;

        string label = string.IsNullOrWhiteSpace(option.rarityLabelOverride)
            ? GetUpgradeRarityLabel(option.rarity)
            : option.rarityLabelOverride.Trim().ToUpperInvariant();
        string hex = string.IsNullOrWhiteSpace(option.rarityHexOverride)
            ? GetUpgradeRarityHex(option.rarity)
            : NormalizeChoicePanelHex(option.rarityHexOverride);

        return $"<color=#{hex}>[{label}]</color>";
    }

    private Color GetChoicePanelButtonColor(ChoicePanelOption option)
    {
        if (option == null) return Color.white;
        return GetUpgradeRarityButtonColor(option.rarity);
    }

    private string FormatUpgrade(UpgradeOption opt)
    {
        string rarityLabel = $"<color=#{GetUpgradeRarityHex(opt != null ? opt.rarity : UpgradeRarity.Common)}>[{GetUpgradeRarityLabel(opt != null ? opt.rarity : UpgradeRarity.Common)}]</color>";

        if (opt != null && !string.IsNullOrWhiteSpace(opt.displayName))
        {
            return string.IsNullOrWhiteSpace(opt.description)
                ? $"{rarityLabel} {opt.displayName}"
                : $"{rarityLabel} {opt.displayName}\n<size=72%>{opt.description}</size>";
        }

        if (opt == null) return $"{rarityLabel} Upgrade";

        if (opt.statType == StatUpgradeType.CritChance || 
            opt.statType == StatUpgradeType.DoubleAttackRate || 
            opt.statType == StatUpgradeType.DodgeRate || 
            opt.statType == StatUpgradeType.Accuracy ||
            opt.statType == StatUpgradeType.CritDamage ||
            opt.statType == StatUpgradeType.EffectResistance)
        {
            return $"{rarityLabel} +{Mathf.RoundToInt(opt.amount * 100)}% {opt.statType}";
        }
        
        return $"{rarityLabel} {GameTextFormatter.FormatSignedWhole(opt.amount)} {opt.statType}";
    }

    private string GetUpgradeRarityLabel(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return "RARE";
            case UpgradeRarity.Epic: return "EPIC";
            case UpgradeRarity.Legend: return "LEGEND";
            case UpgradeRarity.Ancient: return "ANCIENT";
            case UpgradeRarity.Mythic: return "MYTHIC";
            default: return "COMMON";
        }
    }

    private string GetUpgradeRarityHex(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return "003A8C";
            case UpgradeRarity.Epic: return "4B1478";
            case UpgradeRarity.Legend: return "7A4A00";
            case UpgradeRarity.Ancient: return "8A2A08";
            case UpgradeRarity.Mythic: return "A00052";
            default: return "0B5D1E";
        }
    }

    private string NormalizeChoicePanelHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return "FFFFFF";

        string cleaned = hex.Trim().TrimStart('#').ToUpperInvariant();
        if (cleaned.Length > 6) cleaned = cleaned.Substring(0, 6);
        while (cleaned.Length < 6) cleaned += "F";
        return cleaned;
    }

    private Color GetUpgradeRarityButtonColor(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return new Color(0.72f, 0.86f, 1f, 1f);
            case UpgradeRarity.Epic: return new Color(0.86f, 0.72f, 1f, 1f);
            case UpgradeRarity.Legend: return new Color(1f, 0.84f, 0.6f, 1f);
            case UpgradeRarity.Ancient: return new Color(1f, 0.74f, 0.58f, 1f);
            case UpgradeRarity.Mythic: return new Color(1f, 0.62f, 0.78f, 1f);
            default: return new Color(0.82f, 1f, 0.82f, 1f);
        }
    }

    public void HidePopup() { HidePanel(popupPanel); }
    public void SetSkillTreeInfo(string info) { if (skillTreeInfoText != null) skillTreeInfoText.text = info; }

    private void ShowPopupPanel()
    {
        ShowPanel(popupPanel);
        if (popupPanel == null) return;

        popupPanel.transform.SetAsLastSibling();
        CanvasGroup group = popupPanel.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }
    }

    private void SetPopupText(TextMeshProUGUI text, string value, bool visible)
    {
        if (text == null) return;

        if (visible) SetPopupChildAncestorsActive(text.transform);
        text.gameObject.SetActive(visible);
        text.enabled = visible;
        text.text = visible ? value : string.Empty;
        if (visible) text.color = Color.black;
    }

    private void SetPopupChildAncestorsActive(Transform child)
    {
        Transform current = child;
        Transform popupRoot = popupPanel != null ? popupPanel.transform : null;
        while (current != null && current != popupRoot)
        {
            current.gameObject.SetActive(true);
            current = current.parent;
        }
    }

    private void ShowExclusivePanel(GameObject targetPanel)
    {
        HidePanelIfDifferent(mainMenuPanel, targetPanel);
        HidePanelIfDifferent(saveLoadPanel, targetPanel);
        HidePanelIfDifferent(classSelectionPanel, targetPanel);
        HidePanelIfDifferent(combatPanel, targetPanel);
        HidePanelIfDifferent(popupPanel, targetPanel);
        HidePanelIfDifferent(skillTreePanel, targetPanel);
        HidePanelIfDifferent(equipmentPanel, targetPanel);
        HidePanelIfDifferent(shopPanel, targetPanel);
        HidePanelIfDifferent(soulPanel, targetPanel);
        HidePanelIfDifferent(skillPanel, targetPanel);
        HidePanelIfDifferent(gachaShopPanel, targetPanel);
        HidePanelIfDifferent(areaPreviewPanel, targetPanel);
        HidePanelIfDifferent(endlessSavePanel, targetPanel);
        HidePanelIfDifferent(endlessRunPanel, targetPanel);
        ShowPanel(targetPanel);
    }

    private void HidePanelIfDifferent(GameObject panel, GameObject targetPanel)
    {
        if (panel == null || panel == targetPanel) return;
        HidePanel(panel);
    }

    private void ShowPanel(GameObject panel)
    {
        if (panel == null) return;

        SmoothPanelMotion motion = EnsurePanelMotion(panel);
        if (motion != null) motion.Show();
        else panel.SetActive(true);
    }

    private void HidePanel(GameObject panel)
    {
        if (panel == null) return;

        SmoothPanelMotion motion = panel.GetComponent<SmoothPanelMotion>();
        if (motion != null) motion.Hide();
        else panel.SetActive(false);
    }

    private SmoothPanelMotion EnsurePanelMotion(GameObject panel)
    {
        if (panel == null) return null;
        return panel.GetComponent<SmoothPanelMotion>() ?? panel.AddComponent<SmoothPanelMotion>();
    }

    private void ConfigurePopupButton(Button button, TextMeshProUGUI text, bool visible, string label, Color tint)
    {
        if (button == null) return;

        ButtonChildGraphicState.Ensure(button);
        if (visible) SetPopupChildAncestorsActive(button.transform);
        button.gameObject.SetActive(visible);
        button.interactable = visible;
        button.enabled = visible;
        CanvasGroup buttonGroup = button.GetComponent<CanvasGroup>();
        if (buttonGroup != null)
        {
            buttonGroup.alpha = visible ? 1f : 0f;
            buttonGroup.interactable = visible;
            buttonGroup.blocksRaycasts = visible;
        }

        if (text != null)
        {
            text.gameObject.SetActive(visible);
            text.enabled = visible;
            text.text = visible ? label : string.Empty;
            text.color = Color.black;
        }

        Graphic targetGraphic = button.targetGraphic != null
            ? button.targetGraphic
            : button.GetComponentInChildren<Image>(true);
        if (targetGraphic != null)
        {
            targetGraphic.gameObject.SetActive(visible);
            targetGraphic.enabled = visible;
            targetGraphic.color = visible ? tint : Color.white;
        }

    }
}
