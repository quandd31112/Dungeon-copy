using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InvenstoryPanel
{
    private const string LogPrefix = "[Inventory]";
    private const float WeaponSwapDuration = 3f;
    private readonly GameSceneUIStyler.EquipmentPanelRefs refs;
    private readonly GameFlowView gameFlowView;
    private readonly Func<int> getCoins;
    private readonly Func<float> getMaxHp;
    private readonly Func<bool> shouldDelayWeaponSwap;
    private readonly Action<float> adjustHpAfterEquip;
    private readonly Action<int> addCoins;
    private readonly Action<string> updateUi;
    private readonly Func<EquipmentItem, bool> useConsumable;
    private readonly Func<float> getConsumableCooldown;
    private readonly Action onEquipmentChanged;

    private List<EquipmentItem> items = new List<EquipmentItem>();
    private readonly Dictionary<EquipmentItem, GameObject> itemSlotObjects = new Dictionary<EquipmentItem, GameObject>();
    private readonly Dictionary<EquipmentItem, TextMeshProUGUI> itemCooldownTexts = new Dictionary<EquipmentItem, TextMeshProUGUI>();
    private EquipmentItem equippedWeapon, equippedHelmet, equippedArmor, equippedPants, equippedBoots, equippedAccessory;
    private EquipmentItem selectedItem;
    private ItemConfig quickUseConfig;
    private float pendingWeaponSwapTimer;
    private EquipmentItem pendingWeaponTargetItem;
    private bool pendingWeaponUnequip;

    public InvenstoryPanel(GameSceneUIStyler.EquipmentPanelRefs refs, GameFlowView gameFlowView, Func<int> getCoins, Func<float> getMaxHp, Func<bool> shouldDelayWeaponSwap, Action<float> adjustHpAfterEquip, Action<int> addCoins, Action<string> updateUi, Func<EquipmentItem, bool> useConsumable, Func<float> getConsumableCooldown, Action onEquipmentChanged = null)
    {
        this.refs = refs; this.gameFlowView = gameFlowView; this.getCoins = getCoins; this.getMaxHp = getMaxHp;
        this.shouldDelayWeaponSwap = shouldDelayWeaponSwap;
        this.adjustHpAfterEquip = adjustHpAfterEquip; this.addCoins = addCoins; this.updateUi = updateUi; this.useConsumable = useConsumable;
        this.getConsumableCooldown = getConsumableCooldown;
        this.onEquipmentChanged = onEquipmentChanged;
        BindEquipSlots();
    }

    public void Reset() { Debug.Log($"{LogPrefix} Reset inventory state."); items.Clear(); itemSlotObjects.Clear(); itemCooldownTexts.Clear(); equippedWeapon = equippedHelmet = equippedArmor = equippedPants = equippedBoots = equippedAccessory = null; selectedItem = null; quickUseConfig = null; pendingWeaponSwapTimer = 0f; pendingWeaponTargetItem = null; pendingWeaponUnequip = false; UpdatePanel(); }
    public void Open() { Debug.Log($"{LogPrefix} Open panel."); if (gameFlowView != null) gameFlowView.ShowEquipmentPanel(); selectedItem = null; UpdatePanel(); }
    public void Close() { Debug.Log($"{LogPrefix} Close panel."); if (gameFlowView != null) gameFlowView.HideEquipmentPanel(); }

    public void AddItem(EquipmentItem newItem) {
        if (newItem == null) return;
        Debug.Log($"{LogPrefix} Add item: {newItem.displayName} x{newItem.quantity}.");
        if (newItem.MaxStack > 1) {
            var existing = items.Find(i => i.config == newItem.config && i.quantity < i.MaxStack);
            if (existing != null) { existing.quantity++; Debug.Log($"{LogPrefix} Stacked item {newItem.displayName}. New qty={existing.quantity}."); UpdatePanel(); return; }
        }
        items.Add(newItem); UpdatePanel();
    }

    public void ExecuteMainAction() {
        if (selectedItem == null) return;
        Debug.Log($"{LogPrefix} Execute main action for {selectedItem.displayName}. Equipped={IsEquipped(selectedItem)} Category={selectedItem.category}.");
        if (selectedItem.config != null && selectedItem.config.category == ItemCategory.Consumable) {
            if (useConsumable(selectedItem)) { selectedItem.quantity--; if (selectedItem.quantity <= 0) items.Remove(selectedItem); UpdatePanel(); }
        } else if (selectedItem.config != null && selectedItem.config.category == ItemCategory.Equipment) {
            if (CanDelayWeaponSwap(selectedItem))
            {
                TryStartWeaponSwap(selectedItem);
                RefreshSelectionUI();
                return;
            }

            float prevHp = getMaxHp();
            if (IsEquipped(selectedItem)) UnequipItem(selectedItem.slot); else EquipItem(selectedItem);
            adjustHpAfterEquip(prevHp);
            onEquipmentChanged?.Invoke();
            UpdatePanel();
        } else {
            updateUi($"{GameSceneUIStyler.ColorizeItemName(selectedItem)} is a material. Sell it or keep it for later.");
        }
    }

    public bool HasSelectedConsumableForQuickSlot()
    {
        return selectedItem != null && selectedItem.config != null && selectedItem.config.category == ItemCategory.Consumable;
    }

    public bool AssignSelectedToQuickSlot()
    {
        if (!HasSelectedConsumableForQuickSlot())
        {
            updateUi("Select a consumable item in inventory first.");
            return false;
        }

        quickUseConfig = selectedItem.config;
        Debug.Log($"{LogPrefix} Assigned quick slot: {selectedItem.displayName}.");
        updateUi($"Assigned {GameSceneUIStyler.ColorizeItemName(selectedItem)} to quick slot.");
        RefreshLiveVisuals();
        RefreshSelectionUI();
        return true;
    }

    public bool UseQuickSlotItem()
    {
        EquipmentItem quickItem = FindQuickUseItem();
        if (quickUseConfig == null)
        {
            updateUi("Quick slot is empty.");
            return false;
        }

        if (quickItem == null)
        {
            updateUi($"No {GameSceneUIStyler.ColorizeItemName(quickUseConfig)} left in inventory.");
            RefreshLiveVisuals();
            RefreshSelectionUI();
            return false;
        }

        if (!useConsumable(quickItem))
        {
            RefreshLiveVisuals();
            RefreshSelectionUI();
            return false;
        }

        quickItem.quantity--;
        if (quickItem.quantity <= 0)
        {
            if (selectedItem == quickItem) selectedItem = null;
            items.Remove(quickItem);
        }

        UpdatePanel();
        return true;
    }

    public ItemConfig GetQuickUseConfig() => quickUseConfig;

    public string GetQuickUseConfigName() => quickUseConfig != null ? quickUseConfig.itemName : string.Empty;

    public bool HasPendingEquipmentChange() => IsWeaponSwapPending();

    public int GetQuickUseQuantity()
    {
        EquipmentItem quickItem = FindQuickUseItem();
        return quickItem != null ? quickItem.quantity : 0;
    }

    public void LoadQuickUseAssignment(string configName, ItemConfig[] db)
    {
        quickUseConfig = null;
        if (string.IsNullOrWhiteSpace(configName) || db == null) return;

        quickUseConfig = Array.Find(db, item => item != null && string.Equals(item.itemName, configName, StringComparison.OrdinalIgnoreCase));
        Debug.Log($"{LogPrefix} Load quick slot assignment: {(quickUseConfig != null ? quickUseConfig.itemName : "None")}.");
    }

    public void SellSelected() {
        SellSelectedAmount(1);
    }

    public void SellSelectedTen() => SellSelectedAmount(10);

    public void SellSelectedAll()
    {
        if (selectedItem == null) return;
        SellSelectedAmount(IsEquipped(selectedItem) ? 1 : selectedItem.quantity);
    }

    public void SellSelectedAmount(int amount)
    {
        if (selectedItem == null) return;
        if (IsWeaponInteractionLocked(selectedItem))
        {
            updateUi($"Weapon change in progress... {Mathf.CeilToInt(pendingWeaponSwapTimer)}s");
            return;
        }

        int sellAmount = IsEquipped(selectedItem) ? 1 : Mathf.Clamp(amount, 1, selectedItem.quantity);
        int totalPrice = selectedItem.sellPrice * sellAmount;
        string itemName = selectedItem.displayName;
        string coloredItemName = GameSceneUIStyler.ColorizeItemName(selectedItem);

        addCoins(totalPrice);
        updateUi(sellAmount > 1 ? $"Sold {sellAmount}x {coloredItemName} for {totalPrice}G" : $"Sold {coloredItemName} for {totalPrice}G");
        Debug.Log($"{LogPrefix} Sell item: {itemName} x{sellAmount} for {totalPrice}G.");

        if (IsEquipped(selectedItem))
        {
            RemoveEquippedItem(selectedItem.slot);
            selectedItem = null;
            UpdatePanel();
            return;
        }

        selectedItem.quantity -= sellAmount;
        if (selectedItem.quantity <= 0)
        {
            items.Remove(selectedItem);
            selectedItem = null;
        }

        UpdatePanel();
    }

    private void EquipItem(EquipmentItem item) { Debug.Log($"{LogPrefix} Equip item: {item.displayName} to slot {item.slot}."); UnequipItem(item.slot); items.Remove(item); switch (item.slot) { case EquipmentSlot.Weapon: equippedWeapon = item; break; case EquipmentSlot.Helmet: equippedHelmet = item; break; case EquipmentSlot.Armor: equippedArmor = item; break; case EquipmentSlot.Pants: equippedPants = item; break; case EquipmentSlot.Boots: equippedBoots = item; break; case EquipmentSlot.Accessory: equippedAccessory = item; break; } }
    private void UnequipItem(EquipmentSlot slot) { EquipmentItem old = null; switch (slot) { case EquipmentSlot.Weapon: old = equippedWeapon; equippedWeapon = null; break; case EquipmentSlot.Helmet: old = equippedHelmet; equippedHelmet = null; break; case EquipmentSlot.Armor: old = equippedArmor; equippedArmor = null; break; case EquipmentSlot.Pants: old = equippedPants; equippedPants = null; break; case EquipmentSlot.Boots: old = equippedBoots; equippedBoots = null; break; case EquipmentSlot.Accessory: old = equippedAccessory; equippedAccessory = null; break; } if (old != null) { Debug.Log($"{LogPrefix} Unequip item: {old.displayName} from slot {slot}."); items.Add(old); } }
    private void RemoveEquippedItem(EquipmentSlot slot) { switch (slot) { case EquipmentSlot.Weapon: equippedWeapon = null; break; case EquipmentSlot.Helmet: equippedHelmet = null; break; case EquipmentSlot.Armor: equippedArmor = null; break; case EquipmentSlot.Pants: equippedPants = null; break; case EquipmentSlot.Boots: equippedBoots = null; break; case EquipmentSlot.Accessory: equippedAccessory = null; break; } }
    private bool IsEquipped(EquipmentItem i) => i == equippedWeapon || i == equippedHelmet || i == equippedArmor || i == equippedPants || i == equippedBoots || i == equippedAccessory;

    public float GetEquippedHpBonus() => (equippedHelmet?.hpBonus ?? 0) + (equippedArmor?.hpBonus ?? 0) + (equippedPants?.hpBonus ?? 0) + (equippedBoots?.hpBonus ?? 0) + (equippedAccessory?.hpBonus ?? 0) + GetActiveSetBonus(item => item.setBonusHp);
    public float GetEquippedAttackBonus() => (equippedWeapon?.attackBonus ?? 0) + (equippedAccessory?.attackBonus ?? 0) + GetActiveSetBonus(item => item.setBonusAttack);
    public float GetEquippedArmorBonus() => (equippedHelmet?.armorBonus ?? 0) + (equippedArmor?.armorBonus ?? 0) + (equippedPants?.armorBonus ?? 0) + (equippedAccessory?.armorBonus ?? 0) + GetActiveSetBonus(item => item.setBonusArmor);
    public float GetEquippedArmorPenetrationBonus() => (equippedWeapon?.armorPenetrationBonus ?? 0) + (equippedAccessory?.armorPenetrationBonus ?? 0) + GetActiveSetBonus(item => item.setBonusArmorPenetration);
    public float GetEquippedSpeedBonus() => (equippedBoots?.speedBonus ?? 0) + (equippedWeapon?.speedBonus ?? 0) + (equippedAccessory?.speedBonus ?? 0) + GetActiveSetBonus(item => item.setBonusSpeed);
    public float GetEquippedEffectResistanceBonus() => (equippedHelmet?.effectResistanceBonus ?? 0) + (equippedArmor?.effectResistanceBonus ?? 0) + (equippedPants?.effectResistanceBonus ?? 0) + (equippedBoots?.effectResistanceBonus ?? 0) + (equippedAccessory?.effectResistanceBonus ?? 0) + GetActiveSetBonus(item => item.setBonusEffectResistance);
    public EquipmentItem GetEquippedWeapon() => equippedWeapon;

    private float GetActiveSetBonus(Func<EquipmentItem, float> selectBonus)
    {
        if (selectBonus == null) return 0f;

        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, EquipmentItem> prototypes = new Dictionary<string, EquipmentItem>(StringComparer.OrdinalIgnoreCase);

        foreach (EquipmentItem item in GetEquippedItems())
        {
            if (item == null || string.IsNullOrWhiteSpace(item.setId)) continue;

            if (!counts.ContainsKey(item.setId)) counts[item.setId] = 0;
            counts[item.setId]++;

            if (!prototypes.ContainsKey(item.setId)) prototypes[item.setId] = item;
        }

        float total = 0f;
        foreach (KeyValuePair<string, int> pair in counts)
        {
            EquipmentItem prototype = prototypes[pair.Key];
            int requiredPieces = Mathf.Max(1, prototype.setBonusRequiredPieces);
            if (pair.Value >= requiredPieces) total += selectBonus(prototype);
        }

        return total;
    }

    private IEnumerable<EquipmentItem> GetEquippedItems()
    {
        yield return equippedWeapon;
        yield return equippedHelmet;
        yield return equippedArmor;
        yield return equippedPants;
        yield return equippedBoots;
        yield return equippedAccessory;
    }

    public void UpdatePanel() {
        if (refs.panelObject == null || !refs.panelObject.activeInHierarchy) return;
        if (refs.walletText != null) refs.walletText.text = $"Gold: {getCoins()}";

        UpdateEquipSlotUI(refs.weaponImage, equippedWeapon); UpdateEquipSlotUI(refs.helmetImage, equippedHelmet); UpdateEquipSlotUI(refs.armorImage, equippedArmor);
        UpdateEquipSlotUI(refs.pantsImage, equippedPants); UpdateEquipSlotUI(refs.bootsImage, equippedBoots); UpdateEquipSlotUI(refs.accessoryImage, equippedAccessory);
        ApplyEquipSlotSelectionVisual(refs.weaponImage, selectedItem != null && selectedItem == equippedWeapon);
        ApplyEquipSlotSelectionVisual(refs.helmetImage, selectedItem != null && selectedItem == equippedHelmet);
        ApplyEquipSlotSelectionVisual(refs.armorImage, selectedItem != null && selectedItem == equippedArmor);
        ApplyEquipSlotSelectionVisual(refs.pantsImage, selectedItem != null && selectedItem == equippedPants);
        ApplyEquipSlotSelectionVisual(refs.bootsImage, selectedItem != null && selectedItem == equippedBoots);
        ApplyEquipSlotSelectionVisual(refs.accessoryImage, selectedItem != null && selectedItem == equippedAccessory);

        if (refs.itemsGridParent != null) {
            itemSlotObjects.Clear();
            itemCooldownTexts.Clear();
            foreach (Transform child in refs.itemsGridParent) GameObject.Destroy(child.gameObject);
            if (refs.itemSlotPrefab == null) return;
            foreach (var item in items) {
                var go = GameObject.Instantiate(refs.itemSlotPrefab, refs.itemsGridParent);
                itemSlotObjects[item] = go;
                Image img = FindSlotIconImage(go);
                var txtTr = go.transform.Find("QtyText");
                var tmp = txtTr != null ? txtTr.GetComponent<TextMeshProUGUI>() : go.GetComponentInChildren<TextMeshProUGUI>();
                TextMeshProUGUI cooldownText = GetOrCreateSlotCooldownText(go);
                
                if (img != null && item.config != null) GameSceneUIStyler.SetItemIcon(img, item.config.itemIcon);
                ConfigureQuantityText(tmp, item);
                ConfigureCooldownText(cooldownText, item);
                itemCooldownTexts[item] = cooldownText;
                ApplySlotSelectionVisual(go, selectedItem != null && selectedItem == item);
                ConfigureItemTooltip(go, item);
                var b = go.GetComponent<Button>();
                if (b != null) { ApplyButtonMotion(b, false); var itm = item; b.onClick.AddListener(() => SelectItem(itm)); }
            }
        }
        RefreshSelectionUI();
    }

    private void UpdateEquipSlotUI(Image img, EquipmentItem item) => GameSceneUIStyler.SetItemIcon(img, item?.config?.itemIcon);
    private void BindEquipSlots()
    {
        ApplyButtonMotion(refs.weaponButton, false);
        ApplyButtonMotion(refs.helmetButton, false);
        ApplyButtonMotion(refs.armorButton, false);
        ApplyButtonMotion(refs.pantsButton, false);
        ApplyButtonMotion(refs.bootsButton, false);
        ApplyButtonMotion(refs.accessoryButton, false);

        refs.weaponButton?.onClick.AddListener(() => SelectItem(equippedWeapon));
        refs.helmetButton?.onClick.AddListener(() => SelectItem(equippedHelmet));
        refs.armorButton?.onClick.AddListener(() => SelectItem(equippedArmor));
        refs.pantsButton?.onClick.AddListener(() => SelectItem(equippedPants));
        refs.bootsButton?.onClick.AddListener(() => SelectItem(equippedBoots));
        refs.accessoryButton?.onClick.AddListener(() => SelectItem(equippedAccessory));

        ConfigureEquipSlotTooltips();
    }
    private void SelectItem(EquipmentItem item) { if (item != null) { selectedItem = item; Debug.Log($"{LogPrefix} Select item: {item.displayName}."); RefreshSelectionVisuals(); RefreshSelectionUI(); } }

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

    private void ConfigureQuantityText(TextMeshProUGUI tmp, EquipmentItem item)
    {
        if (tmp == null || item == null) return;

        tmp.text = item.MaxStack > 1 && item.quantity > 1 ? $"x{item.quantity}" : "";
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(0.6f, 0f, 0f, 1f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = Color.black;
        tmp.alignment = TextAlignmentOptions.BottomRight;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        RectTransform rect = tmp.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-6f, 6f);
        rect.sizeDelta = new Vector2(72f, 36f);
    }

    private TextMeshProUGUI GetOrCreateSlotCooldownText(GameObject slotRoot)
    {
        if (slotRoot == null) return null;

        Transform textTransform = slotRoot.transform.Find("CooldownText");
        TextMeshProUGUI tmp = textTransform != null ? textTransform.GetComponent<TextMeshProUGUI>() : null;
        if (tmp != null) return tmp;

        GameObject textObject = new GameObject("CooldownText");
        textObject.transform.SetParent(slotRoot.transform, false);
        tmp = textObject.AddComponent<TextMeshProUGUI>();

        TextMeshProUGUI source = refs.selectedItemName;
        if (source != null)
        {
            tmp.font = source.font;
            tmp.fontSharedMaterial = source.fontSharedMaterial;
        }

        RectTransform rect = tmp.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return tmp;
    }

    private void ConfigureCooldownText(TextMeshProUGUI tmp, EquipmentItem item)
    {
        if (tmp == null || item == null) return;

        float cooldown = GetConsumableCooldown();
        bool showCooldown = item.config != null && item.config.category == ItemCategory.Consumable && cooldown > 0.05f;

        tmp.text = showCooldown ? $"{Mathf.CeilToInt(cooldown)}s" : "";
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.55f, 0f, 0f, 1f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.gameObject.SetActive(showCooldown);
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

    private void ApplyEquipSlotSelectionVisual(Image slotImage, bool selected)
    {
        if (slotImage == null) return;

        Outline outline = slotImage.GetComponent<Outline>();
        if (outline == null) outline = slotImage.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.84f, 0.2f, 1f);
        outline.effectDistance = new Vector2(4f, -4f);
        outline.useGraphicAlpha = false;
        outline.enabled = selected;

        RectTransform rect = slotImage.rectTransform;
        if (rect != null) rect.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
    }

    private void RefreshSelectionVisuals()
    {
        ApplyEquipSlotSelectionVisual(refs.weaponImage, selectedItem != null && selectedItem == equippedWeapon);
        ApplyEquipSlotSelectionVisual(refs.helmetImage, selectedItem != null && selectedItem == equippedHelmet);
        ApplyEquipSlotSelectionVisual(refs.armorImage, selectedItem != null && selectedItem == equippedArmor);
        ApplyEquipSlotSelectionVisual(refs.pantsImage, selectedItem != null && selectedItem == equippedPants);
        ApplyEquipSlotSelectionVisual(refs.bootsImage, selectedItem != null && selectedItem == equippedBoots);
        ApplyEquipSlotSelectionVisual(refs.accessoryImage, selectedItem != null && selectedItem == equippedAccessory);

        foreach (KeyValuePair<EquipmentItem, GameObject> slotPair in itemSlotObjects)
        {
            ApplySlotSelectionVisual(slotPair.Value, selectedItem != null && selectedItem == slotPair.Key);
        }
    }

    private void RefreshSelectionUI() {
        SetGroupVisible(refs.detailGroup, selectedItem != null);
        SetGroupVisible(refs.selectionActionGroup, selectedItem != null);
        if (selectedItem == null) {
            if (refs.selectedItemName != null) refs.selectedItemName.text = "";
            if (refs.selectedItemStats != null) refs.selectedItemStats.text = "";
            if (refs.selectedItemStats != null) refs.selectedItemStats.raycastTarget = false;
            if (refs.useOrEquipButton != null) refs.useOrEquipButton.interactable = false;
            UpdateSellButtonStates(false, false, false);
            return;
        }

        float consumableCooldown = GetConsumableCooldown();
        if (refs.selectedItemName != null) refs.selectedItemName.text = GameSceneUIStyler.ColorizeItemName(selectedItem);
        if (refs.selectedItemStats != null)
        {
            refs.selectedItemStats.text = BuildSelectedItemSummary(selectedItem);
            ConfigureSelectedItemTooltip();
        }
        if (refs.useOrEquipButton != null) {
            var t = refs.useOrEquipButton.GetComponentInChildren<TextMeshProUGUI>();
            ItemCategory category = selectedItem.config != null ? selectedItem.config.category : selectedItem.category;
            bool weaponInteractionLocked = IsWeaponInteractionLocked(selectedItem);
            bool delayedWeaponSwap = CanDelayWeaponSwap(selectedItem);
            if (t != null)
            {
                if (category == ItemCategory.Consumable) t.text = consumableCooldown > 0.05f ? $"Use ({Mathf.CeilToInt(consumableCooldown)}s)" : "Use";
                else if (category == ItemCategory.Material) t.text = "Material";
                else if (weaponInteractionLocked) t.text = $"Switching ({Mathf.CeilToInt(pendingWeaponSwapTimer)}s)";
                else if (delayedWeaponSwap) t.text = IsEquipped(selectedItem) ? "Unequip (3s)" : "Equip (3s)";
                else t.text = IsEquipped(selectedItem) ? "Unequip" : "Equip";
            }
            refs.useOrEquipButton.interactable = category != ItemCategory.Material &&
                                                 !(category == ItemCategory.Consumable && consumableCooldown > 0.05f) &&
                                                 !weaponInteractionLocked;
        }

        bool canSellSingle = !IsWeaponInteractionLocked(selectedItem);
        bool canSellTen = !IsEquipped(selectedItem) && selectedItem.quantity >= 10 && !IsWeaponInteractionLocked(selectedItem);
        bool canSellAll = !IsEquipped(selectedItem) && selectedItem.quantity > 1 && !IsWeaponInteractionLocked(selectedItem);
        UpdateSellButtonStates(canSellSingle, canSellTen, canSellAll);
    }

    private string BuildSelectedItemStats(EquipmentItem item)
    {
        if (item == null) return "";

        ItemCategory category = item.config != null ? item.config.category : item.category;
        ItemRarity rarity = item.config != null ? item.config.rarity : item.rarity;
        List<string> lines = new List<string>();
        List<string> summary = new List<string>
        {
            $"Type: {category}",
            $"Rarity: {rarity}"
        };

        if (category == ItemCategory.Equipment)
        {
            summary.Add($"Slot: {item.slot}");
            summary.Add(IsEquipped(item) ? "Status: Equipped" : "Status: In Bag");
            lines.Add(FormatDetailRow(summary));

            if (IsWeaponInteractionLocked(item)) lines.Add(FormatDetailRow($"Changing weapon: {Mathf.CeilToInt(pendingWeaponSwapTimer)}s"));
            else if (CanDelayWeaponSwap(item)) lines.Add(FormatDetailRow("Weapon swap: 3s during combat"));

            if (!string.IsNullOrWhiteSpace(item.setId))
            {
                string setName = string.IsNullOrWhiteSpace(item.setDisplayName) ? item.setId : item.setDisplayName;
                lines.Add(FormatDetailRow($"Set: {setName}", $"{Mathf.Max(1, item.setPieceCount)} pieces"));
                if (!string.IsNullOrWhiteSpace(item.setBonusDescription)) lines.Add($"Set Bonus: {item.setBonusDescription}");
            }

            List<string> statLines = new List<string>();
            AddStatLabel(statLines, "HP", item.hpBonus);
            AddStatLabel(statLines, "ATK", item.attackBonus);
            AddStatLabel(statLines, "DEF", item.armorBonus);
            AddStatLabel(statLines, "PEN", item.armorPenetrationBonus);
            AddStatLabel(statLines, "SPD", item.speedBonus);
            AddPercentStatLabel(statLines, "RES", item.effectResistanceBonus);

            lines.Add(statLines.Count > 0 ? FormatDetailRow(statLines) : FormatDetailRow("Stats: None"));

            if (item.weaponEffect != WeaponEffect.None)
            {
                lines.Add($"Special: {DescribeWeaponEffect(item)}");
            }
        }
        else if (category == ItemCategory.Consumable && item.config != null)
        {
            summary.Add(quickUseConfig == item.config ? "Quick Slot: Assigned" : "Quick Slot: Empty");
            lines.Add(FormatDetailRow(summary));
            lines.Add($"Effect: {DescribeConsumableEffect(item.config)}");

            float cooldown = GetConsumableCooldown();
            if (cooldown > 0.05f) lines.Add(FormatDetailRow($"Cooldown: {GameTextFormatter.FormatSeconds(cooldown)}"));
        }
        else
        {
            lines.Add(FormatDetailRow(summary));
            lines.Add(FormatDetailRow("Material", "No direct combat effect", "Keep or sell"));
        }

        lines.Add(FormatDetailRow($"Qty: {item.quantity}", $"Sell: {item.sellPrice}G"));
        return string.Join("\n", lines);
    }

    private string BuildSelectedItemSummary(EquipmentItem item)
    {
        if (item == null) return "";

        ItemCategory category = item.config != null ? item.config.category : item.category;
        ItemRarity rarity = item.config != null ? item.config.rarity : item.rarity;
        List<string> lines = new List<string>
        {
            FormatDetailRow(category.ToString(), rarity.ToString(), $"Qty {item.quantity}")
        };

        if (category == ItemCategory.Equipment)
        {
            List<string> stats = new List<string>();
            AddStatLabel(stats, "HP", item.hpBonus);
            AddStatLabel(stats, "ATK", item.attackBonus);
            AddStatLabel(stats, "DEF", item.armorBonus);
            AddStatLabel(stats, "PEN", item.armorPenetrationBonus);
            AddStatLabel(stats, "SPD", item.speedBonus);
            AddPercentStatLabel(stats, "RES", item.effectResistanceBonus);

            lines.Add(FormatDetailRow($"Slot {item.slot}", IsEquipped(item) ? "Equipped" : "In Bag"));
            lines.Add(stats.Count > 0 ? FormatDetailRow(stats) : "Stats: none");

            if (item.weaponEffect != WeaponEffect.None)
            {
                lines.Add(FormatDetailRow($"Special {item.weaponEffect}", $"{Mathf.RoundToInt(item.effectChance * 100f)}%"));
            }
        }
        else if (category == ItemCategory.Consumable && item.config != null)
        {
            lines.Add(FormatDetailRow("Effect", DescribeConsumableEffect(item.config)));
            float cooldown = GetConsumableCooldown();
            if (cooldown > 0.05f) lines.Add(FormatDetailRow($"Cooldown {GameTextFormatter.FormatSeconds(cooldown)}"));
        }
        else
        {
            lines.Add("Material | no combat effect");
        }

        lines.Add(FormatDetailRow($"Sell {item.sellPrice}G"));
        return string.Join("\n", lines);
    }

    private string FormatDetailRow(params string[] parts) => FormatDetailRow((IEnumerable<string>)parts);

    private string FormatDetailRow(IEnumerable<string> parts)
    {
        if (parts == null) return "";

        List<string> cleaned = new List<string>();
        foreach (string part in parts)
        {
            if (!string.IsNullOrWhiteSpace(part)) cleaned.Add(part.Trim());
        }

        return cleaned.Count > 0 ? string.Join("   |   ", cleaned) : "";
    }

    private void AddStatLabel(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        lines.Add($"{label} {FormatSigned(value)}");
    }

    private void AddPercentStatLabel(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        lines.Add($"{label} {FormatSignedPercent(value)}");
    }

    private string DescribeWeaponEffect(EquipmentItem item)
    {
        int proc = Mathf.RoundToInt(item.effectChance * 100f);
        float power = item.effectMagnitude;

        switch (item.weaponEffect)
        {
            case WeaponEffect.Stun:
                return $"{proc}% chance to stun enemy for {GameTextFormatter.FormatSeconds(power)}";
            case WeaponEffect.Blind:
                return $"{proc}% chance to blind enemy for {GameTextFormatter.FormatSeconds(power)}";
            case WeaponEffect.Burn:
                return $"{proc}% chance to burn enemy for {GameTextFormatter.FormatWholeNonZero(power)} HP/s";
            case WeaponEffect.Poison:
                return $"{proc}% chance to poison enemy for {GameTextFormatter.FormatWholeNonZero(power)} HP/s";
            case WeaponEffect.Bleed:
                return $"{proc}% chance to bleed enemy for {GameTextFormatter.FormatWholeNonZero(power)} HP/s";
            case WeaponEffect.HealOverTime:
                return $"{proc}% chance to regenerate {GameTextFormatter.FormatWholeNonZero(power)} HP/s";
            case WeaponEffect.Execute:
                return $"{proc}% chance to execute enemies below {Mathf.RoundToInt(power * 100f)}% HP";
            case WeaponEffect.LowHpDamageBoost:
                return $"Damage {GameTextFormatter.FormatMultiplierPercent(power)} while your HP is below 30%";
            default:
                return $"{item.weaponEffect} ({proc}% chance, power {GameTextFormatter.FormatWholeNonZero(power)})";
        }
    }

    private string DescribeConsumableEffect(ItemConfig config)
    {
        switch (config.effectType)
        {
            case ConsumableEffect.HealHP:
                return $"Restore {GameTextFormatter.FormatWholeNonZero(config.effectAmount)} HP";
            case ConsumableEffect.BuffAttack:
                return $"ATK {FormatSigned(config.effectAmount)} for {GameTextFormatter.FormatSeconds(config.effectDuration)}";
            case ConsumableEffect.BuffSpeed:
                return $"SPD {FormatSigned(config.effectAmount)} for {GameTextFormatter.FormatSeconds(config.effectDuration)}";
            case ConsumableEffect.BuffMaxHP:
                return $"Max HP {FormatSigned(config.effectAmount)} for {GameTextFormatter.FormatSeconds(config.effectDuration)}";
            default:
                return "No usable effect";
        }
    }

    private string FormatSigned(float value) => GameTextFormatter.FormatSignedWhole(value);
    private string FormatSignedPercent(float value) => value > 0 ? $"+{Mathf.RoundToInt(value * 100f)}%" : $"{Mathf.RoundToInt(value * 100f)}%";

    private void ConfigureItemTooltip(GameObject slotRoot, EquipmentItem item)
    {
        if (slotRoot == null || item == null) return;

        HoverTooltipTarget tooltip = slotRoot.GetComponent<HoverTooltipTarget>() ?? slotRoot.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() => new TooltipContent(item.displayName, BuildSelectedItemStats(item)));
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

    private void ConfigureEquipSlotTooltips()
    {
        ConfigureEquipSlotTooltip(refs.weaponImage, () => equippedWeapon, "Weapon Slot");
        ConfigureEquipSlotTooltip(refs.helmetImage, () => equippedHelmet, "Helmet Slot");
        ConfigureEquipSlotTooltip(refs.armorImage, () => equippedArmor, "Armor Slot");
        ConfigureEquipSlotTooltip(refs.pantsImage, () => equippedPants, "Pants Slot");
        ConfigureEquipSlotTooltip(refs.bootsImage, () => equippedBoots, "Boots Slot");
        ConfigureEquipSlotTooltip(refs.accessoryImage, () => equippedAccessory, "Accessory Slot");
    }

    private void ConfigureEquipSlotTooltip(Graphic target, Func<EquipmentItem> resolver, string slotName)
    {
        if (target == null || resolver == null) return;

        target.raycastTarget = true;
        HoverTooltipTarget tooltip = target.gameObject.GetComponent<HoverTooltipTarget>() ?? target.gameObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() =>
        {
            EquipmentItem item = resolver();
            return item != null
                ? new TooltipContent(item.displayName, BuildSelectedItemStats(item))
                : new TooltipContent(slotName, "Empty slot.");
        });
    }

    private void UpdateSellButtonStates(bool canSellSingle, bool canSellTen, bool canSellAll)
    {
        if (refs.sellItemButton != null) refs.sellItemButton.interactable = canSellSingle;
        if (refs.sellTenButton != null) refs.sellTenButton.interactable = canSellTen;
        if (refs.sellAllButton != null) refs.sellAllButton.interactable = canSellAll;
    }

    private float GetConsumableCooldown()
    {
        return Mathf.Max(0f, getConsumableCooldown != null ? getConsumableCooldown() : 0f);
    }

    private EquipmentItem FindQuickUseItem()
    {
        if (quickUseConfig == null) return null;
        return items.Find(item => item != null && item.config == quickUseConfig && item.quantity > 0);
    }

    public void RefreshLiveVisuals()
    {
        UpdatePendingWeaponSwap();
        if (refs.panelObject == null || !refs.panelObject.activeInHierarchy) return;

        foreach (KeyValuePair<EquipmentItem, TextMeshProUGUI> cooldownEntry in itemCooldownTexts)
        {
            ConfigureCooldownText(cooldownEntry.Value, cooldownEntry.Key);
        }

        if (selectedItem != null) RefreshSelectionUI();
    }

    public List<SaveManager.SavedItemData> GetSavedData() {
        var l = new List<SaveManager.SavedItemData>();
        void Add(EquipmentItem e, bool eq) { if (e?.config != null) l.Add(new SaveManager.SavedItemData { configName = e.config.itemName, quantity = e.quantity, level = e.level, isEquipped = eq, equipSlot = e.slot }); }
        Add(equippedWeapon, true); Add(equippedHelmet, true); Add(equippedArmor, true); Add(equippedPants, true); Add(equippedBoots, true); Add(equippedAccessory, true);
        foreach (var i in items) Add(i, false);
        return l;
    }

    private bool IsWeaponSwapPending() => pendingWeaponSwapTimer > 0f && pendingWeaponTargetItem != null;

    private bool CanDelayWeaponSwap(EquipmentItem item)
    {
        return item != null &&
               item.slot == EquipmentSlot.Weapon &&
               shouldDelayWeaponSwap != null &&
               shouldDelayWeaponSwap();
    }

    private bool IsWeaponInteractionLocked(EquipmentItem item)
    {
        return item != null && item.slot == EquipmentSlot.Weapon && IsWeaponSwapPending();
    }

    private void TryStartWeaponSwap(EquipmentItem item)
    {
        if (item == null) return;

        if (IsWeaponSwapPending())
        {
            updateUi($"Weapon change in progress... {Mathf.CeilToInt(pendingWeaponSwapTimer)}s");
            return;
        }

        pendingWeaponSwapTimer = WeaponSwapDuration;
        pendingWeaponTargetItem = item;
        pendingWeaponUnequip = IsEquipped(item);

        string actionText = pendingWeaponUnequip ? "Unequipping" : "Switching weapon to";
        Debug.Log($"{LogPrefix} {actionText} {item.displayName}. Duration={WeaponSwapDuration}s.");
        updateUi($"{actionText} {GameSceneUIStyler.ColorizeItemName(item)}... {Mathf.CeilToInt(WeaponSwapDuration)}s");
    }

    private void UpdatePendingWeaponSwap()
    {
        if (!IsWeaponSwapPending()) return;

        pendingWeaponSwapTimer = Mathf.Max(0f, pendingWeaponSwapTimer - Time.deltaTime);
        if (pendingWeaponSwapTimer > 0f) return;

        CompletePendingWeaponSwap();
    }

    private void CompletePendingWeaponSwap()
    {
        if (pendingWeaponTargetItem == null) return;

        EquipmentItem targetItem = pendingWeaponTargetItem;
        bool shouldUnequip = pendingWeaponUnequip;

        pendingWeaponTargetItem = null;
        pendingWeaponUnequip = false;
        pendingWeaponSwapTimer = 0f;

        float prevHp = getMaxHp();
        if (shouldUnequip)
        {
            UnequipItem(EquipmentSlot.Weapon);
            updateUi($"Unequipped {GameSceneUIStyler.ColorizeItemName(targetItem)}.");
        }
        else
        {
            EquipItem(targetItem);
            updateUi($"Equipped {GameSceneUIStyler.ColorizeItemName(targetItem)}.");
        }

        adjustHpAfterEquip(prevHp);
        onEquipmentChanged?.Invoke();
        UpdatePanel();
    }

    public void LoadSavedData(List<SaveManager.SavedItemData> saved, ItemConfig[] db) {
        Debug.Log($"{LogPrefix} Load saved inventory. Entries={(saved != null ? saved.Count : 0)}.");
        Reset(); if (saved == null || db == null) return;
        foreach (var s in saved) {
            // KIỂM TRA DATA TRƯỚC KHI LOAD
            ItemConfig conf = Array.Find(db, x => x != null && x.itemName == s.configName);
            if (conf == null) continue; 
            var item = EquipmentItem.FromConfig(conf); item.quantity = s.quantity; item.level = s.level;
            if (s.isEquipped) { switch(s.equipSlot) { case EquipmentSlot.Weapon: equippedWeapon = item; break; case EquipmentSlot.Helmet: equippedHelmet = item; break; case EquipmentSlot.Armor: equippedArmor = item; break; case EquipmentSlot.Pants: equippedPants = item; break; case EquipmentSlot.Boots: equippedBoots = item; break; case EquipmentSlot.Accessory: equippedAccessory = item; break; } }
            else items.Add(item);
        }
        UpdatePanel();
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

}
