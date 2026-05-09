using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopPanel
{
    private const string LogPrefix = "[Shop]";
    private readonly GameSceneUIStyler.ShopPanelRefs refs;
    private readonly GameFlowView gameFlowView;
    private readonly Func<int> getCoins;
    private readonly Func<int, bool> trySpendCoins;
    private readonly Action<EquipmentItem> onBuyItem;
    private readonly Action<string> updateUi;
    private readonly FixedShopDefinition[] shopDefinitions;

    private readonly Dictionary<int, List<EquipmentItem>> shopStocks = new Dictionary<int, List<EquipmentItem>>();
    private readonly Dictionary<EquipmentItem, GameObject> itemSlotObjects = new Dictionary<EquipmentItem, GameObject>();
    private EquipmentItem selectedItem;
    private int currentShopIndex = 0;

    public ShopPanel(GameSceneUIStyler.ShopPanelRefs refs, GameFlowView gameFlowView, Func<int> getCoins, FixedShopDefinition[] shopDefinitions, Func<int, bool> trySpendCoins, Action<EquipmentItem> onBuyItem, Action<string> updateUi)
    {
        this.refs = refs;
        this.gameFlowView = gameFlowView;
        this.getCoins = getCoins;
        this.shopDefinitions = shopDefinitions;
        this.trySpendCoins = trySpendCoins;
        this.onBuyItem = onBuyItem;
        this.updateUi = updateUi;
    }

    public void Reset()
    {
        Debug.Log($"{LogPrefix} Reset shop stock.");
        shopStocks.Clear();
        selectedItem = null;
        currentShopIndex = 0;
        EnsureShopStock(currentShopIndex);
        UpdatePanel();
    }

    public void Open()
    {
        Debug.Log($"{LogPrefix} Open panel.");
        EnsureShopStock(currentShopIndex);
        if (gameFlowView != null) gameFlowView.ShowShopPanel();
        selectedItem = null;
        UpdatePanel();
    }

    public void OpenShop(int shopIndex)
    {
        currentShopIndex = Mathf.Clamp(shopIndex, 0, Mathf.Max(0, GetShopCount() - 1));
        EnsureShopStock(currentShopIndex);
        Open();
    }

    public void Close() { Debug.Log($"{LogPrefix} Close panel."); if (gameFlowView != null) gameFlowView.HideShopPanel(); }

    public void UpdateTimer(float dt)
    {
        if (refs.panelObject != null && refs.panelObject.activeInHierarchy)
        {
            ApplyFixedShopUiState();
        }
    }

    public void ManualRefresh()
    {
        Debug.Log($"{LogPrefix} Manual refresh ignored. Fixed stock shop.");
        updateUi("This shop has fixed stock.");
        ApplyFixedShopUiState();
    }

    private void EnsureShopStock(int shopIndex)
    {
        if (shopStocks.ContainsKey(shopIndex)) return;

        List<EquipmentItem> stock = new List<EquipmentItem>();
        if (shopDefinitions != null && shopIndex >= 0 && shopIndex < shopDefinitions.Length && shopDefinitions[shopIndex] != null && shopDefinitions[shopIndex].stock != null)
        {
            for (int i = 0; i < shopDefinitions[shopIndex].stock.Length; i++)
            {
                ItemConfig config = shopDefinitions[shopIndex].stock[i];
                if (config != null) stock.Add(EquipmentItem.FromConfig(config));
            }
        }

        shopStocks[shopIndex] = stock;
    }

    private List<EquipmentItem> GetCurrentStock()
    {
        EnsureShopStock(currentShopIndex);
        return shopStocks.TryGetValue(currentShopIndex, out List<EquipmentItem> stock) ? stock : new List<EquipmentItem>();
    }

    private int GetShopCount()
    {
        return shopDefinitions != null && shopDefinitions.Length > 0 ? shopDefinitions.Length : 1;
    }

    private string GetCurrentShopName()
    {
        if (shopDefinitions != null && currentShopIndex >= 0 && currentShopIndex < shopDefinitions.Length && shopDefinitions[currentShopIndex] != null && !string.IsNullOrWhiteSpace(shopDefinitions[currentShopIndex].shopName))
        {
            return shopDefinitions[currentShopIndex].shopName.Trim();
        }

        return $"Shop {currentShopIndex + 1}";
    }

    private void ApplyFixedShopUiState()
    {
        if (refs.refreshButton != null) refs.refreshButton.gameObject.SetActive(false);
        if (refs.refreshCostText != null) refs.refreshCostText.gameObject.SetActive(false);
        if (refs.timerText != null)
        {
            refs.timerText.text = GetCurrentShopName().ToUpperInvariant();
        }
    }

    public void BuySelected() {
        if (selectedItem == null) return;
        int p = GetBuyPrice(selectedItem);
        Debug.Log($"{LogPrefix} Buy selected item: {selectedItem.displayName}, cost={p}.");
        if (trySpendCoins(p)) { onBuyItem(EquipmentItem.FromConfig(selectedItem.config)); updateUi($"Bought {GameSceneUIStyler.ColorizeItemName(selectedItem)}"); UpdatePanel(); }
        else { Debug.LogWarning($"{LogPrefix} Purchase failed: not enough gold for {selectedItem.displayName}."); updateUi("<color=#7A0000>Not enough Gold!</color>"); }
    }

    public void UpdatePanel() {
        if (refs.panelObject == null || !refs.panelObject.activeInHierarchy) return;
        ApplyFixedShopUiState();
        if (refs.walletText != null) refs.walletText.text = $"Gold: {getCoins()}";
        if (refs.itemsGridParent != null) {
            itemSlotObjects.Clear();
            foreach (Transform child in refs.itemsGridParent) GameObject.Destroy(child.gameObject);
            if (refs.shopSlotPrefab == null) return;
            foreach (var item in GetCurrentStock()) {
                var go = GameObject.Instantiate(refs.shopSlotPrefab, refs.itemsGridParent);
                itemSlotObjects[item] = go;
                Image img = FindSlotIconImage(go);
                var priceTr = go.transform.Find("PriceText");
                var pTxt = priceTr != null ? priceTr.GetComponent<TextMeshProUGUI>() : go.GetComponentInChildren<TextMeshProUGUI>();

                if (img != null && item.config != null) GameSceneUIStyler.SetItemIcon(img, item.config.itemIcon);
                if (pTxt != null) pTxt.text = $"{GetBuyPrice(item)}G";
                ConfigureItemTooltip(go, item);
                ApplySlotSelectionVisual(go, selectedItem != null && selectedItem == item);
                var b = go.GetComponent<Button>();
                if (b != null) { ApplyButtonMotion(b, false); var itm = item; b.onClick.AddListener(() => SelectItem(itm)); }
            }
        }
        RefreshSelectionUI();
    }

    private void SelectItem(EquipmentItem itm) { selectedItem = itm; Debug.Log($"{LogPrefix} Select item: {itm.displayName}."); RefreshSelectionVisuals(); RefreshSelectionUI(); }

    private void RefreshSelectionVisuals()
    {
        foreach (KeyValuePair<EquipmentItem, GameObject> slotPair in itemSlotObjects)
        {
            ApplySlotSelectionVisual(slotPair.Value, selectedItem != null && selectedItem == slotPair.Key);
        }
    }

    private void ApplySlotSelectionVisual(GameObject slotRoot, bool selected)
    {
        if (slotRoot == null) return;

        ItemSlotFrameVisual frameVisual = slotRoot.GetComponent<ItemSlotFrameVisual>();
        bool hasCustomFrameForState = frameVisual != null && frameVisual.ApplySelectedState(selected);

        Outline outline = slotRoot.GetComponent<Outline>();
        if (outline == null) outline = slotRoot.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.84f, 0.2f, 1f);
        outline.effectDistance = new Vector2(5f, -5f);
        outline.useGraphicAlpha = false;
        outline.enabled = selected && !hasCustomFrameForState;

        RectTransform rect = slotRoot.transform as RectTransform;
        if (rect != null && frameVisual == null) rect.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
    }

    private Image FindSlotIconImage(GameObject slotRoot)
    {
        if (slotRoot == null) return null;

        ItemSlotFrameVisual frameVisual = slotRoot.GetComponent<ItemSlotFrameVisual>();
        if (frameVisual != null && frameVisual.ItemImage != null) return frameVisual.ItemImage;

        Transform iconTransform = slotRoot.transform.Find("Icon") ?? slotRoot.transform.Find("Image");
        Image namedIcon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (namedIcon != null && !IsSlotFrameImage(frameVisual, namedIcon)) return namedIcon;

        Image rootImage = slotRoot.GetComponent<Image>();
        if (rootImage != null && !IsSlotFrameImage(frameVisual, rootImage)) return rootImage;

        Image[] images = slotRoot.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image != null && image != rootImage && !IsSlotFrameImage(frameVisual, image)) return image;
        }

        return null;
    }

    private bool IsSlotFrameImage(ItemSlotFrameVisual frameVisual, Image image)
    {
        return frameVisual != null && frameVisual.IsFrameImage(image);
    }

    private string BuildSelectedItemStats(EquipmentItem item)
    {
        if (item == null) return "";

        int buyPrice = GetBuyPrice(item);
        List<string> lines = new List<string>();

        lines.Add($"Rarity: {item.rarity}");

        if (item.category != ItemCategory.Equipment)
        {
            lines.Add($"Type: {item.category}");

            if (item.config != null && item.config.effectType != ConsumableEffect.None)
            {
                lines.Add($"Effect: {item.config.effectType}");
                lines.Add($"Amount: {GameTextFormatter.FormatWholeNonZero(item.config.effectAmount)}");

                if (item.config.effectDuration > 0)
                {
                    lines.Add($"Duration: {GameTextFormatter.FormatSeconds(item.config.effectDuration)}");
                }
            }
        }
        else
        {
            lines.Add($"Slot: {item.slot}");

            if (!string.IsNullOrWhiteSpace(item.config?.setId))
            {
                string setName = string.IsNullOrWhiteSpace(item.config.setDisplayName) ? item.config.setId : item.config.setDisplayName;
                lines.Add($"Set: {setName} ({Mathf.Max(1, item.config.setPieceCount)} pieces)");
                if (!string.IsNullOrWhiteSpace(item.config.setBonusDescription)) lines.Add($"Set Bonus: {item.config.setBonusDescription}");
            }

            if (item.attackBonus > 0) lines.Add($"ATK: {GameTextFormatter.FormatSignedWhole(item.attackBonus)}");
            if (item.hpBonus > 0) lines.Add($"HP: {GameTextFormatter.FormatSignedWhole(item.hpBonus)}");
            if (item.armorBonus > 0) lines.Add($"DEF: {GameTextFormatter.FormatSignedWhole(item.armorBonus)}");
            if (item.armorPenetrationBonus > 0) lines.Add($"PEN: {GameTextFormatter.FormatSignedWhole(item.armorPenetrationBonus)}");
            if (item.speedBonus > 0) lines.Add($"SPD: {GameTextFormatter.FormatSignedWhole(item.speedBonus)}");
            if (item.effectResistanceBonus > 0) lines.Add($"RES: +{Mathf.RoundToInt(item.effectResistanceBonus * 100f)}%");

            if (item.weaponEffect != WeaponEffect.None)
            {
                lines.Add($"Effect: {item.weaponEffect}");
                lines.Add($"Proc: {Mathf.RoundToInt(item.effectChance * 100)}%");
            }
        }

        lines.Add("");
        lines.Add($"Buy Price: {buyPrice}G");
        lines.Add($"Sell Price: {item.sellPrice}G");

        return string.Join("\n", lines);
    }

    private void RefreshSelectionUI() {
        SetGroupVisible(refs.selectionActionGroup, selectedItem != null);
        if (selectedItem == null)
        {
            if (refs.selectedItemName != null) refs.selectedItemName.text = "";
            if (refs.selectedItemStats != null) refs.selectedItemStats.text = "Select an item to view details.";
            if (refs.selectedItemStats != null) refs.selectedItemStats.raycastTarget = false;
            if (refs.buyButton != null) refs.buyButton.interactable = false;
            return;
        }

        if (refs.selectedItemName != null) refs.selectedItemName.text = GameSceneUIStyler.ColorizeItemName(selectedItem);
        if (refs.selectedItemStats != null)
        {
            refs.selectedItemStats.text = BuildSelectedItemSummary(selectedItem);
            ConfigureSelectedItemTooltip();
        }
        if (refs.buyButton != null) refs.buyButton.interactable = getCoins() >= GetBuyPrice(selectedItem);
    }

    private string BuildSelectedItemSummary(EquipmentItem item)
    {
        if (item == null) return "";

        int buyPrice = GetBuyPrice(item);
        List<string> lines = new List<string>
        {
            $"{item.category} | {item.rarity}",
            $"Buy {buyPrice}G | Sell {item.sellPrice}G"
        };

        if (item.category == ItemCategory.Equipment)
        {
            List<string> stats = new List<string>();
            AddSummaryStat(stats, "HP", item.hpBonus);
            AddSummaryStat(stats, "ATK", item.attackBonus);
            AddSummaryStat(stats, "DEF", item.armorBonus);
            AddSummaryStat(stats, "PEN", item.armorPenetrationBonus);
            AddSummaryStat(stats, "SPD", item.speedBonus);
            AddSummaryPercent(stats, "RES", item.effectResistanceBonus);

            lines.Add($"Slot {item.slot}");
            lines.Add(stats.Count > 0 ? string.Join(" | ", stats) : "Stats: none");
            if (item.weaponEffect != WeaponEffect.None) lines.Add($"Special {item.weaponEffect} | {Mathf.RoundToInt(item.effectChance * 100f)}%");
        }
        else if (item.config != null && item.config.effectType != ConsumableEffect.None)
        {
            lines.Add($"{item.config.effectType} | {GameTextFormatter.FormatWholeNonZero(item.config.effectAmount)}");
        }

        return string.Join("\n", lines);
    }

    private void AddSummaryStat(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        lines.Add($"{label} {GameTextFormatter.FormatSignedWhole(value)}");
    }

    private void AddSummaryPercent(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        lines.Add($"{label} +{Mathf.RoundToInt(value * 100f)}%");
    }

    private void ConfigureSelectedItemTooltip()
    {
        if (refs.selectedItemStats == null) return;

        refs.selectedItemStats.raycastTarget = selectedItem != null;
        HoverTooltipTarget tooltip = refs.selectedItemStats.GetComponent<HoverTooltipTarget>() ?? refs.selectedItemStats.gameObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() => selectedItem != null
            ? new TooltipContent(selectedItem.displayName, BuildSelectedItemStats(selectedItem))
            : default);
    }

    private int GetBuyPrice(EquipmentItem item)
    {
        if (item == null) return 0;
        if (item.config != null && item.config.buyPrice > 0) return item.config.buyPrice;
        return Mathf.Max(1, Mathf.RoundToInt(item.sellPrice * 2.5f));
    }

    private void ApplyButtonMotion(Button button, bool allowColorTransition)
    {
        ButtonChildGraphicState.Ensure(button, !allowColorTransition);
    }

    private void SetGroupVisible(GameObject group, bool isVisible)
    {
        if (group == null) return;

        SmoothPanelMotion motion = group.GetComponent<SmoothPanelMotion>();
        if (motion != null)
        {
            if (isVisible) motion.Show();
            else motion.Hide();
            return;
        }

        group.SetActive(isVisible);
    }

    private void ConfigureItemTooltip(GameObject slotRoot, EquipmentItem item)
    {
        if (slotRoot == null || item == null) return;

        HoverTooltipTarget tooltip = slotRoot.GetComponent<HoverTooltipTarget>() ?? slotRoot.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() => new TooltipContent(item.displayName, BuildSelectedItemStats(item)));
    }

    public List<SaveManager.SavedShopStock> GetSavedData()
    {
        return new List<SaveManager.SavedShopStock>();
    }

    public void LoadSavedData(List<SaveManager.SavedShopStock> savedStocks, ItemConfig[] itemDatabase)
    {
        shopStocks.Clear();
        EnsureShopStock(currentShopIndex);
    }
}
