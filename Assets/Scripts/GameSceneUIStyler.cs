using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public static class GameSceneUIStyler
{
    public static string GetRarityColorHex(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Rare: return "003A8C";
            case ItemRarity.Epic: return "4B1478";
            case ItemRarity.Ancient: return "7A0000";
            case ItemRarity.Mythic: return "7A4A00";
            default: return "0B5D1E";
        }
    }

    public static string ColorizeItemName(EquipmentItem item)
    {
        if (item == null) return "";
        return ColorizeItemName(item.displayName, item.rarity);
    }

    public static string ColorizeItemName(ItemConfig item)
    {
        if (item == null) return "";
        return ColorizeItemName(item.itemName, item.rarity);
    }

    public static string ColorizeItemName(string itemName, ItemRarity rarity)
    {
        string safeName = string.IsNullOrWhiteSpace(itemName) ? "Unknown Item" : itemName.Trim();
        return $"<color=#{GetRarityColorHex(rarity)}>{safeName}</color>";
    }

    public static string GetUpgradeRarityColorHex(UpgradeRarity rarity)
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

    public static Color GetUpgradeRarityColor(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return new Color32(0x00, 0x3A, 0x8C, 0xFF);
            case UpgradeRarity.Epic: return new Color32(0x4B, 0x14, 0x78, 0xFF);
            case UpgradeRarity.Legend: return new Color32(0x7A, 0x4A, 0x00, 0xFF);
            case UpgradeRarity.Ancient: return new Color32(0x8A, 0x2A, 0x08, 0xFF);
            case UpgradeRarity.Mythic: return new Color32(0xA0, 0x00, 0x52, 0xFF);
            default: return new Color32(0x0B, 0x5D, 0x1E, 0xFF);
        }
    }

    [System.Serializable]
    public class MainMenuRefs { public GameObject panelObject; public Button playButton; public Button endlessButton; public Button settingsButton; public Button exitButton; public TextMeshProUGUI soundStatusText; }
    
    [System.Serializable]
    public class SaveLoadRefs { public GameObject panelObject; public Button backButton; public TextMeshProUGUI headerText; [Header("Slots")] public Button[] slotButtons; public TextMeshProUGUI[] slotTexts; public Button[] deleteButtons; }
    
    [System.Serializable]
    public class ClassSelectionRefs 
    { 
        public GameObject panelObject; 
        public Button backButton; 
        [Header("UI Groups")]
        public GameObject classListGroup;   
        public GameObject classDetailGroup; 
        [Header("Dynamic Class Buttons")] 
        public Button[] classButtons; 
        [Header("Class Preview & Confirm")]
        public TMP_InputField playerNameInput;
        public InputField legacyPlayerNameInput;
        public TextMeshProUGUI classDescriptionText; 
        public Button confirmButton;                 
        public Button cancelSelectionButton; 
    }

    [System.Serializable]
    public class GameHudBars { public Slider hpSlider; public TextMeshProUGUI hpLabel; public Slider expSlider; public TextMeshProUGUI expLabel; public Slider cadenceSlider; public TextMeshProUGUI cadenceLabel; }
    
    [System.Serializable]
    public class CombatOverlayRefs { 
        public TextMeshProUGUI cornerNoticeText; 
        public TextMeshProUGUI playerActionText; 
        public TextMeshProUGUI enemyActionText; 
    }

    [System.Serializable]
    public class BattleActionDrawerRefs
    {
        public RectTransform panelRect;
        public Button toggleButton;
        public bool startsOpen = false;
        [Header("Manual Positions")]
        public bool useManualPositions = false;
        public Vector2 openAnchoredPosition;
        public Vector2 closedAnchoredPosition;
        [Header("Auto Position Fallback")]
        [Tooltip("If 0, the drawer uses panel width as slide distance.")]
        [Min(0f)]
        public float slideDistance = 0f;
        [Min(0.01f)]
        public float slideDuration = 0.22f;
        public bool hideWhenClosed = true;
    }
    
    [System.Serializable]
    public class CombatPanelRefs 
    { 
        [Header("Battle Background")]
        public Image battleBackgroundImage;
        public Color battleBackgroundTint = new Color32(0x55, 0x52, 0x52, 0xFF);
        public Sprite baseBackgroundSprite;
        [Header("Area Backgrounds")]
        public Sprite[] areaBackgroundSprites;
        [Header("Legacy Area Backgrounds")]
        public Sprite area1BackgroundSprite;
        public Sprite area2BackgroundSprite;
        public Sprite area3BackgroundSprite;
        public Sprite area4BackgroundSprite;
        public Sprite area5BackgroundSprite;
        public Sprite area6BackgroundSprite;
        public Sprite area7BackgroundSprite;

        public GameObject enemyParentPanel; 
        public TextMeshProUGUI playerNameText; 
        public TextMeshProUGUI playerLevelText; 
        public TextMeshProUGUI playerAttackText; 
        public Image playerImage; 
        [Tooltip("When enabled, the class sprite keeps its original ratio inside Player Image. Disable to force the sprite to fill the RectTransform size you set in the Inspector.")]
        public bool playerImagePreserveAspect = true;
        public GameHudBars playerBars; 
        public GameObject playerDeadOverlay; 
        public TextMeshProUGUI playerDeadTimerText; 
        
        [Header("Player Actions")]
        public Image playerSlashEffect;
        public GameObject playerCritLayout;

        [Header("Player Status Grid")]
        public Transform playerStatusGrid;
        public GameObject statusEffectPrefab;

        [Header("Quick Consumable")]
        public Button quickUseButton;
        public Image quickUseImage;
        public TextMeshProUGUI quickUseQuantityText;
        public TextMeshProUGUI quickUseCooldownText;

        [Header("Battle Action Drawers")]
        public BattleActionDrawerRefs leftActionDrawer;
        public BattleActionDrawerRefs rightActionDrawer;

        [Header("Quick Time Event")]
        public GameObject quickTimeGroup;
        public Button quickTimeTapButton;
        public Image quickTimeTrackImage;
        public Image quickTimeGoodZoneImage;
        public Image quickTimePerfectZoneImage;
        public Image quickTimeCursorImage;
        public TextMeshProUGUI quickTimePromptText;
        public TextMeshProUGUI quickTimeResultText;

        [Header("Enemy Data")]
        public TextMeshProUGUI enemyNameText; 
        public TextMeshProUGUI enemyLevelText; 
        public TextMeshProUGUI enemyAttackText; 
        public Image enemyImage; 
        public GameHudBars enemyBars; 
        public GameObject enemyDeadOverlay; 
        public TextMeshProUGUI enemyDeadTimerText; 
        public TextMeshProUGUI areaInfoText; 

        [Header("Enemy Actions")]
        public Image enemySlashEffect;
        public GameObject enemyCritLayout;

        [Header("Enemy Status Grid")]
        public Transform enemyStatusGrid;       
    }
    
    [System.Serializable]
    public class EquipmentPanelRefs { 
        public GameObject panelObject; 
        public Button openButton; 
        public Button closeButton; 
        public Button weaponButton; public Image weaponImage; 
        public Button helmetButton; public Image helmetImage; 
        public Button armorButton; public Image armorImage; 
        public Button pantsButton; public Image pantsImage; 
        public Button bootsButton; public Image bootsImage; 
        public Button accessoryButton; public Image accessoryImage; 
        public Transform itemsGridParent;
        [Header("Inventory Detail")]
        public GameObject detailGroup;
        public GameObject selectionActionGroup; 
        public TextMeshProUGUI selectedItemName; public TextMeshProUGUI selectedItemStats; 
        public Button useOrEquipButton; public Button sellItemButton;
        public Button sellTenButton; public Button sellAllButton;
        public TextMeshProUGUI walletText; 

        // --- MỚI: Nơi chứa Khuôn đúc Vật phẩm (Prefab) ---
        [Header("Inventory Customization")]
        public GameObject itemSlotPrefab;
    }
    
    [System.Serializable]
    public class ShopPanelRefs { 
        public GameObject panelObject; 
        public Button openButton; 
        public Button closeButton; 
        public Button refreshButton; 
        public TextMeshProUGUI refreshCostText; 
        public TextMeshProUGUI timerText; 
        public Transform itemsGridParent; // Đã đổi: Dùng Grid thay vì mảng nút bấm cố định
        public GameObject selectionActionGroup; 
        public TextMeshProUGUI selectedItemName; 
        public TextMeshProUGUI selectedItemStats; 
        public Button buyButton; 
        public TextMeshProUGUI walletText; 

        // --- MỚI: Tùy biến Prefab và Thông báo cục bộ ---
        [Header("Shop Customization")]
        public GameObject shopSlotPrefab;
        public TextMeshProUGUI shopNoticeText;
    }

    [System.Serializable]
    public class SoulPanelRefs {
        public GameObject panelObject;
        public Button openButton;
        public Button closeButton;
        public Transform soulsGridParent;
        public GameObject soulCardPrefab;
        [Header("Selection Detail")]
        public GameObject detailGroup;
        public TextMeshProUGUI collectionProgressText;
        public Image selectedSoulImage;
        public TextMeshProUGUI selectedSoulName;
        public TextMeshProUGUI selectedSoulStats;
        public Button socketButton;
        public Button unsocketButton;
        public TextMeshProUGUI soulNoticeText;
    }

    [System.Serializable]
    public class SkillSlotRefs {
        public Button button;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descriptionText;
        public GameObject emptyObject;
        public GameObject lockedObject;
    }

    [System.Serializable]
    public class SkillCollectionEntryRefs {
        public GameObject rootObject;
        public Button selectButton;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descriptionText;
        public GameObject lockedOverlayObject;
        public GameObject lockedIconObject;
    }

    [System.Serializable]
    public class GachaResultPopupRefs {
        public GameObject panelObject;
        public Image skillIconImage;
        public TextMeshProUGUI skillNameText;
        public TextMeshProUGUI skillDescriptionText;
        [FormerlySerializedAs("equipButton")]
        public Button keepButton;
        public Button discardButton;
    }

    [System.Serializable]
    public class SkillPanelRefs {
        public GameObject panelObject;
        [Tooltip("Optional external HUD button for opening this panel. It does not need to be inside the panel.")]
        public Button openButton;
        public Button closeButton;
        public Button classSkillButton;
        public Button gachaSkillButton;
        public Button soulSkillButton;
        public Image classSkillImage;
        public Image gachaSkillImage;
        public Image soulSkillImage;
        public TextMeshProUGUI classSkillEmptyText;
        public TextMeshProUGUI gachaSkillEmptyText;
        public TextMeshProUGUI soulSkillEmptyText;
        [FormerlySerializedAs("skillNameText")]
        public TextMeshProUGUI selectedSkillNameText;
        [FormerlySerializedAs("skillDescriptionText")]
        public TextMeshProUGUI selectedSkillDescriptionText;
    }

    [System.Serializable]
    public class GachaShopPanelRefs {
        public GameObject panelObject;
        public Button openButton;
        public Button closeButton;
        public Button gachaButton;
        [FormerlySerializedAs("walletText")]
        public TextMeshProUGUI priceText;
        public TextMeshProUGUI walletText;
        public TextMeshProUGUI noticeText;
        public Image bannerImage;
        [Header("Gacha Result")]
        public GachaResultPopupRefs resultPopup;
        [Min(0f)]
        public float bannerIdleSeconds = 1.25f;
        [Min(0.1f)]
        public float rollSpinSeconds = 2f;
        [Min(0.01f)]
        public float rollSpinStartInterval = 0.04f;
        [Min(0.05f)]
        public float rollSpinEndInterval = 0.32f;
    }
    
    [System.Serializable]
    public class SkillTreePanelRefs { 
        public GameObject panelObject; 
        public Button openButton; 
        public Button closeButton; 
        public Button resetButton; 
        public Transform gridParent; 
        public TextMeshProUGUI infoText; 
        [Header("Skill Node Detail Panel")]
        public GameObject detailGroup;              
        public TextMeshProUGUI selectedNodeNameText;
        public TextMeshProUGUI selectedNodeDescText;
        public Button upgradeButton;   
        [Header("Node Customization")]
        public GameObject nodePrefab;
        [Header("Local Notifications")]
        public TextMeshProUGUI skillTreeNoticeText; 
    }

    [System.Serializable]
    public class AreaPreviewRefs { 
        public GameObject panelObject; 
        public TextMeshProUGUI areaNameText; 
        public TextMeshProUGUI enemiesListText; 
        public Transform lootGridParent; 
        public Button travelButton; 
        public Button closeButton; 
    }

    [System.Serializable]
    public class EndlessNodeRefs
    {
        public Button button;
        public Image iconImage;
    }

    [System.Serializable]
    public class EndlessNodeGroupRefs
    {
        public GameObject groupObject;
        [Tooltip("Assign exactly 3 fixed notes for this choice group.")]
        public EndlessNodeRefs[] noteRefs = new EndlessNodeRefs[3];
    }

    [System.Serializable]
    public class EndlessBuildRefs
    {
        public TextMeshProUGUI classText;
        public Image classImage;
        public TextMeshProUGUI skillsText;
        public TextMeshProUGUI soulText;
        public Image soulImage;
        public TextMeshProUGUI equipmentText;
        public TextMeshProUGUI buffsText;
        public TextMeshProUGUI itemsText;
    }

    [System.Serializable]
    public class EndlessShopSlotRefs
    {
        public GameObject rootObject;
        public Button buyButton;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI detailText;
        public TextMeshProUGUI priceText;
        public GameObject soldObject;
    }

    [System.Serializable]
    public class EndlessShopRefs
    {
        public GameObject panelObject;
        public Button closeButton;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI walletText;
        public TextMeshProUGUI noticeText;
        public EndlessShopSlotRefs[] slots;
    }

    [System.Serializable]
    public class EndlessDungeonPanelRefs
    {
        public GameObject panelObject;
        public Button exitButton;
        public TextMeshProUGUI floorText;
        public TextMeshProUGUI goldText;
        public TextMeshProUGUI noticeText;

        [Header("Left Slide Panel")]
        public BattleActionDrawerRefs functionDrawer;
        public Button infoButton;
        public Button abandonButton;

        [Header("Map")]
        [Tooltip("Fixed start note. It is display-only and is never clicked.")]
        public EndlessNodeRefs startNodeRef = new EndlessNodeRefs();
        [Tooltip("Fixed boss note. It appears after the last 3-note group.")]
        public EndlessNodeRefs bossNodeRef = new EndlessNodeRefs();
        [Tooltip("Each element is one session/choice group. Assign 3 note refs per group.")]
        public EndlessNodeGroupRefs[] nodeGroups;
        public Sprite combatIcon;
        public Sprite eliteIcon;
        public Sprite bossIcon;
        public Sprite shopIcon;
        public Sprite buffIcon;
        public Sprite skillIcon;
        public Sprite soulIcon;
        public Sprite healIcon;
        public Sprite treasureIcon;
        public Sprite startIcon;

        [Header("Copied Battle Panel")]
        public GameObject battlePanelObject;
        public CombatPanelRefs combatRefs;
        public CombatOverlayRefs overlayRefs;

        [Header("Build And Shop")]
        public EndlessBuildRefs buildRefs;
        public EndlessShopRefs shopRefs;
    }

    public static void SetAreaButtonStates(Button[] buttons, int activeIndex)
    {
        if (buttons == null) return;
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null) continue;

            ButtonChildGraphicState.Ensure(button);
            button.interactable = true;
            ResetButtonToNormalVisual(button);
        }
    }

    public static void ResetButtonToNormalVisual(Button button)
    {
        if (button == null) return;

        Color normalColor = button.colors.normalColor;
        if (button.targetGraphic != null)
        {
            button.targetGraphic.CrossFadeColor(normalColor, 0f, true, true);
            button.targetGraphic.color = normalColor;
        }

        ButtonChildGraphicState childGraphicState = ButtonChildGraphicState.Ensure(button);
        if (childGraphicState != null)
        {
            childGraphicState.RestoreEnabledVisualsNow(normalColor);
        }
    }
    
    // --- ĐÃ SỬA: Đổi màu trống thành Trong Suốt (Color.clear) ---
    public static void SetItemIcon(Image img, Sprite sprite) { 
        if (img == null) return; 
        if (sprite != null) { img.sprite = sprite; img.color = Color.white; } 
        else { img.sprite = null; img.color = Color.clear; } 
    }

    public static void UpdateBattleBackground(CombatPanelRefs refs, int areaIndex)
    {
        if (refs == null || refs.battleBackgroundImage == null) return;

        Sprite backgroundSprite = GetBattleBackgroundSprite(refs, areaIndex);
        refs.battleBackgroundImage.sprite = backgroundSprite;
        refs.battleBackgroundImage.color = backgroundSprite != null ? refs.battleBackgroundTint : Color.clear;
    }

    public static void SyncBattleBackgroundSlots(CombatPanelRefs refs, int combatAreaCount)
    {
        if (refs == null || combatAreaCount <= 0) return;

        if (refs.areaBackgroundSprites != null && refs.areaBackgroundSprites.Length == combatAreaCount) return;

        Sprite[] current = refs.areaBackgroundSprites;
        Sprite[] resized = new Sprite[combatAreaCount];
        int copyCount = current != null ? Mathf.Min(current.Length, resized.Length) : 0;

        for (int i = 0; i < copyCount; i++)
        {
            resized[i] = current[i];
        }

        for (int i = 0; i < resized.Length; i++)
        {
            if (resized[i] == null)
            {
                resized[i] = GetLegacyBattleBackgroundSprite(refs, i + 1);
            }
        }

        refs.areaBackgroundSprites = resized;
    }

    private static Sprite GetBattleBackgroundSprite(CombatPanelRefs refs, int areaIndex)
    {
        if (refs == null) return null;
        if (areaIndex <= 0) return refs.baseBackgroundSprite;

        int backgroundIndex = areaIndex - 1;
        if (refs.areaBackgroundSprites != null && backgroundIndex >= 0 && backgroundIndex < refs.areaBackgroundSprites.Length)
        {
            Sprite areaBackground = refs.areaBackgroundSprites[backgroundIndex];
            if (areaBackground != null) return areaBackground;
        }

        Sprite legacyBackground = GetLegacyBattleBackgroundSprite(refs, areaIndex);
        return legacyBackground != null ? legacyBackground : refs.baseBackgroundSprite;
    }

    private static Sprite GetLegacyBattleBackgroundSprite(CombatPanelRefs refs, int areaIndex)
    {
        if (refs == null) return null;

        int legacyIndex = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(1, areaIndex) / 2f), 1, 7);

        switch (legacyIndex)
        {
            case 1: return refs.area1BackgroundSprite;
            case 2: return refs.area2BackgroundSprite;
            case 3: return refs.area3BackgroundSprite;
            case 4: return refs.area4BackgroundSprite;
            case 5: return refs.area5BackgroundSprite;
            case 6: return refs.area6BackgroundSprite;
            case 7: return refs.area7BackgroundSprite;
            default: return null;
        }
    }

    public static void UpdateCombatPanel(CombatPanelRefs refs, string pName, int pLevel, float pHp, float pMaxHp, float pAtk, int pExp, int pExpToNext, float pCadence, string eName, int eLevel, float eHp, float eMaxHp, float eAtk, float eCadence, bool hasEnemy, string areaInfo)
    {
        if (refs == null) return;
        if (refs.playerNameText != null) refs.playerNameText.text = pName; 
        if (refs.playerLevelText != null) refs.playerLevelText.text = $"LV{pLevel}"; 
        if (refs.playerAttackText != null) refs.playerAttackText.text = $"ATK: {GameTextFormatter.FormatWholeNonZero(pAtk)}";
        UpdatePlayerHudBars(refs.playerBars, pHp, pMaxHp, pExp, pExpToNext, pCadence);
        
        if (refs.enemyNameText != null) refs.enemyNameText.text = hasEnemy ? eName : "---"; 
        if (refs.enemyLevelText != null) refs.enemyLevelText.text = hasEnemy ? $"LV{eLevel}" : ""; 
        if (refs.enemyAttackText != null) refs.enemyAttackText.text = hasEnemy ? $"ATK: {GameTextFormatter.FormatWholeNonZero(eAtk)}" : "ATK: --";
        UpdateEnemyHudBars(refs.enemyBars, eHp, eMaxHp, eCadence, hasEnemy);
        if (refs.areaInfoText != null) refs.areaInfoText.text = areaInfo;
    }

    public static void UpdatePlayerHudBars(GameHudBars bars, float hp, float maxHp, int exp, int expToNext, float cadence) { if (bars == null) return; if (bars.hpSlider != null) { bars.hpSlider.maxValue = Mathf.Max(0.1f, maxHp); bars.hpSlider.value = Mathf.Clamp(hp, 0f, maxHp); } if (bars.hpLabel != null) bars.hpLabel.text = $"{GameTextFormatter.FormatWholeNonZero(hp)}/{GameTextFormatter.FormatWholeNonZero(maxHp)}"; if (bars.expSlider != null) { bars.expSlider.maxValue = Mathf.Max(1, expToNext); bars.expSlider.value = Mathf.Clamp(exp, 0, expToNext); } if (bars.expLabel != null) bars.expLabel.text = $"{exp}/{expToNext}"; if (bars.cadenceSlider != null) bars.cadenceSlider.value = Mathf.Clamp01(cadence); }
    public static void UpdateEnemyHudBars(GameHudBars bars, float hp, float maxHp, float cadence, bool hasEnemy) { if (bars == null) return; if (bars.hpSlider != null) { bars.hpSlider.maxValue = Mathf.Max(0.1f, maxHp); bars.hpSlider.value = hasEnemy ? Mathf.Clamp(hp, 0f, maxHp) : 0f; } if (bars.hpLabel != null) bars.hpLabel.text = hasEnemy ? $"{GameTextFormatter.FormatWholeNonZero(hp)}/{GameTextFormatter.FormatWholeNonZero(maxHp)}" : "--/--"; if (bars.cadenceSlider != null) bars.cadenceSlider.value = hasEnemy ? Mathf.Clamp01(cadence) : 0f; }
}
