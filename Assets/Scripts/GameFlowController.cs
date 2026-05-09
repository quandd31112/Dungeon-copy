using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GameFlowController : MonoBehaviour
{
    private enum ClassSelectionFlow
    {
        Story,
        Endless
    }

    private enum SavePanelFlow
    {
        Story,
        Endless
    }

    private struct AreaLootPreviewEntry
    {
        public ItemConfig item;
        public float bestChance;
    }

    private struct StoryPanelRequest
    {
        public string storyId;
        public StoryPanelContent content;
    }

    private struct PlayerStatSnapshot
    {
        public bool isValid;
        public float maxHp;
        public float attack;
        public float armor;
        public float armorPen;
        public float speed;
        public float crit;
        public float critDamage;
        public float doubleAttack;
        public float dodge;
        public float accuracy;
        public float effectResistance;
    }

    [Header("Audio - Background Music (BGM)")]
    public AudioSource bgmSource;       
    public AudioClip baseBGM, combatBGM;      
    private static AudioSource persistentBgmSource;

    [Header("Audio - SFX Sources")]
    public AudioSource uiSfxSource, playerSfxSource, enemySfxSource;  

    [Header("Audio - SFX Assets")]
    public AudioClip clickSound, playerAttackSound, playerCritSound, playerDeathSound, enemyAttackSound, enemyCritSound, enemyDeathSound, missSound;         

    [Header("Manual Data Config")]
    public GameAreaDefinition[] areaDefinitions;
    public FixedShopDefinition[] fixedMapShops;

    [Header("Class Data Pool")]
    public CharacterClassConfig[] availableClasses; 
    [Header("Skill System")]
    public CombatSkillCatalog gachaSkillCatalog;

    [Header("Skill Cinematic")]
    public Color skillCinematicDimColor = new Color(0f, 0f, 0f, 0.68f);
    [Range(0f, 0.12f)]
    public float skillCinematicActorPulse = 0.045f;
    [Range(0f, 1f)]
    public float skillCinematicOutlineAlpha = 0.42f;

    private const string BuildStamp = "2026-04-23-1650_BUILTIN_CLASS_FALLBACK";
    private const string ClassResourcesPath = "CharacterClasses";
    private const string ItemResourcesPath = "Item";
    private const string DefaultPlayerName = "Player";
    private const string StoryPlayerNameToken = "$PLAYER_NAME";
    private const int MaxPlayerNameLength = 16;
    private static readonly string[] ItemResourceSearchPaths = { "Item", "Item/Consumables", "Item/Materials", "Item/Materials/EnemyDrops", "Item/Equipment" };
    private static readonly string[] PreferredClassOrder = { "RANGER", "TANKER", "WARRIOR", "ASSASIN", "ASSASSIN" };
    private bool attemptedClassResourceFallback = false;
    private Sprite[] classIconFallbacks;
    private string lastPlayerIconLogKey = string.Empty;

    [Header("Item Database (For Saving/Loading)")]
    public ItemConfig[] allItemsDatabase;

    [Header("Effect Icons Sprite Library")]
    public Sprite iconBuffAtk, iconBuffSpd, iconBuffHp, iconBurn, iconPoison, iconBleed, iconStun, iconBlind, iconHeal, iconLowHpDmg;

    [Header("Pre-Game Layout Refs")]
    public GameSceneUIStyler.MainMenuRefs mainMenuRefs;
    public GameSceneUIStyler.SaveLoadRefs saveLoadRefs;
    public GameSceneUIStyler.SaveLoadRefs endlessSaveLoadRefs;
    public GameSceneUIStyler.ClassSelectionRefs classSelectionRefs;

    [Header("Panels")]
    public GameObject panelCombat, panelPopup;

    [Header("Story Panel")]
    [Tooltip("One reusable panel for all story moments.")]
    public GameObject storyPanelObject;
    public TextMeshProUGUI storyTitleText;
    public TextMeshProUGUI storyBodyText;
    public Image storyBackgroundImage;
    public Sprite defaultStoryBackground;
    public Button storyCloseButton;

    [Header("Story Data")]
    [Tooltip("Shown once when a new game starts after class selection.")]
    public StoryPanelContent gameStartStory;
    [HideInInspector, Tooltip("Deprecated. Story is now only shown at game start.")]
    public StoryPanelContent[] firstMapPointStories;
    [HideInInspector, Tooltip("Deprecated. Story is now only shown at game start.")]
    public StoryPanelContent[] firstAreaStories;
    [HideInInspector, Tooltip("Deprecated. Story is now only shown at game start.")]
    public StoryPanelContent[] firstBossDefeatStories;

    [Header("Info Panel (Stats)")]
    public GameObject infoPanelObject;        
    public Button openInfoButton, closeInfoButton;            
    public TextMeshProUGUI infoLevelExpText, infoCurrencyText, infoHpText, infoAtkText, infoArmorText, infoArmorPenText, infoSpeedText, infoCritText, infoCritDmgText, infoDoubleText, infoDodgeText, infoAccText, infoEffectResistText;

    [Header("Glossary / Codex")]
    public GameObject glossaryPanelObject;
    public Button openGlossaryButton, closeGlossaryButton;
    public TextMeshProUGUI glossaryTitleText, glossaryBodyText;

    [Header("Hover Tooltip")]
    [Tooltip("Optional prefab for hover tooltip UI. Best setup: root panel with TextMeshProUGUI children named Title and Body.")]
    public GameObject hoverTooltipPrefab;

    [Header("Manual Navigation / Achievements")]
    [Tooltip("Optional button you create in the scene. When clicked, it saves the current run and returns to the main menu.")]
    public Button returnToMainMenuButton;
    [Tooltip("Assign this from the main menu only. It opens the manually-created achievements panel.")]
    public Button openAchievementsButton;
    public GameObject achievementsPanelObject;
    public Button closeAchievementsButton;
    public Transform achievementsListParent;
    [Tooltip("Optional ScrollRect for the achievements list. If empty, the script looks for a parent ScrollRect of Achievements List Parent.")]
    public ScrollRect achievementsScrollRect;
    [Tooltip("Prefab/template for one achievement row/card. Child TMP names like Title, Description, and Progress are auto-filled.")]
    public GameObject achievementEntryPrefab;
    public Sprite achievementDefaultIcon;
    public AchievementDefinition[] achievementDefinitions;

    [Header("Arena UI")]
    public RectTransform arenaPanelRect;
    [FormerlySerializedAs("mapContentRect")]
    [Tooltip("Moving map group only: put the map image and area/shop points under this RectTransform. Keep ReviewPanel, Back/Close, and BaseButton outside it.")]
    public RectTransform mapMovingContentRect;
    [Tooltip("Optional visible/input area for the map. If empty, Arena Panel is used as the pan/zoom input and clamp area.")]
    public RectTransform mapViewportRect;
    public Button arenaToggleButton;
    public Button arenaCloseButton;
    public float arenaOpenY = 150f, arenaClosedY = -500f, slideDuration = 0.25f;  
    [Tooltip("Smallest visible size for the moving map group. Default keeps the map full screen at minimum zoom.")]
    public Vector2 mapMinimumVisibleSize = new Vector2(1920f, 1080f);
    public float mapMinZoom = 1f, mapMaxZoom = 2.8f, mapWheelZoomSpeed = 0.12f, mapPinchZoomSpeed = 0.006f;
    [Tooltip("Optional lock sprite displayed over locked arena buttons. If empty, a simple runtime lock icon is generated.")]
    public Sprite arenaLockedIconSprite;
    public Color lockedArenaOverlayColor = new Color(0f, 0f, 0f, 0.48f);
    public Color lockedArenaIconColor = Color.white;
    public Vector2 lockedArenaIconSize = new Vector2(44f, 44f);

    [Header("Popup Selection")]
    public TextMeshProUGUI popupTitleText, popupBodyText;
    public Button choiceButton1, choiceButton2, choiceButton3;
    public TextMeshProUGUI choiceText1, choiceText2, choiceText3;

    [Header("Hub Buttons")]
    public Button hubKhoButton, hubShopButton, hubSkillTreeButton, hubBaseButton;
    public Button[] areaButtons; 
    public Button[] mapShopButtons;

    [Header("Combat Layout Refs")]
    public GameSceneUIStyler.CombatPanelRefs combatPanelRefs;
    public GameSceneUIStyler.CombatOverlayRefs combatOverlayRefs;
    public GameSceneUIStyler.EquipmentPanelRefs equipmentPanelRefs;
    public GameSceneUIStyler.ShopPanelRefs shopPanelRefs;
    public GameSceneUIStyler.SoulPanelRefs soulPanelRefs;
    public GameSceneUIStyler.SkillPanelRefs skillPanelRefs;
    public GameSceneUIStyler.GachaShopPanelRefs gachaShopPanelRefs = new GameSceneUIStyler.GachaShopPanelRefs();
    public GameSceneUIStyler.SkillTreePanelRefs skillTreeRefs; 
    public GameSceneUIStyler.AreaPreviewRefs areaPreviewRefs;
    public GameSceneUIStyler.EndlessDungeonPanelRefs endlessDungeonRefs;

    [Header("Endless Dungeon Data")]
    [Tooltip("When enabled, Endless uses balanced assets in Resources/Endless before falling back to Inspector pools.")]
    public bool preferEndlessResourceEnemyPool = true;
    public EnemyConfig[] endlessEnemyPool;
    public EnemyConfig[] endlessBossPool;
    public EndlessBuffDefinition[] endlessBuffPool;

    [Header("Tutorial System")]
    public TextMeshProUGUI tutorialText; 
    public RectTransform tutorialArrow;
    private int tutorialStep = 0;
    private Coroutine arrowBobCoroutine;

    [Header("Config")]
    [Min(0)]
    public int startingGold = 0;
    public int skillTreeWidth = 5, skillTreeHeight = 5;
    public float combatActionDelay = 0.75f;

    private float respawnCooldown = 0f;
    private int currentSaveSlot = -1;
    private int pendingEndlessSlot = -1;
    private ClassSelectionFlow classSelectionFlow = ClassSelectionFlow.Story;
    private SavePanelFlow savePanelFlow = SavePanelFlow.Story;
    private int pendingClassIndex = -1; 
    private GameAreaDefinition pendingAreaDef; 
    private int pendingAreaIndex = -1;
    private bool isAudioMuted = false;
    private Coroutine combatCoroutine;
    private readonly List<UpgradeOption> upgrades = new();
    private readonly List<ChoicePanelOption> pendingChoicePanelOptions = new();
    private Action<int> pendingChoicePanelPickHandler;
    private GameFlowView gameFlowView;
    private MainPanel mainPanel;
    private Combat combat;
    private string currentPlayerName = DefaultPlayerName;
    private SkilltreePanel skilltreePanel;
    private InvenstoryPanel invenstoryPanel;
    private ShopPanel shopPanel;
    private SoulPanel soulPanel;
    private SkillGachaPanel skillGachaPanel;
    private EndlessDungeonController endlessDungeon;
    private BattleActionDrawerController leftBattleActionDrawer;
    private BattleActionDrawerController rightBattleActionDrawer;
    private PlayerStatSnapshot pendingEquipmentStatSnapshot;
    
    private Dictionary<Image, Coroutine> activeShakeCoroutines = new Dictionary<Image, Coroutine>();
    private Dictionary<Image, Vector2> originalImagePositions = new Dictionary<Image, Vector2>();
    private Dictionary<Image, Vector3> originalImageScales = new Dictionary<Image, Vector3>(); 
    private Dictionary<Image, Color> originalImageColors = new Dictionary<Image, Color>(); 
    private Dictionary<RectTransform, Vector2> originalPanelPositions = new Dictionary<RectTransform, Vector2>();
    private readonly Dictionary<GameObject, Coroutine> activeTemporaryObjectCoroutines = new Dictionary<GameObject, Coroutine>();
    private bool quickTimeInputQueued = false;
    private bool isQuickTimeActive = false;
    private string lastPlayerStatusKey = string.Empty;
    private string lastEnemyStatusKey = string.Empty;
    private bool warnedMissingPlayerStatusGrid = false;
    private bool warnedMissingEnemyStatusGrid = false;
    private readonly Dictionary<GameObject, bool> skillCinematicRestoreStates = new Dictionary<GameObject, bool>();
    private GameObject skillCinematicLayerObject;
    private CanvasGroup skillCinematicLayerCanvasGroup;
    private Image skillCinematicDimImage;
    private Image skillCinematicPlayerClone;
    private Image skillCinematicEnemyClone;
    private TextMeshProUGUI skillCinematicNameText;
    
    private bool isArenaOpen = false;
    private GameObject inferredEnemyPanelObject;
    private ScrollRect areaLootScrollRect;
    private ScrollRect areaEnemyListScrollRect;
    private MapPanZoomController mapPanZoomController;
    private Coroutine areaPreviewLayoutRefreshCoroutine;
    private bool isRecoveringAtBase = false;
    private bool tutorialCompletedForCurrentSlot = false;
    private const string ArenaLockOverlayName = "ArenaLockOverlay";
    private const string ArenaLockIconName = "ArenaLockIcon";
    private Sprite generatedArenaLockSprite;
    private HoverTooltipSystem hoverTooltipSystem;
    private ManualAchievementsPanel manualAchievementsPanel;
    private readonly HashSet<string> knownUnlockedAchievementIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<AchievementViewData> pendingAchievementToasts = new Queue<AchievementViewData>();
    private readonly HashSet<string> viewedStoryPanelIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<StoryPanelRequest> pendingStoryPanelRequests = new Queue<StoryPanelRequest>();
    private bool achievementUnlockPopupsSuppressed = false;
    private float achievementCheckTimer = 0f;
    private GameObject achievementToastObject;
    private CanvasGroup achievementToastCanvasGroup;
    private Image achievementToastIconImage;
    private TextMeshProUGUI achievementToastTitleText;
    private TextMeshProUGUI achievementToastBodyText;
    private Coroutine achievementToastCoroutine;
    private int achievementPerfectStrikes;
    private int achievementSkillTreePointsEarned;
    private int achievementPlayerDeaths;
    private int achievementShopPurchases;
    private int achievementRareItemsReceived;
    private int achievementEpicItemsReceived;
    private int achievementAncientItemsReceived;
    private int achievementMythicItemsReceived;

    private void OnValidate()
    {
        SyncBattleBackgroundSlotsToAreas();
        SyncStoryPanelSlotsToAreas();
        if (!Application.isPlaying) AutoBindEndlessMapRefsByName(false);
    }

    private void SyncBattleBackgroundSlotsToAreas()
    {
        GameSceneUIStyler.SyncBattleBackgroundSlots(combatPanelRefs, GetEffectiveCombatAreaSlotCount());
    }

    private int GetEffectiveCombatAreaSlotCount()
    {
        if (areaDefinitions == null || areaDefinitions.Length == 0) return 0;

        bool hasBaseArea = areaDefinitions[0] != null && areaDefinitions[0].area == GameArea.Base;
        int combatAreaCount = Mathf.Max(0, areaDefinitions.Length - (hasBaseArea ? 1 : 0));

        if (hasBaseArea && areaDefinitions.Length == 8)
        {
            return combatAreaCount * 2;
        }

        return combatAreaCount;
    }

    private void LogFlow(string message)
    {
        Debug.Log($"[GameFlow] {message}");
    }

    private void SafeUI(Action action)
    {
        try {
            if (action != null) action();
        } catch (Exception e) {
            Debug.LogWarning($"[SafeUI] Ignored one UI error. A reference may be missing in the Inspector: {e.Message}");
        }
    }

    private void SetSafeActive(GameObject go, bool state) { if (go != null) go.SetActive(state); }

    private void ShowLoosePanel(GameObject panel)
    {
        if (panel == null) return;
        SmoothPanelMotion motion = panel.GetComponent<SmoothPanelMotion>() ?? panel.AddComponent<SmoothPanelMotion>();
        motion.Show();
    }

    private void HideLoosePanel(GameObject panel)
    {
        if (panel == null) return;
        SmoothPanelMotion motion = panel.GetComponent<SmoothPanelMotion>() ?? panel.AddComponent<SmoothPanelMotion>();
        motion.Hide();
    }

    private bool IsPanelRequestedVisible(GameObject panel)
    {
        if (panel == null) return false;

        SmoothPanelMotion motion = panel.GetComponent<SmoothPanelMotion>();
        if (motion != null) return motion.WantsToBeVisible;

        return panel.activeInHierarchy;
    }

    private void RefreshContextBGM()
    {
        PlayBGM(baseBGM);
    }

    private void EnsurePersistentBGMSource()
    {
        if (persistentBgmSource != null)
        {
            if (bgmSource != null && bgmSource != persistentBgmSource)
            {
                Destroy(bgmSource.gameObject);
            }

            bgmSource = persistentBgmSource;
            return;
        }

        if (bgmSource == null) return;

        persistentBgmSource = bgmSource;
        DontDestroyOnLoad(bgmSource.gameObject);
    }

    private void SyncStoryPanelSlotsToAreas()
    {
        gameStartStory ??= new StoryPanelContent();
    }

    private int GetMapPointStorySlotCount()
    {
        if (areaButtons != null && areaButtons.Length > 0) return areaButtons.Length;
        return Mathf.Max(0, GetAreaStorySlotCount() - 1);
    }

    private int GetAreaStorySlotCount()
    {
        return areaDefinitions != null ? areaDefinitions.Length : 0;
    }

    private void ResizeStoryContentArray(ref StoryPanelContent[] stories, int targetLength)
    {
        targetLength = Mathf.Max(0, targetLength);
        if (stories == null)
        {
            stories = new StoryPanelContent[targetLength];
            EnsureStoryContentEntries(stories);
            return;
        }

        if (stories.Length != targetLength)
        {
            Array.Resize(ref stories, targetLength);
        }

        EnsureStoryContentEntries(stories);
    }

    private void EnsureStoryContentEntries(StoryPanelContent[] stories)
    {
        if (stories == null) return;
        for (int i = 0; i < stories.Length; i++)
        {
            stories[i] ??= new StoryPanelContent();
        }
    }

    private bool AnyStoryPanelVisible()
    {
        return IsStoryPanelVisible();
    }

    private bool IsStoryPanelVisible()
    {
        if (storyPanelObject == null || !storyPanelObject.activeInHierarchy) return false;
        SmoothPanelMotion motion = storyPanelObject.GetComponent<SmoothPanelMotion>();
        return motion == null || motion.WantsToBeVisible;
    }

    private void HideStoryPanelsImmediate()
    {
        HideStoryPanelImmediate();
    }

    private void HideStoryPanelImmediate()
    {
        if (storyPanelObject == null) return;
        CanvasGroup canvasGroup = storyPanelObject.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        storyPanelObject.SetActive(false);
    }

    public void CloseAllStoryPanels()
    {
        HideStoryPanel();
        RefreshContextBGM();
    }

    public void CloseStoryPanel()
    {
        HideStoryPanel();
        RefreshContextBGM();
    }

    public void CloseStoryPanel(GameObject panel)
    {
        CloseStoryPanel();
    }

    private void HideStoryPanel()
    {
        if (storyPanelObject == null) return;
        HideLoosePanel(storyPanelObject);
    }

    private void ResetStoryProgressData()
    {
        viewedStoryPanelIds.Clear();
        pendingStoryPanelRequests.Clear();
    }

    private void LoadStoryProgressData(SaveManager.SaveData data)
    {
        ResetStoryProgressData();
        if (data == null || data.viewedStoryPanelIds == null) return;

        for (int i = 0; i < data.viewedStoryPanelIds.Count; i++)
        {
            string storyId = data.viewedStoryPanelIds[i];
            if (!string.IsNullOrWhiteSpace(storyId)) viewedStoryPanelIds.Add(storyId.Trim());
        }
    }

    private void WriteStoryProgressToSave(SaveManager.SaveData data)
    {
        if (data == null) return;
        data.viewedStoryPanelIds = new List<string>(viewedStoryPanelIds);
    }

    private bool TryShowStoryPanelOnce(string storyId, StoryPanelContent content, bool persistImmediately = true)
    {
        if (storyPanelObject == null || !HasStoryContent(content) || string.IsNullOrWhiteSpace(storyId)) return false;

        string normalizedId = storyId.Trim();
        if (!viewedStoryPanelIds.Add(normalizedId)) return false;

        ApplyStoryPanelContent(content);
        ShowLoosePanel(storyPanelObject);
        storyPanelObject.transform.SetAsLastSibling();
        RefreshContextBGM();

        if (persistImmediately)
        {
            PersistStoryProgressIfPossible();
        }

        return true;
    }

    private void EnqueueStoryPanelOnce(string storyId, StoryPanelContent content)
    {
        if (!HasStoryContent(content) || string.IsNullOrWhiteSpace(storyId)) return;
        if (viewedStoryPanelIds.Contains(storyId.Trim())) return;

        pendingStoryPanelRequests.Enqueue(new StoryPanelRequest
        {
            storyId = storyId.Trim(),
            content = content
        });
    }

    private void TryShowQueuedStoryPanels()
    {
        if (!CanShowQueuedStoryPanel()) return;

        while (pendingStoryPanelRequests.Count > 0)
        {
            StoryPanelRequest request = pendingStoryPanelRequests.Dequeue();
            if (TryShowStoryPanelOnce(request.storyId, request.content)) break;
        }
    }

    private bool CanShowQueuedStoryPanel()
    {
        if (pendingStoryPanelRequests.Count == 0) return false;
        if (AnyStoryPanelVisible()) return false;
        if (mainPanel != null && mainPanel.CurrentState != GameState.Combat) return false;
        if (IsPanelRequestedVisible(panelPopup)) return false;
        if (IsPanelRequestedVisible(infoPanelObject)) return false;
        if (IsPanelRequestedVisible(glossaryPanelObject)) return false;
        if (IsPanelRequestedVisible(skillTreeRefs != null ? skillTreeRefs.panelObject : null)) return false;
        if (IsPanelRequestedVisible(equipmentPanelRefs != null ? equipmentPanelRefs.panelObject : null)) return false;
        if (IsPanelRequestedVisible(shopPanelRefs != null ? shopPanelRefs.panelObject : null)) return false;
        if (IsPanelRequestedVisible(soulPanelRefs != null ? soulPanelRefs.panelObject : null)) return false;
        if (IsPanelRequestedVisible(skillPanelRefs != null ? skillPanelRefs.panelObject : null)) return false;
        if (IsPanelRequestedVisible(gachaShopPanelRefs != null ? gachaShopPanelRefs.panelObject : null)) return false;
        if (IsPanelRequestedVisible(areaPreviewRefs != null ? areaPreviewRefs.panelObject : null)) return false;
        if (isArenaOpen || IsPanelRequestedVisible(GetArenaPanelObject())) return false;
        return true;
    }

    private void PersistStoryProgressIfPossible()
    {
        if (currentSaveSlot < 0 || combat == null || combat.CurrentClass == null) return;
        SaveCurrentGame(combat.CurrentClass.className);
    }

    private void TryShowGameStartStory(bool persistImmediately)
    {
        TryShowStoryPanelOnce("game_start", gameStartStory, persistImmediately);
    }

    private void TryShowMapPointStory(int areaIndex)
    {
        // Only the opening story is used now.
    }

    private void TryShowAreaStory(int areaIndex, bool persistImmediately)
    {
        // Only the opening story is used now.
    }

    private void HandleFirstBossCleared(EnemyConfig boss)
    {
        // Only the opening story is used now.
    }

    private StoryPanelContent GetStoryContentByIndex(StoryPanelContent[] stories, int index)
    {
        if (stories == null || index < 0 || index >= stories.Length) return null;
        return stories[index];
    }

    private bool HasStoryContent(StoryPanelContent content)
    {
        return content != null &&
               (!string.IsNullOrWhiteSpace(content.title) ||
                !string.IsNullOrWhiteSpace(content.body) ||
                content.background != null);
    }

    private void ApplyStoryPanelContent(StoryPanelContent content)
    {
        if (content == null) return;

        if (storyTitleText != null) storyTitleText.text = FormatStoryText(content.title);
        if (storyBodyText != null) storyBodyText.text = FormatStoryText(content.body);
        if (storyBackgroundImage != null)
        {
            Sprite background = content.background != null ? content.background : defaultStoryBackground;
            storyBackgroundImage.sprite = background;
            storyBackgroundImage.enabled = background != null;
        }
    }

    private string FormatStoryText(string rawText)
    {
        if (string.IsNullOrEmpty(rawText)) return string.Empty;

        string playerName = GetCurrentPlayerDisplayName();
        if (string.IsNullOrWhiteSpace(playerName)) playerName = DefaultPlayerName;

        return rawText
            .Replace(StoryPlayerNameToken, playerName)
            .Replace("{PLAYER_NAME}", playerName);
    }

    private int FindAreaIndexForBoss(EnemyConfig boss)
    {
        if (boss == null || areaDefinitions == null) return -1;

        for (int i = 0; i < areaDefinitions.Length; i++)
        {
            GameAreaDefinition area = areaDefinitions[i];
            if (area == null || area.bossEnemy == null) continue;
            if (ReferenceEquals(area.bossEnemy, boss)) return i;
            if (!string.IsNullOrWhiteSpace(area.bossEnemy.enemyName) &&
                string.Equals(area.bossEnemy.enemyName.Trim(), boss.enemyName != null ? boss.enemyName.Trim() : string.Empty, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private int FindBossStorySlotIndex(EnemyConfig boss)
    {
        if (boss == null || areaDefinitions == null) return -1;

        int bossSlotIndex = 0;
        for (int i = 0; i < areaDefinitions.Length; i++)
        {
            GameAreaDefinition area = areaDefinitions[i];
            if (area == null || area.bossEnemy == null) continue;
            if (ReferenceEquals(area.bossEnemy, boss)) return bossSlotIndex;
            if (!string.IsNullOrWhiteSpace(area.bossEnemy.enemyName) &&
                string.Equals(area.bossEnemy.enemyName.Trim(), boss.enemyName != null ? boss.enemyName.Trim() : string.Empty, StringComparison.OrdinalIgnoreCase))
            {
                return bossSlotIndex;
            }

            bossSlotIndex++;
        }

        return -1;
    }

    private string BuildStoryNameKey(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim().ToLowerInvariant();
    }

    private void UpdateRespawnLockUI(bool isLocked)
    {
        SafeUI(() => {
            RefreshAreaButtonStates(isLocked);

            if (hubBaseButton != null)
            {
                hubBaseButton.interactable = !isLocked && combat != null && combat.CurrentAreaIndex != 0;
            }

            if (areaPreviewRefs.travelButton != null && pendingAreaDef != null && combat != null)
            {
                areaPreviewRefs.travelButton.interactable = !isLocked && combat.IsAreaUnlocked(pendingAreaDef);
            }
        });
    }

    private Coroutine skillNoticeCoroutine;
    private void UpdateSkillTreeNotice(string m) { SafeUI(() => { if (skillTreeRefs.skillTreeNoticeText != null) { skillTreeRefs.skillTreeNoticeText.text = m; if (skillNoticeCoroutine != null) StopCoroutine(skillNoticeCoroutine); skillNoticeCoroutine = StartCoroutine(ClearSkillNoticeAfterDelay(3f)); }}); }
    private IEnumerator ClearSkillNoticeAfterDelay(float delay) { yield return new WaitForSeconds(delay); SafeUI(() => { if (skillTreeRefs.skillTreeNoticeText != null) skillTreeRefs.skillTreeNoticeText.text = ""; }); }

    private void ApplySkillTreeUpgradeWithPopup(UpgradeOption option)
    {
        PlayerStatSnapshot before = CapturePlayerStatSnapshot();
        combat?.ApplySkillUpgrade(option);
        ShowStatIncreasePopup(before, "MERIDIAN OPENED!");
        UpdateInfoPanelText();
    }

    private PlayerStatSnapshot CapturePlayerStatSnapshot()
    {
        if (combat == null) return default;

        return new PlayerStatSnapshot
        {
            isValid = true,
            maxHp = combat.GetEffectivePlayerMaxHP(),
            attack = combat.GetEffectivePlayerAttack(),
            armor = combat.GetEffectivePlayerArmor(),
            armorPen = combat.GetEffectivePlayerArmorPenetration(),
            speed = combat.GetEffectivePlayerSpeed(),
            crit = combat.GetEffectivePlayerCrit(),
            critDamage = combat.GetPlayerCritDamage(),
            doubleAttack = combat.GetEffectivePlayerDouble(),
            dodge = combat.GetEffectivePlayerDodge(),
            accuracy = combat.GetEffectivePlayerAccuracy(),
            effectResistance = combat.GetEffectivePlayerEffectResistance()
        };
    }

    private void ShowStatIncreasePopup(PlayerStatSnapshot before, string title)
    {
        if (!before.isValid || combat == null) return;

        PlayerStatSnapshot after = CapturePlayerStatSnapshot();
        if (!after.isValid) return;

        List<string> lines = new List<string>
        {
            $"<color=#F6D276>{title}</color>"
        };

        AddFlatStatIncreaseLine(lines, "HP", before.maxHp, after.maxHp);
        AddFlatStatIncreaseLine(lines, "ATK", before.attack, after.attack);
        AddFlatStatIncreaseLine(lines, "DEF", before.armor, after.armor);
        AddFlatStatIncreaseLine(lines, "PEN", before.armorPen, after.armorPen);
        AddFlatStatIncreaseLine(lines, "SPD", before.speed, after.speed);
        AddPercentStatIncreaseLine(lines, "CRT", before.crit, after.crit);
        AddPercentStatIncreaseLine(lines, "CDMG", before.critDamage, after.critDamage);
        AddPercentStatIncreaseLine(lines, "DOUBLE", before.doubleAttack, after.doubleAttack);
        AddPercentStatIncreaseLine(lines, "DODGE", before.dodge, after.dodge);
        AddPercentStatIncreaseLine(lines, "ACC", before.accuracy, after.accuracy);
        AddPercentStatIncreaseLine(lines, "RES", before.effectResistance, after.effectResistance);

        if (lines.Count <= 1) return;
        SpawnStatGainPopup(string.Join("\n", lines));
    }

    private void AddFlatStatIncreaseLine(List<string> lines, string label, float before, float after)
    {
        if (lines == null || after <= before + 0.0001f) return;
        lines.Add($"{label} <color=#7CFF6B>{GameTextFormatter.FormatSignedWhole(after - before)}</color> -> {GameTextFormatter.FormatWholeNonZero(after)}");
    }

    private void AddPercentStatIncreaseLine(List<string> lines, string label, float before, float after)
    {
        if (lines == null || after <= before + 0.0001f) return;

        int beforePercent = Mathf.RoundToInt(before * 100f);
        int afterPercent = Mathf.RoundToInt(after * 100f);
        int deltaPercent = Mathf.Max(1, afterPercent - beforePercent);
        lines.Add($"{label} <color=#7CFF6B>+{deltaPercent}%</color> -> {afterPercent}%");
    }

    private void SpawnStatGainPopup(string popupText)
    {
        if (string.IsNullOrWhiteSpace(popupText)) return;

        Canvas canvas = FindRootCanvas();
        if (canvas == null) return;

        GameObject popupObj = new GameObject("StatGainPopup");
        popupObj.transform.SetParent(canvas.transform, false);
        popupObj.transform.SetAsLastSibling();

        RectTransform rect = popupObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 110f);
        rect.sizeDelta = new Vector2(640f, 260f);

        TextMeshProUGUI tmp = popupObj.AddComponent<TextMeshProUGUI>();
        if (combatPanelRefs != null && combatPanelRefs.playerNameText != null)
        {
            tmp.font = combatPanelRefs.playerNameText.font;
            tmp.fontSharedMaterial = combatPanelRefs.playerNameText.fontSharedMaterial;
        }

        tmp.text = popupText;
        tmp.richText = true;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 34f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 22f;
        tmp.fontSizeMax = 38f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = Color.black;

        Destroy(popupObj, 3f);
        StartCoroutine(AnimateStatGainPopup(popupObj, rect, tmp));
    }

    private IEnumerator AnimateStatGainPopup(GameObject obj, RectTransform rect, TextMeshProUGUI tmp)
    {
        float timer = 2.4f;
        Color textColor = tmp.color;
        Color outlineColor = tmp.outlineColor;
        rect.localScale = Vector3.one * 0.65f;

        while (timer > 0f && obj != null && rect != null && tmp != null)
        {
            float dt = Time.unscaledDeltaTime;
            timer -= dt;
            rect.anchoredPosition += Vector2.up * (34f * dt);

            Vector3 targetScale = timer > 1.8f ? Vector3.one * 1.12f : Vector3.one;
            rect.localScale = Vector3.Lerp(rect.localScale, targetScale, dt * 10f);

            if (timer < 0.75f)
            {
                float alpha = Mathf.Clamp01(timer / 0.75f);
                textColor.a = alpha;
                outlineColor.a = alpha;
                tmp.color = textColor;
                tmp.outlineColor = outlineColor;
            }

            yield return null;
        }

        if (obj != null) Destroy(obj);
    }

    private Coroutine shopNoticeCoroutine;
    private void UpdateShopNotice(string m) { SafeUI(() => { if (shopPanelRefs.shopNoticeText == null) { UpdateUI(m); return; } shopPanelRefs.shopNoticeText.text = m; if (shopNoticeCoroutine != null) StopCoroutine(shopNoticeCoroutine); shopNoticeCoroutine = StartCoroutine(ClearShopNoticeAfterDelay(3f)); }); }
    private IEnumerator ClearShopNoticeAfterDelay(float delay) { yield return new WaitForSeconds(delay); SafeUI(() => { if (shopPanelRefs.shopNoticeText != null) shopPanelRefs.shopNoticeText.text = ""; }); }
    private Coroutine rewardNoticePulseCoroutine;
    private TextMeshProUGUI pulsingRewardNoticeText;
    private Vector3 rewardNoticeBaseScale = Vector3.one;
    private Color rewardNoticeBaseColor = Color.white;
    private bool hasRewardNoticeBaseVisual = false;

    private void EnsureInfoPanelStatTextRefs()
    {
        if (infoPanelObject == null) return;

        TextMeshProUGUI template = GetInfoStatTextTemplate();
        if (template == null) return;
        float baseLowestY = GetLowestInfoStatY(template.transform.parent);

        if (infoArmorPenText == null)
        {
            infoArmorPenText = CreateMissingInfoStatText("InfoArmorPenTextAuto", template, baseLowestY, 0);
        }

        if (infoEffectResistText == null)
        {
            infoEffectResistText = CreateMissingInfoStatText("InfoEffectResistTextAuto", template, baseLowestY, infoArmorPenText != null ? 1 : 0);
        }

        ConfigureInfoGlossaryTooltips();
    }

    private TextMeshProUGUI GetInfoStatTextTemplate()
    {
        TextMeshProUGUI[] candidates =
        {
            infoAccText,
            infoDodgeText,
            infoDoubleText,
            infoCritDmgText,
            infoCritText,
            infoSpeedText,
            infoArmorText,
            infoAtkText,
            infoHpText
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] != null) return candidates[i];
        }

        return infoPanelObject != null ? infoPanelObject.GetComponentInChildren<TextMeshProUGUI>(true) : null;
    }

    private TextMeshProUGUI CreateMissingInfoStatText(string objectName, TextMeshProUGUI template, float baseLowestY, int orderOffset)
    {
        if (template == null || template.transform.parent == null) return null;

        Transform parent = template.transform.parent;
        Transform existing = parent.Find(objectName);
        TextMeshProUGUI text = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
        if (text == null)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            text = go.AddComponent<TextMeshProUGUI>();
        }

        RectTransform templateRect = template.rectTransform;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = templateRect.anchorMin;
        rect.anchorMax = templateRect.anchorMax;
        rect.pivot = templateRect.pivot;
        rect.sizeDelta = templateRect.sizeDelta;

        float spacing = Mathf.Max(12f, template.fontSize + 10f);
        rect.anchoredPosition = new Vector2(templateRect.anchoredPosition.x, baseLowestY - spacing * (orderOffset + 1));

        text.font = template.font;
        text.fontSharedMaterial = template.fontSharedMaterial;
        text.fontSize = template.fontSize;
        text.fontStyle = template.fontStyle;
        text.color = template.color;
        text.alignment = template.alignment;
        text.textWrappingMode = template.textWrappingMode;
        text.overflowMode = template.overflowMode;
        text.outlineColor = template.outlineColor;
        text.outlineWidth = template.outlineWidth;
        text.raycastTarget = false;
        text.text = "";

        return text;
    }

    private float GetLowestInfoStatY(Transform parent)
    {
        float lowestY = float.MaxValue;
        if (parent == null) return 0f;

        TextMeshProUGUI[] texts = parent.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;
            lowestY = Mathf.Min(lowestY, texts[i].rectTransform.anchoredPosition.y);
        }

        return lowestY == float.MaxValue ? 0f : lowestY;
    }

    private void ExpandLegacyAreaDefinitionsIfNeeded()
    {
        if (areaDefinitions == null || areaDefinitions.Length != 8) return;
        if (areaDefinitions[0] == null || areaDefinitions[0].area != GameArea.Base) return;

        List<GameAreaDefinition> expandedAreas = new List<GameAreaDefinition> { CloneExpandedAreaDefinition(areaDefinitions[0], areaDefinitions[0].displayName, false, -1, Array.Empty<EnemyConfig>()) };
        int previousExpandedIndex = -1;

        for (int i = 1; i < areaDefinitions.Length; i++)
        {
            GameAreaDefinition sourceArea = areaDefinitions[i];
            if (sourceArea == null) continue;

            SplitEnemyPool(sourceArea.possibleEnemies, out EnemyConfig[] firstHalf, out EnemyConfig[] secondHalf);
            string safeName = string.IsNullOrWhiteSpace(sourceArea.displayName) ? $"Area {i}" : sourceArea.displayName.Trim();

            GameAreaDefinition partOne = CloneExpandedAreaDefinition(sourceArea, $"{safeName} I", previousExpandedIndex >= 0, previousExpandedIndex, firstHalf);
            expandedAreas.Add(partOne);
            int partOneIndex = expandedAreas.Count - 1;

            GameAreaDefinition partTwo = CloneExpandedAreaDefinition(sourceArea, $"{safeName} II", true, partOneIndex, secondHalf);
            expandedAreas.Add(partTwo);
            previousExpandedIndex = expandedAreas.Count - 1;
        }

        if (expandedAreas.Count > areaDefinitions.Length)
        {
            areaDefinitions = expandedAreas.ToArray();
            LogFlow($"Expanded legacy area layout to {areaDefinitions.Length - 1} combat areas.");
        }
    }

    private GameAreaDefinition CloneExpandedAreaDefinition(GameAreaDefinition sourceArea, string displayName, bool requiresPreviousArea, int previousAreaIndex, EnemyConfig[] enemyPool)
    {
        GameAreaDefinition clone = new GameAreaDefinition();
        if (sourceArea != null)
        {
            clone.area = sourceArea.area;
            clone.hasEnemies = sourceArea.hasEnemies;
        }
        else
        {
            clone.area = GameArea.Area;
            clone.hasEnemies = true;
        }

        clone.displayName = displayName;
        clone.possibleEnemies = enemyPool ?? Array.Empty<EnemyConfig>();
        clone.requiredPreviousAreaIndex = requiresPreviousArea ? previousAreaIndex : -1;
        clone.requireAllUniqueEnemiesDefeated = false;
        clone.requiredKillsPerEnemyToUnlock = requiresPreviousArea ? 8 : 0;
        return clone;
    }

    private void SplitEnemyPool(EnemyConfig[] sourcePool, out EnemyConfig[] firstHalf, out EnemyConfig[] secondHalf)
    {
        if (sourcePool == null || sourcePool.Length == 0)
        {
            firstHalf = Array.Empty<EnemyConfig>();
            secondHalf = Array.Empty<EnemyConfig>();
            return;
        }

        if (sourcePool.Length == 1)
        {
            firstHalf = new[] { sourcePool[0] };
            secondHalf = new[] { sourcePool[0] };
            return;
        }

        int splitIndex = Mathf.CeilToInt(sourcePool.Length / 2f);
        List<EnemyConfig> first = new List<EnemyConfig>();
        List<EnemyConfig> second = new List<EnemyConfig>();

        for (int i = 0; i < sourcePool.Length; i++)
        {
            if (sourcePool[i] == null) continue;
            if (i < splitIndex) first.Add(sourcePool[i]);
            else second.Add(sourcePool[i]);
        }

        if (first.Count == 0) first.AddRange(sourcePool);
        if (second.Count == 0) second.AddRange(sourcePool);

        firstHalf = first.ToArray();
        secondHalf = second.ToArray();
    }

    private void AutoBindEndlessMapRefsByName(bool logResult)
    {
        if (endlessDungeonRefs == null) endlessDungeonRefs = new GameSceneUIStyler.EndlessDungeonPanelRefs();

        Button startButton = FindSceneButtonByObjectName("startbutton");
        Button bossButton = FindSceneButtonByObjectName("bossbutton");

        bool boundAny = false;
        boundAny |= FillEndlessNodeRef(ref endlessDungeonRefs.startNodeRef, startButton);
        boundAny |= FillEndlessNodeRef(ref endlessDungeonRefs.bossNodeRef, bossButton);

        if (endlessDungeonRefs.nodeGroups != null && endlessDungeonRefs.nodeGroups.Length > 0)
        {
            boundAny |= FillConfiguredEndlessNodeGroups(endlessDungeonRefs.nodeGroups, startButton, bossButton);
            if (logResult)
            {
                Debug.Log($"[GameFlow] Used Inspector Endless node groups. start={(startButton != null ? startButton.name : "missing")}, boss={(bossButton != null ? bossButton.name : "missing")}, groups={endlessDungeonRefs.nodeGroups.Length}.");
            }
            return;
        }

        Transform noteRoot = FindSceneTransformByObjectName("note");
        List<Button> noteButtons = new List<Button>();
        if (noteRoot != null)
        {
            Button[] buttons = noteRoot.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null) continue;
                if (button == startButton || button == bossButton) continue;

                string normalizedName = NormalizeSceneObjectName(button.gameObject.name);
                if (normalizedName == "startbutton" || normalizedName == "bossbutton") continue;
                noteButtons.Add(button);
            }
        }

        noteButtons = OrderEndlessNoteButtonsByVerticalGroups(noteButtons);

        if (noteButtons.Count > 0)
        {
            int groupCount = Mathf.CeilToInt(noteButtons.Count / 3f);
            GameSceneUIStyler.EndlessNodeGroupRefs[] groups = new GameSceneUIStyler.EndlessNodeGroupRefs[groupCount];
            for (int groupIndex = 0; groupIndex < groupCount; groupIndex++)
            {
                GameSceneUIStyler.EndlessNodeGroupRefs existingGroup =
                    endlessDungeonRefs.nodeGroups != null && groupIndex < endlessDungeonRefs.nodeGroups.Length
                        ? endlessDungeonRefs.nodeGroups[groupIndex]
                        : null;

                GameSceneUIStyler.EndlessNodeGroupRefs group = existingGroup ?? new GameSceneUIStyler.EndlessNodeGroupRefs();
                if (group.noteRefs == null || group.noteRefs.Length != 3)
                {
                    group.noteRefs = new GameSceneUIStyler.EndlessNodeRefs[3];
                }

                for (int slotIndex = 0; slotIndex < 3; slotIndex++)
                {
                    int buttonIndex = groupIndex * 3 + slotIndex;
                    if (group.noteRefs[slotIndex] == null) group.noteRefs[slotIndex] = new GameSceneUIStyler.EndlessNodeRefs();
                    if (buttonIndex >= noteButtons.Count) continue;

                    Button noteButton = noteButtons[buttonIndex];
                    group.noteRefs[slotIndex].button = noteButton;
                    group.noteRefs[slotIndex].iconImage = ResolveEndlessNodeIcon(noteButton);
                    boundAny = true;
                }

                groups[groupIndex] = group;
            }

            endlessDungeonRefs.nodeGroups = groups;
        }

        if (!logResult) return;

        if (boundAny)
        {
            Debug.Log($"[GameFlow] Auto-bound Endless map refs by name. start={(startButton != null ? startButton.name : "missing")}, boss={(bossButton != null ? bossButton.name : "missing")}, noteButtons={noteButtons.Count}.");
        }
        else
        {
            Debug.LogWarning("[GameFlow] Could not auto-bind Endless map refs. Save the scene after naming objects startbutton, bossbutton, and note.");
        }
    }

    private bool FillConfiguredEndlessNodeGroups(GameSceneUIStyler.EndlessNodeGroupRefs[] groups, Button startButton, Button bossButton)
    {
        if (groups == null) return false;

        bool changed = false;
        for (int groupIndex = 0; groupIndex < groups.Length; groupIndex++)
        {
            GameSceneUIStyler.EndlessNodeGroupRefs group = groups[groupIndex];
            if (group == null) continue;

            if (group.noteRefs == null || group.noteRefs.Length != 3)
            {
                GameSceneUIStyler.EndlessNodeRefs[] resizedRefs = new GameSceneUIStyler.EndlessNodeRefs[3];
                if (group.noteRefs != null)
                {
                    int copyCount = Mathf.Min(group.noteRefs.Length, resizedRefs.Length);
                    for (int i = 0; i < copyCount; i++) resizedRefs[i] = group.noteRefs[i];
                }
                group.noteRefs = resizedRefs;
                changed = true;
            }

            List<Button> groupButtons = CollectEndlessNoteButtons(group.groupObject != null ? group.groupObject.transform : null, startButton, bossButton);
            groupButtons.Sort(CompareButtonsByWorldYDescending);

            for (int slotIndex = 0; slotIndex < 3; slotIndex++)
            {
                if (group.noteRefs[slotIndex] == null)
                {
                    group.noteRefs[slotIndex] = new GameSceneUIStyler.EndlessNodeRefs();
                    changed = true;
                }

                if (group.noteRefs[slotIndex].button == null && slotIndex < groupButtons.Count)
                {
                    group.noteRefs[slotIndex].button = groupButtons[slotIndex];
                    changed = true;
                }

                Button button = group.noteRefs[slotIndex].button;
                Image buttonImage = ResolveEndlessNodeIcon(button);
                if (buttonImage != null && group.noteRefs[slotIndex].iconImage != buttonImage)
                {
                    group.noteRefs[slotIndex].iconImage = buttonImage;
                    changed = true;
                }
            }
        }

        return changed;
    }

    private List<Button> CollectEndlessNoteButtons(Transform root, Button startButton, Button bossButton)
    {
        List<Button> buttons = new List<Button>();
        if (root == null) return buttons;

        Button[] foundButtons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < foundButtons.Length; i++)
        {
            Button button = foundButtons[i];
            if (button == null) continue;
            if (button == startButton || button == bossButton) continue;

            string normalizedName = NormalizeSceneObjectName(button.gameObject.name);
            if (normalizedName == "startbutton" || normalizedName == "bossbutton") continue;
            buttons.Add(button);
        }

        return buttons;
    }

    private bool FillEndlessNodeRef(ref GameSceneUIStyler.EndlessNodeRefs nodeRef, Button button)
    {
        if (button == null) return false;
        if (nodeRef == null) nodeRef = new GameSceneUIStyler.EndlessNodeRefs();

        bool changed = false;
        if (nodeRef.button != button)
        {
            nodeRef.button = button;
            changed = true;
        }

        Image iconImage = ResolveEndlessNodeIcon(button);
        if (nodeRef.iconImage != iconImage)
        {
            nodeRef.iconImage = iconImage;
            changed = true;
        }

        return changed;
    }

    private Button FindSceneButtonByObjectName(string objectName)
    {
        Transform transform = FindSceneTransformByObjectName(objectName);
        if (transform == null) return null;
        return transform.GetComponent<Button>() ?? transform.GetComponentInChildren<Button>(true);
    }

    private Transform FindSceneTransformByObjectName(string objectName)
    {
        string normalizedTarget = NormalizeSceneObjectName(objectName);
        if (string.IsNullOrEmpty(normalizedTarget)) return null;

        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform transform = transforms[i];
            if (transform == null || transform.gameObject == null) continue;
            if (!transform.gameObject.scene.IsValid() || !transform.gameObject.scene.isLoaded) continue;
            if (NormalizeSceneObjectName(transform.gameObject.name) == normalizedTarget) return transform;
        }

        return null;
    }

    private Image ResolveEndlessNodeIcon(Button button)
    {
        if (button == null) return null;

        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null) return buttonImage;
        return button.targetGraphic as Image;
    }

    private List<Button> OrderEndlessNoteButtonsByVerticalGroups(List<Button> buttons)
    {
        if (buttons == null || buttons.Count < 4) return buttons ?? new List<Button>();

        List<Button> sorted = new List<Button>(buttons);
        sorted.Sort(CompareButtonsByWorldXThenY);

        float tolerance = EstimateEndlessNodeColumnTolerance(sorted);
        List<List<Button>> columns = new List<List<Button>>();
        for (int i = 0; i < sorted.Count; i++)
        {
            Button button = sorted[i];
            if (button == null) continue;

            bool added = false;
            float buttonX = button.transform.position.x;
            for (int columnIndex = 0; columnIndex < columns.Count; columnIndex++)
            {
                List<Button> column = columns[columnIndex];
                if (column == null || column.Count == 0) continue;

                float columnX = GetAverageButtonWorldX(column);
                if (Mathf.Abs(buttonX - columnX) > tolerance) continue;

                column.Add(button);
                added = true;
                break;
            }

            if (!added)
            {
                columns.Add(new List<Button> { button });
            }
        }

        columns.Sort((a, b) => GetAverageButtonWorldX(a).CompareTo(GetAverageButtonWorldX(b)));
        List<Button> ordered = new List<Button>(buttons.Count);
        for (int i = 0; i < columns.Count; i++)
        {
            List<Button> column = columns[i];
            if (column == null) continue;

            column.Sort(CompareButtonsByWorldYDescending);
            for (int j = 0; j < column.Count; j++)
            {
                if (column[j] != null) ordered.Add(column[j]);
            }
        }

        return ordered.Count == buttons.Count ? ordered : buttons;
    }

    private float EstimateEndlessNodeColumnTolerance(List<Button> buttons)
    {
        float widestButton = 0f;
        if (buttons != null)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                RectTransform rect = buttons[i] != null ? buttons[i].transform as RectTransform : null;
                if (rect == null) continue;

                Vector3[] corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                widestButton = Mathf.Max(widestButton, Mathf.Abs(corners[3].x - corners[0].x));
            }
        }

        return Mathf.Max(12f, widestButton * 0.8f);
    }

    private int CompareButtonsByWorldXThenY(Button left, Button right)
    {
        if (left == right) return 0;
        if (left == null) return 1;
        if (right == null) return -1;

        int xCompare = left.transform.position.x.CompareTo(right.transform.position.x);
        return xCompare != 0 ? xCompare : -left.transform.position.y.CompareTo(right.transform.position.y);
    }

    private int CompareButtonsByWorldYDescending(Button left, Button right)
    {
        if (left == right) return 0;
        if (left == null) return 1;
        if (right == null) return -1;
        return -left.transform.position.y.CompareTo(right.transform.position.y);
    }

    private float GetAverageButtonWorldX(List<Button> buttons)
    {
        if (buttons == null || buttons.Count == 0) return 0f;

        float total = 0f;
        int count = 0;
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] == null) continue;
            total += buttons[i].transform.position.x;
            count++;
        }

        return count > 0 ? total / count : 0f;
    }

    private string NormalizeSceneObjectName(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToLowerInvariant().Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty);
    }

    private void Start()
    {
        LogFlow("Start() called. Initializing controller.");
        AutoBindEndlessMapRefsByName(true);
        LogFlow($"Build stamp: {BuildStamp}.");
        EnsurePersistentBGMSource();
        EnsureAvailableClasses("Start");
        SyncClassButtonIconsFromConfigs("Start");
        CacheClassIconFallbacksFromButtons();
        DecorateAllUpgradeOptions();
        CombatSkillUtility.SetActiveCatalog(gachaSkillCatalog);
        EnsureItemDatabaseFromResources();
        ExpandLegacyAreaDefinitionsIfNeeded();
        SyncBattleBackgroundSlotsToAreas();
        SyncStoryPanelSlotsToAreas();
        SafeUI(() => {
            gameFlowView = new GameFlowView(mainMenuRefs.panelObject, saveLoadRefs.panelObject, classSelectionRefs.panelObject, panelCombat, panelPopup, skillTreeRefs.panelObject, popupTitleText, popupBodyText, choiceButton1, choiceButton2, choiceButton3, choiceText1, choiceText2, choiceText3, skillTreeRefs.infoText);
            mainPanel = new MainPanel(gameFlowView);
            if (equipmentPanelRefs != null) gameFlowView.SetEquipmentPanel(equipmentPanelRefs.panelObject);
            if (shopPanelRefs != null) gameFlowView.SetShopPanel(shopPanelRefs.panelObject);
            if (soulPanelRefs != null) gameFlowView.SetSoulPanel(soulPanelRefs.panelObject);
            if (skillPanelRefs != null) gameFlowView.SetSkillPanel(skillPanelRefs.panelObject);
            if (gachaShopPanelRefs != null) gameFlowView.SetGachaShopPanel(gachaShopPanelRefs.panelObject);
            if (areaPreviewRefs != null) gameFlowView.SetAreaPreviewPanel(areaPreviewRefs.panelObject); 
            GameSceneUIStyler.SaveLoadRefs resolvedEndlessSaveRefs = GetEndlessSaveLoadRefs();
            if (resolvedEndlessSaveRefs != null) gameFlowView.SetEndlessSavePanel(resolvedEndlessSaveRefs.panelObject);
            if (endlessDungeonRefs != null) gameFlowView.SetEndlessRunPanel(endlessDungeonRefs.panelObject);
            DisableClassSelectionBlockingRaycasts();
            EnsureGlossaryUi();
            EnsureManualNavigationAndAchievementsUi();
        });

        combat = new Combat(areaDefinitions, () => (mainPanel != null && mainPanel.IsCombatPaused) || AnyStoryPanelVisible(), UpdateUI, (msg) => { SafeUI(() => { if (combatOverlayRefs != null && combatOverlayRefs.playerActionText != null) combatOverlayRefs.playerActionText.text = msg; }); }, (msg) => { SafeUI(() => { if (combatOverlayRefs != null && combatOverlayRefs.enemyActionText != null) combatOverlayRefs.enemyActionText.text = msg; }); }, ShowUpgrade, RecordSkillTreePointsEarned, () => invenstoryPanel != null ? invenstoryPanel.GetEquippedHpBonus() : 0, () => invenstoryPanel != null ? invenstoryPanel.GetEquippedAttackBonus() : 0, () => invenstoryPanel != null ? invenstoryPanel.GetEquippedArmorBonus() : 0, () => invenstoryPanel != null ? invenstoryPanel.GetEquippedArmorPenetrationBonus() : 0, () => invenstoryPanel != null ? invenstoryPanel.GetEquippedSpeedBonus() : 0, () => invenstoryPanel != null ? invenstoryPanel.GetEquippedEffectResistanceBonus() : 0, () => soulPanel != null ? soulPanel.GetEquippedHpBonus() : 0, () => soulPanel != null ? soulPanel.GetEquippedAttackBonus() : 0, () => soulPanel != null ? soulPanel.GetEquippedArmorBonus() : 0, () => soulPanel != null ? soulPanel.GetEquippedArmorPenetrationBonus() : 0, () => soulPanel != null ? soulPanel.GetEquippedSpeedBonus() : 0, () => soulPanel != null ? soulPanel.GetEquippedEffectResistanceBonus() : 0, () => invenstoryPanel?.GetEquippedWeapon(), () => soulPanel != null ? soulPanel.GetEquippedWeaponEffect() : WeaponEffect.None, () => soulPanel != null ? soulPanel.GetEquippedEffectChance() : 0f, () => soulPanel != null ? soulPanel.GetEquippedEffectMagnitude() : 0f, activeIndex => { SafeUI(() => { RefreshAreaButtonStates(); if (hubBaseButton != null) hubBaseButton.interactable = (activeIndex != 0); }); }, UpdateHudBars, (dmg, isCrit) => { SafeUI(() => { TriggerHitVisual(combatPanelRefs.playerImage, combatPanelRefs.playerSlashEffect, combatPanelRefs.playerCritLayout, dmg, isCrit, false); PlayEnemySFX(isCrit ? enemyCritSound : enemyAttackSound); }); }, (dmg, isCrit) => { SafeUI(() => { TriggerHitVisual(combatPanelRefs.enemyImage, combatPanelRefs.enemySlashEffect, combatPanelRefs.enemyCritLayout, dmg, isCrit, true); PlayPlayerSFX(isCrit ? playerCritSound : playerAttackSound); }); }, () => { SafeUI(() => TriggerAttackVisual(combatPanelRefs.playerImage, 40f, true, $"{(combat != null && combat.CurrentClass != null ? combat.CurrentClass.className : "PLAYER")} ATTACKS!")); }, () => { SafeUI(() => TriggerAttackVisual(combatPanelRefs.enemyImage, -40f, false, $"{(combat != null ? combat.GetCurrentEnemyDisplayName().ToUpperInvariant() : "ENEMY")} ATTACKS!")); }, resolve => { if (gameObject.activeInHierarchy) StartCoroutine(PlayQuickTimeEvent(resolve)); else resolve?.Invoke(QuickTimeResult.Miss); }, () => PlayEnemySFX(enemyDeathSound), () => { RecordPlayerDeath(); PlayPlayerSFX(playerDeathSound); respawnCooldown = 10f; isRecoveringAtBase = true; UpdateRespawnLockUI(true); LogFlow("Player died. Locked at BASE until respawn."); }, () => PlayUISFX(missSound), targetIsEnemy => SafeUI(() => TriggerMissPopup(targetIsEnemy)), (effect, targetIsEnemy) => SafeUI(() => SpawnStatusEffectPopup(targetIsEnemy, effect)), (effect, targetIsEnemy) => SafeUI(() => SpawnWeaponEffectPopup(targetIsEnemy, effect)), HandleFirstBossCleared, AddReceivedItemToInventory, () => soulPanel != null ? soulPanel.GetEquippedSoulConfig() : null, request => PlaySkillCinematic(request));

        SafeUI(() => {
            SkillTreeViewBuilder stViewBuilder = new SkillTreeViewBuilder(skillTreeRefs.gridParent);
            stViewBuilder.SetUIRefs(skillTreeRefs); 
            skilltreePanel = new SkilltreePanel(stViewBuilder, gameFlowView, ApplySkillTreeUpgradeWithPopup, () => combat?.ResetSkillUpgrades(), UpdateSkillTreeNotice, () => combat?.CurrentClass, () => combat != null ? combat.Coins : 0, amt => combat != null && combat.TrySpendCoins(amt));
            invenstoryPanel = new InvenstoryPanel(equipmentPanelRefs, gameFlowView, () => combat != null ? combat.Coins : 0, () => combat != null ? combat.GetEffectivePlayerMaxHP() : 100, () => combat != null && combat.GetCurrentAreaDefinition() != null && combat.GetCurrentAreaDefinition().hasEnemies && combat.GetCurrentAreaDefinition().area != GameArea.Base, prev => combat?.AdjustPlayerHpAfterEquipmentChange(prev), amt => combat?.AddCoins(amt), UpdateUI, item => combat != null && combat.UseConsumable(item), () => combat != null ? combat.ConsumableCooldownTimer : 0f, HandleEquipmentChanged);
            shopPanel = new ShopPanel(shopPanelRefs, gameFlowView, () => combat != null ? combat.Coins : 0, GetConfiguredShopDefinitions(), amt => combat != null && combat.TrySpendCoins(amt), HandleShopPurchase, UpdateShopNotice);
            soulPanel = new SoulPanel(soulPanelRefs, gameFlowView, CollectUniqueEnemyConfigsForSouls, enemyName => combat != null ? combat.GetEnemyKillCount(enemyName) : 0, enemy => combat != null && combat.HasUnlockedSoul(enemy), () => combat != null ? combat.GetEffectivePlayerMaxHP() : 100f, prev => combat?.AdjustPlayerHpAfterEquipmentChange(prev), UpdateUI, () => { UpdateInfoPanelText(); skillGachaPanel?.RefreshLiveVisuals(); });
            skillGachaPanel = new SkillGachaPanel(skillPanelRefs, gachaShopPanelRefs, gameFlowView, this, () => combat, UpdateUI, RefreshContextBGM);
            skillGachaPanel.EnsureOpenButton();
            endlessDungeon = new EndlessDungeonController(
                endlessDungeonRefs,
                () => availableClasses,
                GetEndlessEquipmentItems,
                GetEndlessEnemies,
                GetEndlessBosses,
                () => endlessBuffPool,
                () => gachaSkillCatalog,
                ShowReusableChoicePanel,
                () => { gameFlowView?.ShowEndlessRun(); RefreshContextBGM(); },
                () => { RefreshEndlessSaveLoadUI(); gameFlowView?.ShowEndlessSave(); RefreshContextBGM(); },
                RefreshEndlessSaveLoadUI,
                CreateEndlessBattleEffectHooks());
            endlessDungeon.BindRunButtons();
            leftBattleActionDrawer = new BattleActionDrawerController(this, combatPanelRefs != null ? combatPanelRefs.leftActionDrawer : null, -1);
            rightBattleActionDrawer = new BattleActionDrawerController(this, combatPanelRefs != null ? combatPanelRefs.rightActionDrawer : null, 1);
            leftBattleActionDrawer.Initialize();
            rightBattleActionDrawer.Initialize();
        });

        InitBindings();
        
        SafeUI(() => {
            if (arenaToggleButton != null) { var btnText = arenaToggleButton.GetComponentInChildren<TextMeshProUGUI>(); if (btnText != null) btnText.text = "Open Map"; }
            if (skillTreeRefs != null && skillTreeRefs.skillTreeNoticeText != null) skillTreeRefs.skillTreeNoticeText.text = "";
            if (shopPanelRefs != null && shopPanelRefs.shopNoticeText != null) shopPanelRefs.shopNoticeText.text = "";
            if (soulPanelRefs != null && soulPanelRefs.soulNoticeText != null) soulPanelRefs.soulNoticeText.text = "";
            if (tutorialText != null) tutorialText.text = ""; 
            if (tutorialArrow != null) tutorialArrow.gameObject.SetActive(false);
            if (infoPanelObject != null) infoPanelObject.SetActive(false);
            if (glossaryPanelObject != null) glossaryPanelObject.SetActive(false);
            HideStoryPanelsImmediate();
            EnsureInfoPanelStatTextRefs();
            ConfigureStaticGlossaryTooltips();
            EnsureArenaMapPanZoom();
            RefreshAreaButtonStates();
            HideArenaPanelImmediate();
            SetSafeActive(combatPanelRefs != null ? combatPanelRefs.playerSlashEffect?.gameObject : null, false);
            SetSafeActive(combatPanelRefs != null ? combatPanelRefs.enemySlashEffect?.gameObject : null, false);
            SetSafeActive(combatPanelRefs != null ? combatPanelRefs.playerCritLayout : null, false);
            SetSafeActive(combatPanelRefs != null ? combatPanelRefs.enemyCritLayout : null, false);
            SetSafeActive(combatPanelRefs != null ? combatPanelRefs.quickTimeGroup : null, false);
            InitializeCombatActionTextStyles();
        });

        isAudioMuted = PlayerPrefs.GetInt("GameMuted", 0) == 1;
        ApplyAudioSettings(); 
        
        gameFlowView?.ShowMenu();
        LogFlow("Showing main menu.");
        RefreshContextBGM();
    }

    private FixedShopDefinition[] GetConfiguredShopDefinitions()
    {
        if (fixedMapShops != null && fixedMapShops.Length > 0) return fixedMapShops;
        return Array.Empty<FixedShopDefinition>();
    }

    private void EnsureItemDatabaseFromResources()
    {
        List<ItemConfig> resourceItems = new List<ItemConfig>();
        for (int i = 0; i < ItemResourceSearchPaths.Length; i++)
        {
            ItemConfig[] loadedItems = Resources.LoadAll<ItemConfig>(ItemResourceSearchPaths[i]);
            AddUniqueItems(resourceItems, loadedItems);
        }

        if (resourceItems.Count == 0)
        {
            Debug.LogWarning($"[GameFlow] No item configs found in Resources/{ItemResourcesPath}.");
            return;
        }

        allItemsDatabase = MergeItemConfigs(allItemsDatabase, resourceItems.ToArray());
        LogFlow($"Item database ready. Inspector={(allItemsDatabase != null ? allItemsDatabase.Length : 0)}, Resources={resourceItems.Count}.");
    }

    private ItemConfig[] MergeItemConfigs(ItemConfig[] existingItems, ItemConfig[] resourceItems)
    {
        List<ItemConfig> mergedItems = new List<ItemConfig>();
        AddUniqueItems(mergedItems, existingItems);
        AddUniqueItems(mergedItems, resourceItems);
        return mergedItems.ToArray();
    }

    private void AddUniqueItems(List<ItemConfig> target, ItemConfig[] source)
    {
        if (target == null || source == null) return;

        for (int i = 0; i < source.Length; i++)
        {
            ItemConfig item = source[i];
            if (item == null || string.IsNullOrWhiteSpace(item.itemName)) continue;

            bool exists = target.Exists(existing => existing != null && string.Equals(existing.itemName, item.itemName, StringComparison.OrdinalIgnoreCase));
            if (!exists) target.Add(item);
        }
    }

    private ItemConfig[] GetEndlessEquipmentItems()
    {
        List<ItemConfig> items = new List<ItemConfig>();
        AddEndlessEquipmentItems(items, allItemsDatabase);
        return items.ToArray();
    }

    private void AddEndlessEquipmentItems(List<ItemConfig> target, ItemConfig[] source)
    {
        if (target == null || source == null) return;
        for (int i = 0; i < source.Length; i++)
        {
            ItemConfig item = source[i];
            if (item == null || item.category != ItemCategory.Equipment || target.Contains(item)) continue;
            target.Add(item);
        }
    }

    private EnemyConfig[] GetEndlessEnemies()
    {
        if (preferEndlessResourceEnemyPool)
        {
            EnemyConfig[] resourcePool = LoadEndlessResourceEnemies("Endless/Enemy");
            if (resourcePool.Length > 0) return resourcePool;
        }

        if (endlessEnemyPool != null && endlessEnemyPool.Length > 0) return endlessEnemyPool;

        List<EnemyConfig> enemies = new List<EnemyConfig>();
        AddUniqueEnemies(enemies, Resources.LoadAll<EnemyConfig>("Endless/Enemy"));
        if (enemies.Count > 0) return enemies.ToArray();

        if (areaDefinitions != null)
        {
            for (int i = 0; i < areaDefinitions.Length; i++)
            {
                GameAreaDefinition area = areaDefinitions[i];
                if (area == null || area.possibleEnemies == null) continue;
                AddUniqueEnemies(enemies, area.possibleEnemies, false);
            }
        }

        return enemies.ToArray();
    }

    private EnemyConfig[] GetEndlessBosses()
    {
        if (preferEndlessResourceEnemyPool)
        {
            EnemyConfig[] resourcePool = LoadEndlessResourceEnemies("Endless/Boss");
            if (resourcePool.Length > 0) return resourcePool;
        }

        if (endlessBossPool != null && endlessBossPool.Length > 0) return endlessBossPool;

        List<EnemyConfig> bosses = new List<EnemyConfig>();
        AddUniqueEnemies(bosses, Resources.LoadAll<EnemyConfig>("Endless/Boss"));
        if (bosses.Count > 0) return bosses.ToArray();

        if (areaDefinitions != null)
        {
            for (int i = 0; i < areaDefinitions.Length; i++)
            {
                EnemyConfig boss = areaDefinitions[i] != null ? areaDefinitions[i].bossEnemy : null;
                if (boss != null && !bosses.Contains(boss)) bosses.Add(boss);
            }
        }

        return bosses.ToArray();
    }

    private EnemyConfig[] LoadEndlessResourceEnemies(string resourcePath)
    {
        List<EnemyConfig> enemies = new List<EnemyConfig>();
        AddUniqueEnemies(enemies, Resources.LoadAll<EnemyConfig>(resourcePath));
        return enemies.ToArray();
    }

    private void AddUniqueEnemies(List<EnemyConfig> target, EnemyConfig[] source, bool includeBosses = true)
    {
        if (target == null || source == null) return;

        for (int i = 0; i < source.Length; i++)
        {
            EnemyConfig enemy = source[i];
            if (enemy == null) continue;
            if (!includeBosses && enemy.isBoss) continue;
            if (!target.Contains(enemy)) target.Add(enemy);
        }
    }

    private EndlessDungeonController.BattleEffectHooks CreateEndlessBattleEffectHooks()
    {
        return new EndlessDungeonController.BattleEffectHooks
        {
            triggerPlayerAttack = cue => SafeUI(() =>
            {
                if (combatPanelRefs != null) TriggerAttackVisual(combatPanelRefs.playerImage, 40f, true, cue);
            }),
            triggerEnemyAttack = cue => SafeUI(() =>
            {
                if (combatPanelRefs != null) TriggerAttackVisual(combatPanelRefs.enemyImage, -40f, false, cue);
            }),
            triggerPlayerHit = (damage, isCrit) => SafeUI(() =>
            {
                if (combatPanelRefs == null) return;
                TriggerHitVisual(combatPanelRefs.playerImage, combatPanelRefs.playerSlashEffect, combatPanelRefs.playerCritLayout, damage, isCrit, false);
                PlayEnemySFX(isCrit ? enemyCritSound : enemyAttackSound);
            }),
            triggerEnemyHit = (damage, isCrit) => SafeUI(() =>
            {
                if (combatPanelRefs == null) return;
                TriggerHitVisual(combatPanelRefs.enemyImage, combatPanelRefs.enemySlashEffect, combatPanelRefs.enemyCritLayout, damage, isCrit, true);
                PlayPlayerSFX(isCrit ? playerCritSound : playerAttackSound);
            }),
            onEnemyDeath = () => PlayEnemySFX(enemyDeathSound),
            onPlayerDeath = () => PlayPlayerSFX(playerDeathSound),
            onMiss = () => PlayUISFX(missSound),
            triggerMissPopup = targetIsEnemy => SafeUI(() => TriggerMissPopup(targetIsEnemy)),
            triggerStatusEffectPopup = (effect, targetIsEnemy) => SafeUI(() => SpawnStatusEffectPopup(targetIsEnemy, effect)),
            triggerWeaponEffectPopup = (effect, targetIsEnemy) => SafeUI(() => SpawnWeaponEffectPopup(targetIsEnemy, effect)),
            refreshStatusIcons = (playerStatuses, enemyStatuses) => SafeUI(() => RefreshEndlessStatusEffectIcons(playerStatuses, enemyStatuses)),
            playSkillCinematic = request =>
            {
                if (gameObject.activeInHierarchy) StartCoroutine(PlaySkillCinematic(request));
            },
            requestQuickTimeEvent = resolve =>
            {
                if (gameObject.activeInHierarchy) StartCoroutine(PlayQuickTimeEvent(resolve));
                else resolve?.Invoke(QuickTimeResult.Miss);
            }
        };
    }

    private EnemyConfig[] CollectUniqueEnemyConfigsForSouls()
    {
        List<EnemyConfig> enemies = new List<EnemyConfig>();
        HashSet<string> seenSoulIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (areaDefinitions == null) return enemies.ToArray();

        for (int areaIndex = 0; areaIndex < areaDefinitions.Length; areaIndex++)
        {
            GameAreaDefinition area = areaDefinitions[areaIndex];
            if (area == null) continue;

            AddSoulEnemy(enemies, seenSoulIds, area.bossEnemy);
            if (area.possibleEnemies == null) continue;

            for (int i = 0; i < area.possibleEnemies.Length; i++)
            {
                AddSoulEnemy(enemies, seenSoulIds, area.possibleEnemies[i]);
            }
        }

        return enemies.ToArray();
    }

    private void AddSoulEnemy(List<EnemyConfig> target, HashSet<string> seenSoulIds, EnemyConfig enemy)
    {
        if (target == null || seenSoulIds == null || enemy == null) return;
        string soulId = EnemySoulUtility.GetSoulId(enemy);
        if (string.IsNullOrWhiteSpace(soulId) || !seenSoulIds.Add(soulId)) return;
        target.Add(enemy);
    }

    private void Update()
    {
        if (endlessDungeon != null) endlessDungeon.Update(Time.deltaTime);
        if (shopPanel != null) shopPanel.UpdateTimer(Time.deltaTime);
        if (invenstoryPanel != null) invenstoryPanel.RefreshLiveVisuals();
        if (soulPanel != null) soulPanel.RefreshLiveVisuals();
        if (skillGachaPanel != null) skillGachaPanel.RefreshLiveVisuals();
        UpdateQuickUseButtonUI();
        achievementCheckTimer -= Time.unscaledDeltaTime;
        if (achievementCheckTimer <= 0f)
        {
            achievementCheckTimer = 0.25f;
            CheckAchievementUnlockPopups();
        }
        TryShowQueuedStoryPanels();

        if (respawnCooldown > 0f) { 
            respawnCooldown -= Time.deltaTime; 
            SafeUI(() => {
                if (combatPanelRefs.playerDeadOverlay != null) combatPanelRefs.playerDeadOverlay.SetActive(true); 
                if (combatPanelRefs.playerDeadTimerText != null) combatPanelRefs.playerDeadTimerText.text = $"{Mathf.CeilToInt(respawnCooldown)}"; 
            });
            if (respawnCooldown <= 0f) {
                respawnCooldown = 0f;
                isRecoveringAtBase = false;
                combat?.RevivePlayerAtBase("Revived at BASE.");
                UpdateRespawnLockUI(false);
                LogFlow("Respawn finished. Travel unlocked again.");
            }
        } else {
            SafeUI(() => { if (combatPanelRefs.playerDeadOverlay != null) combatPanelRefs.playerDeadOverlay.SetActive(false); });
        }

        bool shouldShowEnemyPanel = combat != null && combat.GetCurrentAreaDefinition() != null && combat.GetCurrentAreaDefinition().area != GameArea.Base;
        if (shouldShowEnemyPanel && combat.EnemySpawnTimer > 0f) {
            SafeUI(() => {
                if (combatPanelRefs.enemyDeadOverlay != null) combatPanelRefs.enemyDeadOverlay.SetActive(true); 
                if (combatPanelRefs.enemyDeadTimerText != null) combatPanelRefs.enemyDeadTimerText.text = $"{Mathf.CeilToInt(combat.EnemySpawnTimer)}"; 
            });
        } else {
            SafeUI(() => { if (combatPanelRefs.enemyDeadOverlay != null) combatPanelRefs.enemyDeadOverlay.SetActive(false); });
        }
    }

    private void RefreshSaveLoadUI() {
        LogFlow("Refreshing save/load UI.");
        savePanelFlow = SavePanelFlow.Story;
        SafeUI(() => {
            if (saveLoadRefs.slotTexts == null) return;
            for (int i = 0; i < 3; i++) {
                if (i >= saveLoadRefs.slotTexts.Length || saveLoadRefs.slotTexts[i] == null) continue;
                bool hasSave = SaveManager.Exists(i);
                if (hasSave) {
                    var data = SaveManager.Load(i);
                    string areaLine = string.IsNullOrWhiteSpace(data.lastAreaName) ? string.Empty : $"\n<size=70%>{data.lastAreaName}</size>";
                    saveLoadRefs.slotTexts[i].text = $"Slot {i+1}\n{BuildSaveSlotCharacterLine(data)}{areaLine}";
                }
                else { saveLoadRefs.slotTexts[i].text = $"Slot {i+1}\n[ Empty ]"; }
                if (saveLoadRefs.deleteButtons != null && i < saveLoadRefs.deleteButtons.Length && saveLoadRefs.deleteButtons[i] != null) saveLoadRefs.deleteButtons[i].gameObject.SetActive(hasSave);
            }
        });
    }

    private void RefreshEndlessSaveLoadUI()
    {
        LogFlow("Refreshing endless save/load UI.");
        savePanelFlow = SavePanelFlow.Endless;
        GameSceneUIStyler.SaveLoadRefs refs = GetEndlessSaveLoadRefs();
        if (refs == null) return;
        SafeUI(() => endlessDungeon?.RefreshSavePanel(refs));
    }

    private GameSceneUIStyler.SaveLoadRefs GetEndlessSaveLoadRefs()
    {
        return endlessSaveLoadRefs != null && endlessSaveLoadRefs.panelObject != null
            ? endlessSaveLoadRefs
            : saveLoadRefs;
    }

    private void OnSharedSaveSlotClicked(int slotIndex)
    {
        if (savePanelFlow == SavePanelFlow.Endless)
        {
            OnEndlessSlotClicked(slotIndex);
            return;
        }

        OnSlotClicked(slotIndex);
    }

    private void DeleteSharedSaveSlot(int slotIndex)
    {
        if (savePanelFlow == SavePanelFlow.Endless)
        {
            DeleteEndlessSlot(slotIndex);
            return;
        }

        LogFlow($"Delete save slot {slotIndex}.");
        SaveManager.Delete(slotIndex);
        PlayerPrefs.DeleteKey($"TutorialDone_Slot_{slotIndex}");
        PlayerPrefs.Save();
        RefreshSaveLoadUI();
    }

    private void OnEndlessSlotClicked(int slotIndex)
    {
        LogFlow($"Endless slot clicked: {slotIndex}.");
        pendingEndlessSlot = slotIndex;
        if (EndlessDungeonSaveManager.Exists(slotIndex))
        {
            EndlessDungeonSaveManager.SaveData data = EndlessDungeonSaveManager.Load(slotIndex);
            if (data != null && data.hasRun && data.activeRun)
            {
                endlessDungeon?.LoadRun(slotIndex);
                RefreshContextBGM();
                return;
            }
        }

        classSelectionFlow = ClassSelectionFlow.Endless;
        pendingClassIndex = -1;
        PrepareClassSelectionForNewCharacter();
        gameFlowView?.ShowClassSelection();
        RefreshContextBGM();
        RefreshClassSelectionUI(true);
        StartCoroutine(RefreshClassSelectionAfterPanelShown());
    }

    private void DeleteEndlessSlot(int slotIndex)
    {
        LogFlow($"Delete endless slot {slotIndex}.");
        endlessDungeon?.DeleteSlot(slotIndex);
        RefreshEndlessSaveLoadUI();
    }

    private void OnSlotClicked(int slotIndex) {
        LogFlow($"Slot clicked: {slotIndex}.");
        currentSaveSlot = slotIndex;
        if (SaveManager.Exists(slotIndex)) {
            LogFlow($"Existing save found in slot {slotIndex}. Loading game.");
            ResetAchievementToastState(true);
            achievementUnlockPopupsSuppressed = true;
            var data = SaveManager.Load(slotIndex);
            bool legacyTutorialCompleted = PlayerPrefs.GetInt($"TutorialDone_Slot_{slotIndex}", 0) == 1;
            if (legacyTutorialCompleted && !data.tutorialCompleted)
            {
                data.tutorialCompleted = true;
                SaveManager.Save(slotIndex, data);
            }
            CharacterClassConfig config = FindClassConfigByName(data.className);
            if (config == null)
            {
                Debug.LogError($"[GameFlow] Cannot load slot {slotIndex}: class config not found for '{data.className}'. Check availableClasses in GameFlowController.");
                UpdateUI($"Missing class config: {data.className}");
                achievementUnlockPopupsSuppressed = false;
                return;
            }

            combat.LoadFromSave(data, config);
            LoadAchievementProgressData(data);
            LoadStoryProgressData(data);
            currentPlayerName = ResolvePlayerName(data.playerName, data.className);
            tutorialCompletedForCurrentSlot = data.tutorialCompleted || legacyTutorialCompleted;
            StartGame(false);
            skilltreePanel?.LoadSavedData(data.skillTree, skillTreeWidth, skillTreeHeight, data.skillPoints); invenstoryPanel?.LoadSavedData(data.inventory, allItemsDatabase); invenstoryPanel?.LoadQuickUseAssignment(data.quickUseItemConfigName, allItemsDatabase); shopPanel?.LoadSavedData(data.shopStocks, allItemsDatabase); soulPanel?.LoadSavedData(data.equippedSoul); combat.AdjustPlayerHpAfterEquipmentChange(combat.GetEffectivePlayerMaxHP()); UpdateQuickUseButtonUI(); UpdateInfoPanelText();
            SyncKnownUnlockedAchievements(false);
            achievementUnlockPopupsSuppressed = false;
        } else {
            LogFlow($"Slot {slotIndex} is empty. Opening class selection.");
            ResetAchievementToastState(true);
            achievementUnlockPopupsSuppressed = true;
            ResetStoryProgressData();
            tutorialCompletedForCurrentSlot = false;
            pendingClassIndex = -1; 
            PrepareClassSelectionForNewCharacter();
            gameFlowView?.ShowClassSelection();
            RefreshContextBGM();
            RefreshClassSelectionUI(true);
            StartCoroutine(RefreshClassSelectionAfterPanelShown());
        }
    }

    private IEnumerator RefreshClassSelectionAfterPanelShown()
    {
        yield return null;
        DisableClassSelectionBlockingRaycasts();
        RefreshClassSelectionUI(false);
    }

    private void DisableClassSelectionBlockingRaycasts()
    {
        if (classSelectionRefs.classDescriptionText != null)
        {
            classSelectionRefs.classDescriptionText.raycastTarget = false;

            Image descriptionBackground = classSelectionRefs.classDescriptionText.transform.parent != null
                ? classSelectionRefs.classDescriptionText.transform.parent.GetComponent<Image>()
                : null;

            if (descriptionBackground != null)
            {
                descriptionBackground.raycastTarget = false;
                LogFlow("Disabled class description background raycast target.");
            }
        }

        if (classSelectionRefs.classButtons != null)
        {
            for (int i = 0; i < classSelectionRefs.classButtons.Length; i++)
            {
                Button classButton = classSelectionRefs.classButtons[i];
                if (classButton == null) continue;

                Image classImage = classButton.GetComponent<Image>();
                if (classImage != null) classImage.raycastTarget = true;
            }
        }
    }

    private void CacheClassIconFallbacksFromButtons()
    {
        if (classSelectionRefs.classButtons == null || classSelectionRefs.classButtons.Length == 0) return;

        if (classIconFallbacks == null || classIconFallbacks.Length < classSelectionRefs.classButtons.Length)
        {
            classIconFallbacks = new Sprite[classSelectionRefs.classButtons.Length];
        }

        for (int i = 0; i < classSelectionRefs.classButtons.Length; i++)
        {
            Sprite buttonSprite = GetButtonSprite(classSelectionRefs.classButtons[i]);
            if (buttonSprite != null)
            {
                classIconFallbacks[i] = buttonSprite;
            }
        }
    }

    private Sprite GetButtonSprite(Button button)
    {
        if (button == null) return null;

        Image targetImage = button.targetGraphic as Image;
        if (targetImage != null && targetImage.sprite != null) return targetImage.sprite;

        Image rootImage = button.GetComponent<Image>();
        if (rootImage != null && rootImage.sprite != null) return rootImage.sprite;

        Image[] childImages = button.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < childImages.Length; i++)
        {
            if (childImages[i] != null && childImages[i].sprite != null) return childImages[i].sprite;
        }

        return null;
    }

    private void SyncClassButtonIconsFromConfigs(string context)
    {
        if (classSelectionRefs.classButtons == null || classSelectionRefs.classButtons.Length == 0) return;
        if (availableClasses == null || availableClasses.Length == 0) return;

        for (int i = 0; i < classSelectionRefs.classButtons.Length; i++)
        {
            if (!TryGetClassConfig(i, out CharacterClassConfig config) || config == null || config.classIcon == null) continue;
            if (ApplySpriteToButton(classSelectionRefs.classButtons[i], config.classIcon))
            {
                LogFlow($"Synced class button icon from config. Context={context}, index={i}, class={config.className}, sprite={config.classIcon.name}.");
            }
        }
    }

    private bool ApplySpriteToButton(Button button, Sprite sprite)
    {
        if (button == null || sprite == null) return false;

        Image targetImage = button.targetGraphic as Image;
        if (targetImage != null)
        {
            if (targetImage.sprite == sprite) return false;
            targetImage.sprite = sprite;
            return true;
        }

        Image rootImage = button.GetComponent<Image>();
        if (rootImage != null)
        {
            if (rootImage.sprite == sprite) return false;
            rootImage.sprite = sprite;
            return true;
        }

        return false;
    }

    private void ApplyClassIconFallbacks(CharacterClassConfig[] configs, string context)
    {
        if (configs == null || configs.Length == 0) return;

        CacheClassIconFallbacksFromButtons();

        for (int i = 0; i < configs.Length; i++)
        {
            CharacterClassConfig config = configs[i];
            if (config == null || config.classIcon != null) continue;

            Sprite fallbackIcon = GetClassIconFallback(config.className, i);
            if (fallbackIcon != null)
            {
                config.classIcon = fallbackIcon;
                LogFlow($"Class icon fallback applied. Context={context}, class={config.className}, sprite={fallbackIcon.name}.");
            }
        }
    }

    private Sprite GetClassIconFallback(string className, int preferredIndex)
    {
        if (classIconFallbacks == null || classIconFallbacks.Length == 0) return null;

        if (preferredIndex >= 0 && preferredIndex < classIconFallbacks.Length && classIconFallbacks[preferredIndex] != null)
        {
            return classIconFallbacks[preferredIndex];
        }

        int classIndex = GetPreferredClassIndex(className);
        if (classIndex >= 0 && classIndex < classIconFallbacks.Length)
        {
            return classIconFallbacks[classIndex];
        }

        return null;
    }

    private int GetPreferredClassIndex(string className)
    {
        string normalizedClassName = NormalizeClassName(className);
        string lastNormalizedName = string.Empty;
        int uniqueIndex = 0;

        for (int i = 0; i < PreferredClassOrder.Length; i++)
        {
            string preferredName = NormalizeClassName(PreferredClassOrder[i]);
            if (preferredName == lastNormalizedName) continue;

            if (string.Equals(preferredName, normalizedClassName, StringComparison.OrdinalIgnoreCase))
            {
                return uniqueIndex;
            }

            lastNormalizedName = preferredName;
            uniqueIndex++;
        }

        return -1;
    }

    private bool HasMissingClassRefs()
    {
        if (availableClasses == null || availableClasses.Length == 0) return true;

        for (int i = 0; i < availableClasses.Length; i++)
        {
            if (availableClasses[i] == null) return true;
        }

        return false;
    }

    private void EnsureAvailableClasses(string context)
    {
        if (!HasMissingClassRefs()) return;
        if (attemptedClassResourceFallback) return;

        attemptedClassResourceFallback = true;
        CharacterClassConfig[] loadedClasses = Resources.LoadAll<CharacterClassConfig>(ClassResourcesPath);
        CharacterClassConfig[] builtInClasses = CreateBuiltInClassConfigs();
        CharacterClassConfig[] orderedLoadedClasses = loadedClasses != null && loadedClasses.Length > 0
            ? OrderClassConfigs(loadedClasses)
            : Array.Empty<CharacterClassConfig>();

        int existingLength = availableClasses != null ? availableClasses.Length : 0;
        int targetLength = Math.Max(existingLength, Math.Max(orderedLoadedClasses.Length, builtInClasses.Length));
        CharacterClassConfig[] mergedClasses = new CharacterClassConfig[targetLength];

        for (int i = 0; i < targetLength; i++)
        {
            CharacterClassConfig existingClass = i < existingLength ? availableClasses[i] : null;
            CharacterClassConfig resourceClass = i < orderedLoadedClasses.Length ? orderedLoadedClasses[i] : null;
            CharacterClassConfig builtInClass = i < builtInClasses.Length ? builtInClasses[i] : null;
            mergedClasses[i] = existingClass != null ? existingClass : resourceClass != null ? resourceClass : builtInClass;
        }

        availableClasses = mergedClasses;
        ApplyClassIconFallbacks(availableClasses, context);
        DecorateAllUpgradeOptions();
        LogFlow($"Class config fallback loaded. Context={context}, resources={orderedLoadedClasses.Length}, builtIn={builtInClasses.Length}, classes={BuildClassListForLog(availableClasses)}.");
    }

    private void DecorateAllUpgradeOptions()
    {
        if (availableClasses == null) return;
        for (int i = 0; i < availableClasses.Length; i++)
        {
            if (availableClasses[i] == null) continue;
            DecorateUpgradeOptions(availableClasses[i].levelUpOptions);
        }
    }

    private void DecorateUpgradeOptions(UpgradeOption[] options)
    {
        if (options == null) return;
        for (int i = 0; i < options.Length; i++)
        {
            DecorateUpgradeOption(options[i]);
        }
    }

    private void DecorateUpgradeOption(UpgradeOption option)
    {
        UpgradeOptionMetadata.Decorate(option);
    }

    private CharacterClassConfig[] CreateBuiltInClassConfigs()
    {
        return new[]
        {
            CreateBuiltInClass(
                "RANGER",
                "High speed and high double attack chance. Legend level-up passive: When dodging, 15% chance to fire a critical countershot.",
                10f, 1.2f, 0f, 0.45f, 3.2f, 0.07f, 1.7f, 0.12f, 0.09f, 0.95f, 0.03f,
                new[]
                {
                    Upgrade(StatUpgradeType.Attack, 1f, 12f),
                    Upgrade(StatUpgradeType.MaxHP, 1f, 10f),
                    Upgrade(StatUpgradeType.Armor, 1f, 8f),
                    Upgrade(StatUpgradeType.ArmorPenetration, 0.18f, 8f),
                    Upgrade(StatUpgradeType.CritChance, 0.03f, 5f),
                    Upgrade(StatUpgradeType.CritDamage, 0.01f, 5f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.04f, 8f),
                    Upgrade(StatUpgradeType.DodgeRate, 0.05f, 5f),
                    Upgrade(StatUpgradeType.EffectResistance, 0.04f, 4f),
                    Upgrade(StatUpgradeType.Attack, 2f, 2f),
                    Upgrade(StatUpgradeType.MaxHP, 3f, 1f),
                    Upgrade(StatUpgradeType.CritChance, 0.05f, 2f),
                    Upgrade(StatUpgradeType.CritDamage, 0.02f, 2f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.08f, 3f),
                    Upgrade(StatUpgradeType.Accuracy, 0.03f, 11f),
                    Upgrade(StatUpgradeType.Speed, 0.06f, 14f),
                    Upgrade(StatUpgradeType.Speed, 0.12f, 3f),
                    SpecialPoolUpgrade("RANGER_TREASURE_HUNTER", "Treasure Hunter", "Rare trait: Gain 20% more gold from enemy rewards.", UpgradeRarity.Rare, 2.4f),
                    SpecialPoolUpgrade("RANGER_EVASIVE_SHOT", "Evasive Shot", "Epic trait: After dodging, your next attack gains +35% crit chance and +35% crit damage.", UpgradeRarity.Epic, 1.15f)
                },
                new[]
                {
                    SkillNode(StatUpgradeType.Speed, 0.3f, 12),
                    SkillNode(StatUpgradeType.DoubleAttackRate, 0.12f, 12),
                    SkillNode(StatUpgradeType.Accuracy, 0.06f, 8),
                    SkillNode(StatUpgradeType.ArmorPenetration, 0.12f, 8)
                }),
            CreateBuiltInClass(
                "TANKER",
                "High HP and armor, but slow and less accurate. Legend level-up passive: Regenerate 1% max HP per second and gain an 8% chance to reflect 10% of damage taken.",
                20f, 1.25f, 3.5f, 0.1f, 0.85f, 0.03f, 1.3f, 0.01f, 0.02f, 0.9f, 0.1f,
                new[]
                {
                    Upgrade(StatUpgradeType.Attack, 1f, 10f),
                    Upgrade(StatUpgradeType.MaxHP, 1f, 13f),
                    Upgrade(StatUpgradeType.Armor, 1f, 13f),
                    Upgrade(StatUpgradeType.ArmorPenetration, 0.12f, 5f),
                    Upgrade(StatUpgradeType.CritChance, 0.03f, 3f),
                    Upgrade(StatUpgradeType.CritDamage, 0.01f, 3f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.03f, 3f),
                    Upgrade(StatUpgradeType.DodgeRate, 0.05f, 3f),
                    Upgrade(StatUpgradeType.EffectResistance, 0.06f, 8f),
                    Upgrade(StatUpgradeType.Attack, 2f, 2f),
                    Upgrade(StatUpgradeType.MaxHP, 3f, 4f),
                    Upgrade(StatUpgradeType.CritChance, 0.05f, 1f),
                    Upgrade(StatUpgradeType.CritDamage, 0.02f, 1f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.06f, 1f),
                    Upgrade(StatUpgradeType.Accuracy, 0.04f, 11f),
                    Upgrade(StatUpgradeType.Speed, 0.08f, 13f),
                    Upgrade(StatUpgradeType.Speed, 0.15f, 3f),
                    SpecialPoolUpgrade("TANKER_FORTRESS_HEART", "Fortress Heart", "Rare trait: Regenerate 0.4% max HP/s and gain +15% effect resistance.", UpgradeRarity.Rare, 2.5f),
                    SpecialPoolUpgrade("TANKER_LAST_STAND", "Last Stand", "Epic trait: While below 40% HP, gain +3 Armor and +0.8 Speed.", UpgradeRarity.Epic, 1.2f)
                },
                new[]
                {
                    SkillNode(StatUpgradeType.Armor, 1.5f, 12),
                    SkillNode(StatUpgradeType.MaxHP, 2f, 12),
                    SkillNode(StatUpgradeType.EffectResistance, 0.05f, 8),
                    SkillNode(StatUpgradeType.Attack, 0.75f, 8)
                }),
            CreateBuiltInClass(
                "WARRIOR",
                "Balanced fighter with strong attack and stable defenses. Legend level-up passive: Attacks have a 6% chance to stun the enemy.",
                16f, 2.4f, 1.2f, 0.3f, 1.2f, 0.06f, 1.5f, 0.03f, 0.03f, 0.92f, 0.05f,
                new[]
                {
                    Upgrade(StatUpgradeType.Attack, 1.2f, 14f),
                    Upgrade(StatUpgradeType.MaxHP, 1f, 11f),
                    Upgrade(StatUpgradeType.Armor, 1f, 9f),
                    Upgrade(StatUpgradeType.ArmorPenetration, 0.16f, 7f),
                    Upgrade(StatUpgradeType.CritChance, 0.03f, 5f),
                    Upgrade(StatUpgradeType.CritDamage, 0.02f, 5f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.03f, 4f),
                    Upgrade(StatUpgradeType.DodgeRate, 0.05f, 3f),
                    Upgrade(StatUpgradeType.EffectResistance, 0.04f, 5f),
                    Upgrade(StatUpgradeType.Attack, 2.5f, 3f),
                    Upgrade(StatUpgradeType.MaxHP, 3f, 2f),
                    Upgrade(StatUpgradeType.CritChance, 0.05f, 2f),
                    Upgrade(StatUpgradeType.CritDamage, 0.03f, 2f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.06f, 1f),
                    Upgrade(StatUpgradeType.Accuracy, 0.03f, 11f),
                    Upgrade(StatUpgradeType.Speed, 0.06f, 12f),
                    Upgrade(StatUpgradeType.Speed, 0.12f, 2f),
                    SpecialPoolUpgrade("WARRIOR_SPOILS_OF_WAR", "Spoils of War", "Rare trait: Gain 20% more gold and killing an enemy grants +2 ATK for 8s.", UpgradeRarity.Rare, 2.35f),
                    SpecialPoolUpgrade("WARRIOR_BREAKER", "Breaker", "Epic trait: Gain +0.75 Armor Penetration and deal 15% more damage to armored enemies.", UpgradeRarity.Epic, 1.15f)
                },
                new[]
                {
                    SkillNode(StatUpgradeType.Attack, 1.5f, 12),
                    SkillNode(StatUpgradeType.MaxHP, 1.5f, 12),
                    SkillNode(StatUpgradeType.ArmorPenetration, 0.12f, 8),
                    SkillNode(StatUpgradeType.Accuracy, 0.08f, 8)
                }),
            CreateBuiltInClass(
                "ASSASSIN",
                "High crit damage and crit chance, fragile but lethal. Legend level-up passive: Critical hits recover 5% of missing HP and gold rewards are 25% higher.",
                11f, 1.2f, 0f, 0.55f, 2.3f, 0.1f, 2.1f, 0.06f, 0.06f, 0.97f, 0.02f,
                new[]
                {
                    Upgrade(StatUpgradeType.Attack, 1.1f, 11f),
                    Upgrade(StatUpgradeType.MaxHP, 1f, 8f),
                    Upgrade(StatUpgradeType.Armor, 1f, 6f),
                    Upgrade(StatUpgradeType.ArmorPenetration, 0.22f, 9f),
                    Upgrade(StatUpgradeType.CritChance, 0.04f, 8f),
                    Upgrade(StatUpgradeType.CritDamage, 0.02f, 8f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.04f, 6f),
                    Upgrade(StatUpgradeType.DodgeRate, 0.06f, 5f),
                    Upgrade(StatUpgradeType.EffectResistance, 0.03f, 4f),
                    Upgrade(StatUpgradeType.Attack, 2.2f, 2f),
                    Upgrade(StatUpgradeType.MaxHP, 3f, 1f),
                    Upgrade(StatUpgradeType.CritChance, 0.06f, 2f),
                    Upgrade(StatUpgradeType.CritDamage, 0.04f, 2f),
                    Upgrade(StatUpgradeType.DoubleAttackRate, 0.08f, 2f),
                    Upgrade(StatUpgradeType.Accuracy, 0.03f, 10f),
                    Upgrade(StatUpgradeType.Speed, 0.07f, 14f),
                    Upgrade(StatUpgradeType.Speed, 0.14f, 2f),
                    SpecialPoolUpgrade("ASSASSIN_SHADOW_LOOT", "Shadow Loot", "Rare trait: Gain 20% more gold from enemy rewards.", UpgradeRarity.Rare, 2.2f),
                    SpecialPoolUpgrade("ASSASSIN_FATAL_PRECISION", "Fatal Precision", "Epic trait: Gain +1 Armor Penetration and critical hits deal 25% more damage to enemies below 35% HP.", UpgradeRarity.Epic, 1.05f)
                },
                new[]
                {
                    SkillNode(StatUpgradeType.CritChance, 0.06f, 12),
                    SkillNode(StatUpgradeType.CritDamage, 0.4f, 12),
                    SkillNode(StatUpgradeType.Speed, 0.2f, 8),
                    SkillNode(StatUpgradeType.ArmorPenetration, 0.14f, 8)
                })
        };
    }

    private CharacterClassConfig CreateBuiltInClass(
        string className,
        string description,
        float maxHp,
        float attack,
        float armor,
        float armorPenetration,
        float speed,
        float critChance,
        float critDamage,
        float doubleAttackRate,
        float dodgeRate,
        float accuracy,
        float effectResistance,
        UpgradeOption[] levelUpOptions,
        SkillNodeConfig[] skillTreeConfig)
    {
        CharacterClassConfig config = ScriptableObject.CreateInstance<CharacterClassConfig>();
        config.hideFlags = HideFlags.DontSave;
        config.className = className;
        config.description = description;
        config.initialMaxHP = maxHp;
        config.initialAttack = attack;
        config.initialArmor = armor;
        config.initialArmorPenetration = armorPenetration;
        config.initialSpeed = speed;
        config.initialCritChance = critChance;
        config.initialCritDamage = critDamage;
        config.initialDoubleAttackRate = doubleAttackRate;
        config.initialDodgeRate = dodgeRate;
        config.initialAccuracy = accuracy;
        config.initialEffectResistance = effectResistance;
        config.levelUpOptions = levelUpOptions;
        config.skillTreeConfig = skillTreeConfig;
        return config;
    }

    private UpgradeOption Upgrade(StatUpgradeType statType, float amount, float weight)
    {
        return new UpgradeOption { statType = statType, amount = amount, weight = weight };
    }

    private UpgradeOption SpecialPoolUpgrade(string specialId, string displayName, string description, UpgradeRarity rarity, float weight)
    {
        return new UpgradeOption
        {
            statType = StatUpgradeType.Attack,
            amount = 0f,
            weight = weight,
            rarity = rarity,
            specialId = specialId,
            displayName = displayName,
            description = description
        };
    }

    private SkillNodeConfig SkillNode(StatUpgradeType statType, float amount, int weight)
    {
        return new SkillNodeConfig { statType = statType, amount = amount, weight = weight };
    }

    private CharacterClassConfig[] OrderClassConfigs(CharacterClassConfig[] configs)
    {
        List<CharacterClassConfig> orderedClasses = new List<CharacterClassConfig>();

        for (int i = 0; i < PreferredClassOrder.Length; i++)
        {
            CharacterClassConfig matchingClass = FindClassInArray(configs, PreferredClassOrder[i]);
            if (matchingClass != null && !orderedClasses.Contains(matchingClass))
            {
                orderedClasses.Add(matchingClass);
            }
        }

        for (int i = 0; i < configs.Length; i++)
        {
            if (configs[i] != null && !orderedClasses.Contains(configs[i]))
            {
                orderedClasses.Add(configs[i]);
            }
        }

        return orderedClasses.ToArray();
    }

    private CharacterClassConfig FindClassInArray(CharacterClassConfig[] configs, string className)
    {
        if (configs == null || string.IsNullOrWhiteSpace(className)) return null;

        string normalizedName = NormalizeClassName(className);
        for (int i = 0; i < configs.Length; i++)
        {
            CharacterClassConfig config = configs[i];
            if (config == null) continue;

            if (string.Equals(NormalizeClassName(config.className), normalizedName, StringComparison.OrdinalIgnoreCase))
            {
                return config;
            }
        }

        return null;
    }

    private string NormalizeClassName(string className)
    {
        if (string.IsNullOrWhiteSpace(className)) return string.Empty;

        string normalizedName = className.Trim().ToUpperInvariant();
        return normalizedName == "ASSASIN" ? "ASSASSIN" : normalizedName;
    }

    private string BuildClassListForLog(CharacterClassConfig[] configs)
    {
        if (configs == null || configs.Length == 0) return "none";

        List<string> names = new List<string>();
        for (int i = 0; i < configs.Length; i++)
        {
            names.Add(configs[i] != null ? configs[i].className : "NULL");
        }

        return string.Join(", ", names);
    }

    private CharacterClassConfig FindClassConfigByName(string className)
    {
        EnsureAvailableClasses("FindClassConfigByName");
        if (availableClasses == null || string.IsNullOrWhiteSpace(className)) return null;

        string normalizedName = NormalizeClassName(className);
        return Array.Find(availableClasses, c => c != null && string.Equals(NormalizeClassName(c.className), normalizedName, StringComparison.OrdinalIgnoreCase));
    }

    private bool TryGetClassConfig(int classIndex, out CharacterClassConfig config)
    {
        EnsureAvailableClasses("TryGetClassConfig");
        config = null;
        if (availableClasses == null || classIndex < 0 || classIndex >= availableClasses.Length) return false;

        config = availableClasses[classIndex];
        return config != null;
    }

    private void RefreshClassSelectionUI(bool resetPreview)
    {
        EnsureAvailableClasses("RefreshClassSelectionUI");
        SyncClassButtonIconsFromConfigs("RefreshClassSelectionUI");
        SafeUI(() => {
            if (classSelectionRefs.classButtons != null)
            {
                for (int i = 0; i < classSelectionRefs.classButtons.Length; i++)
                {
                    Button classButton = classSelectionRefs.classButtons[i];
                    if (classButton == null) continue;

                    bool hasClass = TryGetClassConfig(i, out CharacterClassConfig config);
                    classButton.interactable = true;
                    if (classButton.targetGraphic != null) classButton.targetGraphic.color = Color.white;
                    SetClassButtonLabel(classButton, hasClass ? config.className : "EMPTY");
                    ConfigureClassButtonTooltip(classButton, hasClass ? config : null);
                    LogFlow($"Class button {i}: interactable={classButton.interactable}, class={(hasClass ? config.className : "MISSING")}, availableCount={(availableClasses != null ? availableClasses.Length : 0)}.");
                }
            }

            if (!resetPreview)
            {
                RefreshClassConfirmState();
                return;
            }

            if (classSelectionRefs.classDescriptionText != null)
            {
                classSelectionRefs.classDescriptionText.text = "Select a class to view description.";
            }

            RefreshClassConfirmState();
        });
    }

    private void SetClassButtonLabel(Button button, string label)
    {
        if (button == null) return;

        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
        if (text != null) text.text = label;
    }

    private void ConfigureClassButtonTooltip(Button button, CharacterClassConfig config)
    {
        if (button == null) return;

        Graphic graphic = button.targetGraphic != null ? button.targetGraphic : button.GetComponent<Graphic>();
        if (graphic != null) graphic.raycastTarget = true;

        HoverTooltipTarget tooltip = button.gameObject.GetComponent<HoverTooltipTarget>() ?? button.gameObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() => config != null
            ? BuildClassTooltip(config)
            : new TooltipContent("Empty Class Slot", "No class is assigned here."));
    }

    private string BuildClassPreviewText(CharacterClassConfig config)
    {
        if (config == null) return "Missing class config.";

        CombatSkillDefinition skill = CombatSkillUtility.ResolveClassExclusive(config);
        List<string> lines = new List<string>
        {
            config.className,
            $"HP {GameTextFormatter.FormatWholeNonZero(config.initialMaxHP)} | ATK {GameTextFormatter.FormatWholeNonZero(config.initialAttack)} | DEF {GameTextFormatter.FormatWholeNonZero(config.initialArmor)}",
            $"SPD {GameTextFormatter.FormatWholeNonZero(config.initialSpeed)} | CRT {Mathf.RoundToInt(config.initialCritChance * 100f)}% | DOUBLE {Mathf.RoundToInt(config.initialDoubleAttackRate * 100f)}%",
            $"Skill: {CombatSkillUtility.ResolveName(skill)}"
        };

        return string.Join("\n", lines);
    }

    private TooltipContent BuildClassTooltip(CharacterClassConfig config)
    {
        if (config == null) return default;

        CombatSkillDefinition skill = CombatSkillUtility.ResolveClassExclusive(config);
        List<string> lines = new List<string>();

        if (!string.IsNullOrWhiteSpace(config.description)) lines.Add(config.description.Trim());
        lines.Add($"HP {GameTextFormatter.FormatWholeNonZero(config.initialMaxHP)} | ATK {GameTextFormatter.FormatWholeNonZero(config.initialAttack)} | DEF {GameTextFormatter.FormatWholeNonZero(config.initialArmor)} | PEN {GameTextFormatter.FormatWholeNonZero(config.initialArmorPenetration)}");
        lines.Add($"SPD {GameTextFormatter.FormatWholeNonZero(config.initialSpeed)} | CRT {Mathf.RoundToInt(config.initialCritChance * 100f)}% | CDMG {Mathf.RoundToInt(config.initialCritDamage * 100f)}% | DOUBLE {Mathf.RoundToInt(config.initialDoubleAttackRate * 100f)}%");
        lines.Add($"DODGE {Mathf.RoundToInt(config.initialDodgeRate * 100f)}% | ACC {Mathf.RoundToInt(config.initialAccuracy * 100f)}% | RES {Mathf.RoundToInt(config.initialEffectResistance * 100f)}%");
        if (skill != null)
        {
            lines.Add(string.Empty);
            lines.Add($"Class Skill: {CombatSkillUtility.ResolveName(skill)}");
            lines.Add(CombatSkillUtility.Describe(skill));
        }

        return new TooltipContent(config.className, string.Join("\n", lines));
    }

    private void PreviewClass(int classIndex)
    {
        LogFlow($"Class button clicked: index={classIndex}.");
        if (!TryGetClassConfig(classIndex, out CharacterClassConfig config))
        {
            Debug.LogWarning($"[GameFlow] Preview class failed. Missing config at index {classIndex}.");
            SafeUI(() => {
                if (classSelectionRefs.classDescriptionText != null)
                {
                    classSelectionRefs.classDescriptionText.text = $"Class config missing at index {classIndex}.\nCheck GameFlowController > Available Classes or Resources/{ClassResourcesPath}.";
                }

                if (classSelectionRefs.confirmButton != null) classSelectionRefs.confirmButton.interactable = false;
            });
            return;
        }

        pendingClassIndex = classIndex;
        LogFlow($"Preview class: {config.className} (index {classIndex}).");
        SafeUI(() => {
            if (classSelectionRefs.classDescriptionText != null) classSelectionRefs.classDescriptionText.text = BuildClassPreviewText(config);
            RefreshClassConfirmState();
        });
    }

    private void ConfirmClassSelection()
    {
        if (!TryGetClassConfig(pendingClassIndex, out CharacterClassConfig selectedClass))
        {
            Debug.LogWarning($"[GameFlow] Confirm class failed. pendingClassIndex={pendingClassIndex}.");
            return;
        }

        if (HasPlayerNameInput() && string.IsNullOrEmpty(CleanPlayerName(GetPlayerNameInputText())))
        {
            SafeUI(() => {
                if (classSelectionRefs.classDescriptionText != null)
                {
                    classSelectionRefs.classDescriptionText.text = "Enter your character name before starting.";
                }

                RefreshClassConfirmState();
            });
            return;
        }

        currentPlayerName = ResolvePlayerName(GetPlayerNameInputText(), DefaultPlayerName);
        SetPlayerNameInputText(currentPlayerName);

        if (classSelectionFlow == ClassSelectionFlow.Endless)
        {
            LogFlow($"Confirm endless class selection: {selectedClass.className}. PlayerName={currentPlayerName}.");
            endlessDungeon?.StartNewRun(pendingEndlessSlot, selectedClass, currentPlayerName);
            classSelectionFlow = ClassSelectionFlow.Story;
            pendingEndlessSlot = -1;
            RefreshContextBGM();
            return;
        }

        LogFlow($"Confirm class selection: {selectedClass.className}. PlayerName={currentPlayerName}.");
        ResetAchievementToastState(true);
        ResetAchievementProgressData();
        ResetStoryProgressData();
        achievementUnlockPopupsSuppressed = false;
        combat.SetupFromClass(selectedClass, startingGold);
        StartGame(true);
        SaveCurrentGame(selectedClass.className);
    }

    private void BackFromClassSelection()
    {
        LogFlow("Back from class selection.");
        pendingClassIndex = -1;
        if (classSelectionFlow == ClassSelectionFlow.Endless)
        {
            pendingEndlessSlot = -1;
            classSelectionFlow = ClassSelectionFlow.Story;
            RefreshEndlessSaveLoadUI();
            gameFlowView?.ShowEndlessSave();
        }
        else
        {
            gameFlowView?.ShowSaveLoad();
        }

        RefreshContextBGM();
    }

    public void SaveCurrentGame(string className)
    {
        if (combat == null) return;

        LogFlow($"Saving game. Slot={currentSaveSlot}, Class={className}, Level={combat.PlayerLevel}, Gold={combat.Coins}.");
        SaveManager.SaveData data = new SaveManager.SaveData {
            className = className,
            playerName = GetCurrentPlayerDisplayName(),
            level = combat.PlayerLevel,
            exp = combat.PlayerExp,
            gold = combat.Coins,
            currentHp = combat.PlayerHP,
            lastAreaIndex = combat.CurrentAreaIndex,
            lastAreaName = combat.GetCurrentAreaDefinition()?.displayName ?? string.Empty,
            tutorialCompleted = tutorialCompletedForCurrentSlot || tutorialStep >= 4,
            killedUniqueEnemies = new List<string>(combat.KilledUniqueEnemies),
            enemyKillCounts = combat.GetSavedEnemyKillCounts(),
            shopStocks = shopPanel != null ? shopPanel.GetSavedData() : new List<SaveManager.SavedShopStock>(),
            inventory = invenstoryPanel != null ? invenstoryPanel.GetSavedData() : new List<SaveManager.SavedItemData>(),
            quickUseItemConfigName = invenstoryPanel != null ? invenstoryPanel.GetQuickUseConfigName() : string.Empty,
            equippedSoul = soulPanel != null ? soulPanel.GetSavedData() : new SavedSoulData(),
            unlockedSoulIds = combat != null ? combat.GetSavedUnlockedSoulIds() : new List<SavedUnlockedSoulData>(),
            activeSkillLoadout = combat != null ? combat.GetSavedSkillLoadout() : new SavedSkillLoadoutData(),
            skillPoints = skilltreePanel != null ? skilltreePanel.Points : 0,
            skillTree = skilltreePanel != null ? skilltreePanel.GetSavedData() : new List<SaveManager.SavedSkillNode>()
        };

        combat.WriteBaseStatsToSave(data);
        WriteAchievementProgressToSave(data);
        WriteStoryProgressToSave(data);
        SaveManager.Save(currentSaveSlot, data);
    }

    private void ResetAchievementProgressData()
    {
        achievementPerfectStrikes = 0;
        achievementSkillTreePointsEarned = 0;
        achievementPlayerDeaths = 0;
        achievementShopPurchases = 0;
        achievementRareItemsReceived = 0;
        achievementEpicItemsReceived = 0;
        achievementAncientItemsReceived = 0;
        achievementMythicItemsReceived = 0;
    }

    private void LoadAchievementProgressData(SaveManager.SaveData data)
    {
        ResetAchievementProgressData();
        if (data == null) return;

        achievementPerfectStrikes = Mathf.Max(0, data.achievementPerfectStrikes);
        achievementSkillTreePointsEarned = Mathf.Max(0, data.achievementSkillTreePointsEarned);
        achievementPlayerDeaths = Mathf.Max(0, data.achievementPlayerDeaths);
        achievementShopPurchases = Mathf.Max(0, data.achievementShopPurchases);
        achievementRareItemsReceived = Mathf.Max(0, data.achievementRareItemsReceived);
        achievementEpicItemsReceived = Mathf.Max(0, data.achievementEpicItemsReceived);
        achievementAncientItemsReceived = Mathf.Max(0, data.achievementAncientItemsReceived);
        achievementMythicItemsReceived = Mathf.Max(0, data.achievementMythicItemsReceived);

        if (achievementSkillTreePointsEarned == 0 && data.skillPoints > 0)
        {
            achievementSkillTreePointsEarned = data.skillPoints;
        }

        ApplySavedInventoryRarityFallback(data.inventory);
    }

    private void WriteAchievementProgressToSave(SaveManager.SaveData data)
    {
        if (data == null) return;

        data.achievementPerfectStrikes = achievementPerfectStrikes;
        data.achievementSkillTreePointsEarned = achievementSkillTreePointsEarned;
        data.achievementPlayerDeaths = achievementPlayerDeaths;
        data.achievementShopPurchases = achievementShopPurchases;
        data.achievementRareItemsReceived = achievementRareItemsReceived;
        data.achievementEpicItemsReceived = achievementEpicItemsReceived;
        data.achievementAncientItemsReceived = achievementAncientItemsReceived;
        data.achievementMythicItemsReceived = achievementMythicItemsReceived;
    }

    private void RecordPerfectStrike()
    {
        achievementPerfectStrikes++;
        CheckAchievementUnlockPopups();
    }

    private void RecordSkillTreePointsEarned(int amount)
    {
        if (amount <= 0) return;

        skilltreePanel?.AddPoints(amount);
        achievementSkillTreePointsEarned += amount;
        CheckAchievementUnlockPopups();
    }

    private void RecordPlayerDeath()
    {
        achievementPlayerDeaths++;
        CheckAchievementUnlockPopups();
    }

    private void RecordShopPurchase()
    {
        achievementShopPurchases++;
        CheckAchievementUnlockPopups();
    }

    private void HandleShopPurchase(EquipmentItem item)
    {
        RecordShopPurchase();
        AddReceivedItemToInventory(item);
    }

    private void AddReceivedItemToInventory(EquipmentItem item)
    {
        if (item == null) return;

        invenstoryPanel?.AddItem(item);
        RecordReceivedItem(item);
    }

    private void RecordReceivedItem(EquipmentItem item)
    {
        if (item == null) return;

        ItemRarity rarity = item.config != null ? item.config.rarity : item.rarity;
        switch (rarity)
        {
            case ItemRarity.Rare:
                achievementRareItemsReceived++;
                break;
            case ItemRarity.Epic:
                achievementEpicItemsReceived++;
                break;
            case ItemRarity.Ancient:
                achievementAncientItemsReceived++;
                break;
            case ItemRarity.Mythic:
                achievementMythicItemsReceived++;
                break;
        }

        CheckAchievementUnlockPopups();
    }

    private void ApplySavedInventoryRarityFallback(List<SaveManager.SavedItemData> savedItems)
    {
        if (savedItems == null || allItemsDatabase == null) return;

        for (int i = 0; i < savedItems.Count; i++)
        {
            SaveManager.SavedItemData savedItem = savedItems[i];
            if (savedItem == null || string.IsNullOrWhiteSpace(savedItem.configName)) continue;

            ItemConfig config = Array.Find(allItemsDatabase, item => item != null && string.Equals(item.itemName, savedItem.configName, StringComparison.OrdinalIgnoreCase));
            if (config == null) continue;

            int quantity = Mathf.Max(1, savedItem.quantity);
            switch (config.rarity)
            {
                case ItemRarity.Rare:
                    achievementRareItemsReceived = Mathf.Max(achievementRareItemsReceived, quantity);
                    break;
                case ItemRarity.Epic:
                    achievementEpicItemsReceived = Mathf.Max(achievementEpicItemsReceived, quantity);
                    break;
                case ItemRarity.Ancient:
                    achievementAncientItemsReceived = Mathf.Max(achievementAncientItemsReceived, quantity);
                    break;
                case ItemRarity.Mythic:
                    achievementMythicItemsReceived = Mathf.Max(achievementMythicItemsReceived, quantity);
                    break;
            }
        }
    }

    private void StartGame(bool isNewGame) { 
        LogFlow($"StartGame called. isNewGame={isNewGame}, slot={currentSaveSlot}.");
        mainPanel?.ShowCombat(); 
        if (isNewGame) { 
            skilltreePanel?.Reset(skillTreeWidth, skillTreeHeight); invenstoryPanel?.Reset(); shopPanel?.Reset(); soulPanel?.Reset();
            combat.AdjustPlayerHpAfterEquipmentChange(combat.GetEffectivePlayerMaxHP());
            tutorialCompletedForCurrentSlot = false;
            tutorialStep = 1;
            ApplyTutorialState();
        } 
        else {
            if (!tutorialCompletedForCurrentSlot) {
                tutorialStep = 1;
                ApplyTutorialState();
            } else {
                tutorialStep = 0; 
                SafeUI(() => { if (tutorialArrow != null) tutorialArrow.gameObject.SetActive(false); });
            }
        }

        if (combatCoroutine != null) StopCoroutine(combatCoroutine); 
        combatCoroutine = StartCoroutine(combat.CombatLoop(combatActionDelay)); 
        RefreshContextBGM();
        if (isNewGame) TryShowGameStartStory(false);
    }

    private void PointTutorialArrow(Component target, float yOffset = 80f) {
        SafeUI(() => {
            if (tutorialArrow == null || target == null) return;
            tutorialArrow.gameObject.SetActive(true);
            BringTutorialArrowToFront();
            if (arrowBobCoroutine != null) StopCoroutine(arrowBobCoroutine);
            arrowBobCoroutine = StartCoroutine(BobArrowCoroutine(target.transform, yOffset));
        });
    }

    private void BringTutorialArrowToFront()
    {
        if (tutorialArrow == null) return;
        tutorialArrow.SetAsLastSibling();
    }

    private IEnumerator BobArrowCoroutine(Transform targetTransform, float yOffset) {
        float amp = 15f, freq = 5f;
        while (true) {
            if (targetTransform == null) break; 
            Vector3 currentBasePos = targetTransform.position + new Vector3(0, yOffset, 0);
            float newY = currentBasePos.y + Mathf.Sin(Time.time * freq) * amp;
            if (tutorialArrow != null) tutorialArrow.position = new Vector3(currentBasePos.x, newY, currentBasePos.z);
            yield return null;
        }
    }

    private void ApplyTutorialState() 
    {
        SafeUI(() => {
            if (tutorialStep == 1) {
                SetArenaCloseButtonVisible(true);
                if (hubKhoButton != null) hubKhoButton.interactable = false;
                if (hubShopButton != null) hubShopButton.interactable = false;
                if (hubSkillTreeButton != null) hubSkillTreeButton.interactable = false;
                if (openInfoButton != null) openInfoButton.interactable = false;
                if (soulPanelRefs != null && soulPanelRefs.openButton != null) soulPanelRefs.openButton.interactable = false;
                if (tutorialText != null) tutorialText.text = "TUTORIAL: Press [OPEN MAP] to open the world map.";
                PointTutorialArrow(arenaToggleButton, 80f); 
            }
            else if (tutorialStep == 2) {
                SetArenaCloseButtonVisible(false);
                if (soulPanelRefs != null && soulPanelRefs.openButton != null) soulPanelRefs.openButton.interactable = false;
                if (tutorialText != null) tutorialText.text = "TUTORIAL: Select the first combat area.";
                if (areaButtons != null) {
                    for(int i = 1; i < areaButtons.Length; i++) if (areaButtons[i] != null) areaButtons[i].interactable = false;
                }
                if (areaButtons != null && areaButtons.Length > 0 && areaButtons[0] != null) PointTutorialArrow(areaButtons[0], 100f);
            }
            else if (tutorialStep == 3) {
                SetArenaCloseButtonVisible(false);
                if (soulPanelRefs != null && soulPanelRefs.openButton != null) soulPanelRefs.openButton.interactable = false;
                if (tutorialText != null) tutorialText.text = "TUTORIAL: Press [TRAVEL] to begin the journey!";
                PointTutorialArrow(areaPreviewRefs.travelButton, 80f);
            }
            else if (tutorialStep >= 4) {
                bool shouldPersistTutorialCompletion = !tutorialCompletedForCurrentSlot;
                tutorialCompletedForCurrentSlot = true;
                SetArenaCloseButtonVisible(true);
                if (tutorialText != null) tutorialText.text = "";
                if (arrowBobCoroutine != null) StopCoroutine(arrowBobCoroutine); 
                if (tutorialArrow != null) tutorialArrow.gameObject.SetActive(false); 
                if (hubKhoButton != null) hubKhoButton.interactable = true;
                if (hubShopButton != null) hubShopButton.interactable = true;
                if (hubSkillTreeButton != null) hubSkillTreeButton.interactable = true;
                if (openInfoButton != null) openInfoButton.interactable = true;
                if (soulPanelRefs != null && soulPanelRefs.openButton != null) soulPanelRefs.openButton.interactable = true;
                RefreshAreaButtonStates();

                if (shouldPersistTutorialCompletion && currentSaveSlot >= 0 && combat != null && combat.CurrentClass != null)
                {
                    SaveCurrentGame(combat.CurrentClass.className);
                }
            }
        });
    }

    private void SetArenaCloseButtonVisible(bool visible)
    {
        if (arenaCloseButton != null) arenaCloseButton.gameObject.SetActive(visible);
    }

    private GameObject GetArenaPanelObject()
    {
        return arenaPanelRect != null ? arenaPanelRect.gameObject : null;
    }

    private void ToggleArenaPanel()
    {
        if (isArenaOpen) CloseArenaPanel();
        else OpenArenaPanel();
    }

    private void OpenArenaPanel()
    {
        LogFlow($"Open arena panel. Current isOpen={isArenaOpen}.");
        bool advanceTutorial = tutorialStep == 1 && !isArenaOpen;
        if (advanceTutorial) tutorialStep = 2;

        GameObject panel = GetArenaPanelObject();
        if (panel == null)
        {
            LogMissingBindingRef("arenaPanelRect");
            return;
        }

        isArenaOpen = true;
        EnsureArenaMapPanZoom();
        RefreshAreaButtonStates();
        ShowLoosePanel(panel);
        panel.transform.SetAsLastSibling();
        if (advanceTutorial) ApplyTutorialState();
        BringTutorialArrowToFront();
        UpdateArenaToggleButtonLabel();
        RefreshContextBGM();
    }

    private void CloseArenaPanel()
    {
        if (tutorialStep == 2 || tutorialStep == 3)
        {
            LogFlow("Blocked map close during tutorial.");
            return;
        }

        LogFlow($"Close arena panel. Current isOpen={isArenaOpen}.");
        isArenaOpen = false;

        GameObject panel = GetArenaPanelObject();
        if (panel != null) HideLoosePanel(panel);

        UpdateArenaToggleButtonLabel();
        RefreshContextBGM();
    }

    private void HideArenaPanelImmediate()
    {
        isArenaOpen = false;

        GameObject panel = GetArenaPanelObject();
        if (panel != null)
        {
            SmoothPanelMotion motion = panel.GetComponent<SmoothPanelMotion>();
            if (motion != null) motion.SyncShownState();
            panel.SetActive(false);
        }

        UpdateArenaToggleButtonLabel();
    }

    private void UpdateArenaToggleButtonLabel()
    {
        if (arenaToggleButton == null) return;
        TextMeshProUGUI btnText = arenaToggleButton.GetComponentInChildren<TextMeshProUGUI>();
        if (btnText != null) btnText.text = "Open Map";
    }

    private void EnsureArenaMapPanZoom()
    {
        if (arenaPanelRect == null || mapMovingContentRect == null) return;

        RectTransform viewportRect = mapViewportRect != null ? mapViewportRect : arenaPanelRect;
        EnsureMapInputTarget(viewportRect);

        if (mapPanZoomController == null || mapPanZoomController.gameObject != viewportRect.gameObject)
        {
            mapPanZoomController = viewportRect.GetComponent<MapPanZoomController>() ?? viewportRect.gameObject.AddComponent<MapPanZoomController>();
        }

        mapPanZoomController.Configure(viewportRect, mapMovingContentRect, mapMinimumVisibleSize, mapMinZoom, mapMaxZoom, mapWheelZoomSpeed, mapPinchZoomSpeed);
    }

    private void EnsureMapInputTarget(RectTransform viewportRect)
    {
        if (viewportRect == null) return;

        Image image = viewportRect.GetComponent<Image>();
        if (image == null) image = viewportRect.gameObject.AddComponent<Image>();

        image.color = new Color(image.color.r, image.color.g, image.color.b, 0f);
        image.raycastTarget = true;
    }

    private void RefreshAreaButtonStates(bool forceTravelLocked = false)
    {
        if (areaButtons == null)
        {
            RefreshArenaLockOverlays();
            return;
        }

        bool travelLocked = forceTravelLocked || isRecoveringAtBase || respawnCooldown > 0f;
        for (int i = 0; i < areaButtons.Length; i++)
        {
            Button button = areaButtons[i];
            if (button == null) continue;

            int areaIndex = i + 1;
            bool hasArea = areaDefinitions != null &&
                           areaIndex >= 0 &&
                           areaIndex < areaDefinitions.Length &&
                           areaDefinitions[areaIndex] != null;

            ButtonChildGraphicState.Ensure(button);
            button.interactable = hasArea && !travelLocked;
            if (button.interactable)
            {
                GameSceneUIStyler.ResetButtonToNormalVisual(button);
            }
        }

        RefreshArenaLockOverlays();
    }

    private void RefreshArenaLockOverlays()
    {
        if (areaButtons == null) return;

        for (int i = 0; i < areaButtons.Length; i++)
        {
            Button button = areaButtons[i];
            if (button == null) continue;

            int areaIndex = i + 1;
            bool hasArea = areaDefinitions != null && areaIndex >= 0 && areaIndex < areaDefinitions.Length && areaDefinitions[areaIndex] != null;
            bool isLocked = hasArea && combat != null && !combat.IsAreaUnlocked(areaDefinitions[areaIndex]);

            GameObject overlay = EnsureArenaLockOverlay(button);
            if (overlay == null) continue;

            overlay.SetActive(isLocked);
            if (isLocked) overlay.transform.SetAsLastSibling();
        }
    }

    private GameObject EnsureArenaLockOverlay(Button button)
    {
        if (button == null) return null;

        Transform existingOverlay = button.transform.Find(ArenaLockOverlayName);
        GameObject overlay = existingOverlay != null ? existingOverlay.gameObject : CreateArenaLockOverlay(button.transform);
        ConfigureArenaLockOverlay(overlay);
        return overlay;
    }

    private GameObject CreateArenaLockOverlay(Transform parent)
    {
        if (parent == null) return null;

        GameObject overlay = new GameObject(ArenaLockOverlayName, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        overlay.transform.SetParent(parent, false);

        RectTransform rect = overlay.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        CanvasGroup canvasGroup = overlay.GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        return overlay;
    }

    private void ConfigureArenaLockOverlay(GameObject overlay)
    {
        if (overlay == null) return;

        Image backdrop = overlay.GetComponent<Image>();
        if (backdrop != null)
        {
            backdrop.color = lockedArenaOverlayColor;
            backdrop.raycastTarget = false;
        }

        CanvasGroup canvasGroup = overlay.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        Image icon = GetOrCreateArenaLockIcon(overlay.transform);
        if (icon == null) return;

        icon.sprite = arenaLockedIconSprite != null ? arenaLockedIconSprite : GetGeneratedArenaLockSprite();
        icon.color = lockedArenaIconColor;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = lockedArenaIconSize;
        iconRect.localScale = Vector3.one;
    }

    private Image GetOrCreateArenaLockIcon(Transform overlay)
    {
        if (overlay == null) return null;

        Transform existingIcon = overlay.Find(ArenaLockIconName);
        if (existingIcon != null)
        {
            return existingIcon.GetComponent<Image>() ?? existingIcon.gameObject.AddComponent<Image>();
        }

        GameObject iconObject = new GameObject(ArenaLockIconName, typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(overlay, false);
        return iconObject.GetComponent<Image>();
    }

    private Sprite GetGeneratedArenaLockSprite()
    {
        if (generatedArenaLockSprite != null) return generatedArenaLockSprite;

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color white = Color.white;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                texture.SetPixel(x, y, clear);
            }
        }

        DrawFilledRect(texture, 16, 12, 48, 35, white);
        DrawFilledRect(texture, 21, 32, 27, 48, white);
        DrawFilledRect(texture, 37, 32, 43, 48, white);
        DrawFilledRect(texture, 21, 46, 43, 53, white);
        DrawFilledCircle(texture, 32, 25, 4, clear);
        DrawFilledRect(texture, 30, 17, 34, 25, clear);
        texture.Apply();

        generatedArenaLockSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        generatedArenaLockSprite.name = "GeneratedArenaLockIcon";
        return generatedArenaLockSprite;
    }

    private void DrawFilledRect(Texture2D texture, int minX, int minY, int maxX, int maxY, Color color)
    {
        if (texture == null) return;

        int clampedMinX = Mathf.Clamp(minX, 0, texture.width - 1);
        int clampedMaxX = Mathf.Clamp(maxX, 0, texture.width - 1);
        int clampedMinY = Mathf.Clamp(minY, 0, texture.height - 1);
        int clampedMaxY = Mathf.Clamp(maxY, 0, texture.height - 1);

        for (int y = clampedMinY; y <= clampedMaxY; y++)
        {
            for (int x = clampedMinX; x <= clampedMaxX; x++)
            {
                texture.SetPixel(x, y, color);
            }
        }
    }

    private void DrawFilledCircle(Texture2D texture, int centerX, int centerY, int radius, Color color)
    {
        if (texture == null || radius <= 0) return;

        int radiusSquared = radius * radius;
        for (int y = centerY - radius; y <= centerY + radius; y++)
        {
            for (int x = centerX - radius; x <= centerX + radius; x++)
            {
                int dx = x - centerX;
                int dy = y - centerY;
                if (dx * dx + dy * dy > radiusSquared) continue;
                if (x < 0 || x >= texture.width || y < 0 || y >= texture.height) continue;
                texture.SetPixel(x, y, color);
            }
        }
    }

    private void PreviewArea(int index) {
        if (isRecoveringAtBase || respawnCooldown > 0f) {
            LogFlow($"Blocked area preview while recovering. Remaining={Mathf.CeilToInt(respawnCooldown)}s.");
            UpdateUI($"Recovering at BASE... {Mathf.CeilToInt(respawnCooldown)}s");
            return;
        }

        LogFlow($"Preview area index={index}.");
        pendingAreaIndex = index; pendingAreaDef = combat.GetAreaDefinitionByIndex(index);
        if (pendingAreaDef == null) {
            LogFlow($"Area preview failed. Missing area definition for index={index}.");
            return;
        }
        gameFlowView?.ShowAreaPreviewPanel();
        SafeUI(() => {
            Canvas.ForceUpdateCanvases();
            RefreshAreaPreviewContent(pendingAreaDef);
        });
        QueueAreaPreviewLayoutRefresh(pendingAreaDef);
        if (tutorialStep == 2 && index == 1) { tutorialStep = 3; ApplyTutorialState(); }
        if (combat != null && combat.IsAreaUnlocked(pendingAreaDef)) TryShowMapPointStory(index);
        BringTutorialArrowToFront();
        RefreshContextBGM();
    }

    private void QueueAreaPreviewLayoutRefresh(GameAreaDefinition areaDef)
    {
        if (areaDef == null) return;
        if (areaPreviewLayoutRefreshCoroutine != null) StopCoroutine(areaPreviewLayoutRefreshCoroutine);
        areaPreviewLayoutRefreshCoroutine = StartCoroutine(RefreshAreaPreviewContentAfterLayout(areaDef));
    }

    private IEnumerator RefreshAreaPreviewContentAfterLayout(GameAreaDefinition areaDef)
    {
        yield return null;
        Canvas.ForceUpdateCanvases();

        bool stillShowingSameArea =
            areaDef != null &&
            areaDef == pendingAreaDef &&
            areaPreviewRefs.panelObject != null &&
            areaPreviewRefs.panelObject.activeInHierarchy;

        if (stillShowingSameArea)
        {
            RefreshAreaPreviewContent(areaDef);
        }

        areaPreviewLayoutRefreshCoroutine = null;
    }

    private void ConfirmTravel() {
        if (isRecoveringAtBase || respawnCooldown > 0f) {
            LogFlow($"Blocked travel while recovering. Remaining={Mathf.CeilToInt(respawnCooldown)}s.");
            UpdateUI($"You must stay at BASE until revived ({Mathf.CeilToInt(respawnCooldown)}s)");
            return;
        }

        LogFlow($"Confirm travel. pendingAreaIndex={pendingAreaIndex}, area={pendingAreaDef?.displayName}.");
        if (tutorialStep == 3) { tutorialStep = 4; ApplyTutorialState(); }
        if (pendingAreaDef != null && combat != null && combat.IsAreaUnlocked(pendingAreaDef)) {
            gameFlowView?.HideAreaPreviewPanel(); combat.TravelToArea(pendingAreaIndex, $"Traveling to {pendingAreaDef.displayName}...");
            if (isArenaOpen) CloseArenaPanel();
            TryShowAreaStory(pendingAreaIndex, false);
            SaveCurrentGame(combat.CurrentClass.className);
            RefreshContextBGM();
        }
    }

    private void LogMissingBindingRef(string name)
    {
        Debug.LogWarning($"[GameFlow] Missing binding ref: {name}");
    }

    private TMP_InputField ResolvePlayerNameInput()
    {
        if (classSelectionRefs == null) return null;
        if (classSelectionRefs.playerNameInput != null) return classSelectionRefs.playerNameInput;
        return classSelectionRefs.panelObject != null ? classSelectionRefs.panelObject.GetComponentInChildren<TMP_InputField>(true) : null;
    }

    private InputField ResolveLegacyPlayerNameInput()
    {
        if (classSelectionRefs == null) return null;
        if (classSelectionRefs.legacyPlayerNameInput != null) return classSelectionRefs.legacyPlayerNameInput;
        return classSelectionRefs.panelObject != null ? classSelectionRefs.panelObject.GetComponentInChildren<InputField>(true) : null;
    }

    private void InitializePlayerNameInput()
    {
        TMP_InputField tmpInput = ResolvePlayerNameInput();
        if (tmpInput != null)
        {
            tmpInput.characterLimit = MaxPlayerNameLength;
            tmpInput.onValueChanged.RemoveListener(OnPlayerNameInputChanged);
            tmpInput.onValueChanged.AddListener(OnPlayerNameInputChanged);
        }

        InputField legacyInput = ResolveLegacyPlayerNameInput();
        if (legacyInput != null)
        {
            legacyInput.characterLimit = MaxPlayerNameLength;
            legacyInput.onValueChanged.RemoveListener(OnPlayerNameInputChanged);
            legacyInput.onValueChanged.AddListener(OnPlayerNameInputChanged);
        }
    }

    private void OnPlayerNameInputChanged(string _)
    {
        RefreshClassConfirmState();
    }

    private bool HasPlayerNameInput()
    {
        return ResolvePlayerNameInput() != null || ResolveLegacyPlayerNameInput() != null;
    }

    private string GetPlayerNameInputText()
    {
        TMP_InputField tmpInput = ResolvePlayerNameInput();
        if (tmpInput != null) return tmpInput.text;

        InputField legacyInput = ResolveLegacyPlayerNameInput();
        return legacyInput != null ? legacyInput.text : string.Empty;
    }

    private void SetPlayerNameInputText(string value)
    {
        TMP_InputField tmpInput = ResolvePlayerNameInput();
        if (tmpInput != null) tmpInput.SetTextWithoutNotify(value ?? string.Empty);

        InputField legacyInput = ResolveLegacyPlayerNameInput();
        if (legacyInput != null) legacyInput.text = value ?? string.Empty;
    }

    private string CleanPlayerName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName)) return string.Empty;

        string cleaned = rawName.Trim()
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Replace("\t", " ")
            .Replace("<", string.Empty)
            .Replace(">", string.Empty);

        while (cleaned.Contains("  "))
        {
            cleaned = cleaned.Replace("  ", " ");
        }

        if (cleaned.Length > MaxPlayerNameLength)
        {
            cleaned = cleaned.Substring(0, MaxPlayerNameLength).Trim();
        }

        return cleaned;
    }

    private string ResolvePlayerName(string rawName, string fallbackName = DefaultPlayerName)
    {
        string cleanedName = CleanPlayerName(rawName);
        if (!string.IsNullOrEmpty(cleanedName)) return cleanedName;

        string cleanedFallback = CleanPlayerName(fallbackName);
        return !string.IsNullOrEmpty(cleanedFallback) ? cleanedFallback : DefaultPlayerName;
    }

    private string GetCurrentPlayerDisplayName()
    {
        return ResolvePlayerName(currentPlayerName, combat?.CurrentClass?.className ?? DefaultPlayerName);
    }

    private void RefreshClassConfirmState()
    {
        bool hasClass = TryGetClassConfig(pendingClassIndex, out _);
        bool hasName = !HasPlayerNameInput() || !string.IsNullOrEmpty(CleanPlayerName(GetPlayerNameInputText()));

        if (classSelectionRefs != null && classSelectionRefs.confirmButton != null)
        {
            classSelectionRefs.confirmButton.interactable = hasClass && hasName;
        }
    }

    private void PrepareClassSelectionForNewCharacter()
    {
        currentPlayerName = DefaultPlayerName;
        SetPlayerNameInputText(string.Empty);
        RefreshClassConfirmState();
    }

    private string BuildSaveSlotCharacterLine(SaveManager.SaveData data)
    {
        if (data == null) return "[ Empty ]";

        string characterName = ResolvePlayerName(data.playerName, data.className);
        string className = CleanPlayerName(data.className);
        string classSuffix = !string.IsNullOrEmpty(className) && !string.Equals(characterName, className, StringComparison.OrdinalIgnoreCase)
            ? $" <size=70%>({className})</size>"
            : string.Empty;

        return $"{characterName}{classSuffix} Lv.{data.level}";
    }

    private void InitBindings() {
        LogFlow("InitBindings started.");
        EnsureAvailableClasses("InitBindings");
        InitializePlayerNameInput();

        if (classSelectionRefs.classButtons != null) {
            for (int i = 0; i < classSelectionRefs.classButtons.Length; i++) {
                int idx = i;
                if (classSelectionRefs.classButtons[idx] != null) BindButton(classSelectionRefs.classButtons[idx], () => PreviewClass(idx), "preview");
                else LogMissingBindingRef($"classSelectionRefs.classButtons[{idx}]");
            }
        } else {
            LogMissingBindingRef("classSelectionRefs.classButtons");
        }

        if (classSelectionRefs.confirmButton != null) BindButton(classSelectionRefs.confirmButton, ConfirmClassSelection, "confirm");
        else LogMissingBindingRef("classSelectionRefs.confirmButton");

        if (classSelectionRefs.backButton != null) BindButton(classSelectionRefs.backButton, BackFromClassSelection, "class_back");
        else LogMissingBindingRef("classSelectionRefs.backButton");

        if (classSelectionRefs.cancelSelectionButton != null) BindButton(classSelectionRefs.cancelSelectionButton, () => {
            LogFlow("Cancel class selection.");
            pendingClassIndex = -1;
            if (classSelectionRefs.classDescriptionText != null) classSelectionRefs.classDescriptionText.text = "Select a Class to view info...";
            RefreshClassConfirmState();
        }, "class_cancel");

        if (mainMenuRefs.playButton != null) BindButton(mainMenuRefs.playButton, () => { LogFlow("Play button clicked."); savePanelFlow = SavePanelFlow.Story; RefreshSaveLoadUI(); gameFlowView?.ShowSaveLoad(); RefreshContextBGM(); }, "play");
        else LogMissingBindingRef("mainMenuRefs.playButton");

        if (mainMenuRefs.endlessButton != null) BindButton(mainMenuRefs.endlessButton, () => { LogFlow("Endless button clicked."); savePanelFlow = SavePanelFlow.Endless; RefreshEndlessSaveLoadUI(); gameFlowView?.ShowEndlessSave(); RefreshContextBGM(); }, "endless");
        else LogMissingBindingRef("mainMenuRefs.endlessButton");

        if (mainMenuRefs.settingsButton != null) BindButton(mainMenuRefs.settingsButton, ToggleSettings, "settings");
        else LogMissingBindingRef("mainMenuRefs.settingsButton");
        
        #if UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS
            if (mainMenuRefs.exitButton != null) {
                LogFlow("Non-PC build detected. Hiding exit button.");
                mainMenuRefs.exitButton.gameObject.SetActive(false);
            } else LogMissingBindingRef("mainMenuRefs.exitButton");
        #else
            if (mainMenuRefs.exitButton != null) BindButton(mainMenuRefs.exitButton, Application.Quit, "exit");
            else LogMissingBindingRef("mainMenuRefs.exitButton");
        #endif

        if (saveLoadRefs.backButton != null) BindButton(saveLoadRefs.backButton, () => { LogFlow("Back from save/load to menu."); gameFlowView?.ShowMenu(); RefreshContextBGM(); }, "sv_back");
        else LogMissingBindingRef("saveLoadRefs.backButton");

        GameSceneUIStyler.SaveLoadRefs resolvedEndlessSaveRefs = GetEndlessSaveLoadRefs();
        if (resolvedEndlessSaveRefs != null && resolvedEndlessSaveRefs.backButton != null) BindButton(resolvedEndlessSaveRefs.backButton, () => { LogFlow("Back from endless save/load to menu."); gameFlowView?.ShowMenu(); RefreshContextBGM(); }, "endless_sv_back");
        else LogMissingBindingRef("endlessSaveLoadRefs.backButton");

        if (saveLoadRefs.slotButtons != null && saveLoadRefs.deleteButtons != null) {
            for (int i = 0; i < 3; i++) { 
                int idx = i; 
                if (i < saveLoadRefs.slotButtons.Length && saveLoadRefs.slotButtons[i] != null) BindButton(saveLoadRefs.slotButtons[i], () => OnSharedSaveSlotClicked(idx), "slot"); 
                else LogMissingBindingRef($"saveLoadRefs.slotButtons[{i}]");

                if (i < saveLoadRefs.deleteButtons.Length && saveLoadRefs.deleteButtons[i] != null) BindButton(saveLoadRefs.deleteButtons[i], () => DeleteSharedSaveSlot(idx), "del"); 
                else LogMissingBindingRef($"saveLoadRefs.deleteButtons[{i}]");
            }
        } else {
            LogMissingBindingRef("saveLoadRefs.slotButtons or saveLoadRefs.deleteButtons");
        }

        if (resolvedEndlessSaveRefs != null && resolvedEndlessSaveRefs.slotButtons != null && resolvedEndlessSaveRefs.deleteButtons != null) {
            for (int i = 0; i < 3; i++) {
                int idx = i;
                if (i < resolvedEndlessSaveRefs.slotButtons.Length && resolvedEndlessSaveRefs.slotButtons[i] != null) BindButton(resolvedEndlessSaveRefs.slotButtons[i], () => OnSharedSaveSlotClicked(idx), "endless_slot");
                else LogMissingBindingRef($"endlessSaveLoadRefs.slotButtons[{i}]");

                if (i < resolvedEndlessSaveRefs.deleteButtons.Length && resolvedEndlessSaveRefs.deleteButtons[i] != null) BindButton(resolvedEndlessSaveRefs.deleteButtons[i], () => DeleteSharedSaveSlot(idx), "endless_del");
                else LogMissingBindingRef($"endlessSaveLoadRefs.deleteButtons[{i}]");
            }
        } else {
            LogMissingBindingRef("endlessSaveLoadRefs.slotButtons or endlessSaveLoadRefs.deleteButtons");
        }
        
        if (arenaToggleButton != null) BindButton(arenaToggleButton, ToggleArenaPanel, "arena");
        else LogMissingBindingRef("arenaToggleButton");

        if (arenaCloseButton != null) BindButton(arenaCloseButton, CloseArenaPanel, "arena_close");
        else LogMissingBindingRef("arenaCloseButton");

        if (areaPreviewRefs.travelButton != null) BindButton(areaPreviewRefs.travelButton, ConfirmTravel, "travel");
        else LogMissingBindingRef("areaPreviewRefs.travelButton");

        if (areaPreviewRefs.closeButton != null) BindButton(areaPreviewRefs.closeButton, () => { if (tutorialStep == 3) { tutorialStep = 2; ApplyTutorialState(); } gameFlowView?.HideAreaPreviewPanel(); RefreshContextBGM(); }, "close_p");
        else LogMissingBindingRef("areaPreviewRefs.closeButton");

        if (hubKhoButton != null) BindButton(hubKhoButton, OpenInventory, "kho");
        else LogMissingBindingRef("hubKhoButton");

        if (hubShopButton != null) BindButton(hubShopButton, OpenShop, "shop");

        if (combatPanelRefs != null && combatPanelRefs.leftActionDrawer != null && combatPanelRefs.leftActionDrawer.toggleButton != null)
        {
            BindButton(combatPanelRefs.leftActionDrawer.toggleButton, () => leftBattleActionDrawer?.Toggle(), "battle_left_drawer");
        }

        if (combatPanelRefs != null && combatPanelRefs.rightActionDrawer != null && combatPanelRefs.rightActionDrawer.toggleButton != null)
        {
            BindButton(combatPanelRefs.rightActionDrawer.toggleButton, () => rightBattleActionDrawer?.Toggle(), "battle_right_drawer");
        }

        if (soulPanelRefs != null && soulPanelRefs.openButton != null) BindButton(soulPanelRefs.openButton, OpenSoulPanel, "soul");
        else LogMissingBindingRef("soulPanelRefs.openButton");

        if (skillPanelRefs != null && skillPanelRefs.openButton != null) BindButton(skillPanelRefs.openButton, OpenSkillPanel, "skill");

        if (gachaShopPanelRefs != null && gachaShopPanelRefs.openButton != null) BindButton(gachaShopPanelRefs.openButton, OpenGachaShopPanel, "gacha_shop");
        else LogMissingBindingRef("gachaShopPanelRefs.openButton");

        if (mapShopButtons != null)
        {
            for (int i = 0; i < mapShopButtons.Length; i++)
            {
                int shopIndex = i;
                if (mapShopButtons[i] != null) BindButton(mapShopButtons[i], () => OpenShopAtIndex(shopIndex), "map_shop");
                else LogMissingBindingRef($"mapShopButtons[{i}]");
            }
        }

        if (hubBaseButton != null) BindButton(hubBaseButton, TravelToBase, "base");
        else LogMissingBindingRef("hubBaseButton");

        if (hubSkillTreeButton != null) BindButton(hubSkillTreeButton, () => { mainPanel?.OpenSkillTree(); skilltreePanel?.Open(); RefreshContextBGM(); }, "st");
        else LogMissingBindingRef("hubSkillTreeButton");

        if (skillTreeRefs.closeButton != null) BindButton(skillTreeRefs.closeButton, () => { skilltreePanel?.Close(); mainPanel?.CloseSkillTree(); RefreshContextBGM(); }, "st_c");
        else LogMissingBindingRef("skillTreeRefs.closeButton");

        if (skillTreeRefs.resetButton != null) BindButton(skillTreeRefs.resetButton, () => skilltreePanel?.ResetSkills(amt => combat != null && combat.TrySpendCoins(amt)), "st_r");
        else LogMissingBindingRef("skillTreeRefs.resetButton");

        if (choiceButton1 != null) BindButton(choiceButton1, () => PickUpgrade(0), "up_1");
        else LogMissingBindingRef("choiceButton1");
        if (choiceButton2 != null) BindButton(choiceButton2, () => PickUpgrade(1), "up_2");
        else LogMissingBindingRef("choiceButton2");
        if (choiceButton3 != null) BindButton(choiceButton3, () => PickUpgrade(2), "up_3");
        else LogMissingBindingRef("choiceButton3");

        if (openInfoButton != null) BindButton(openInfoButton, () => { if (infoPanelObject != null) { ShowLoosePanel(infoPanelObject); UpdateInfoPanelText(); RefreshContextBGM(); } }, "info");
        else LogMissingBindingRef("openInfoButton");

        if (closeInfoButton != null) BindButton(closeInfoButton, () => { if (infoPanelObject != null) { HideLoosePanel(infoPanelObject); RefreshContextBGM(); } }, "info_c");
        else LogMissingBindingRef("closeInfoButton");

        if (storyCloseButton != null) BindButton(storyCloseButton, CloseStoryPanel, "story_close");

        if (openGlossaryButton != null) BindButton(openGlossaryButton, OpenGlossaryPanel, "codex");

        if (closeGlossaryButton != null) BindButton(closeGlossaryButton, CloseGlossaryPanel, "codex_close");

        if (equipmentPanelRefs.closeButton != null) BindButton(equipmentPanelRefs.closeButton, CloseInventory, "inv_close");
        else LogMissingBindingRef("equipmentPanelRefs.closeButton");

        if (equipmentPanelRefs.useOrEquipButton != null) BindButton(equipmentPanelRefs.useOrEquipButton, HandleInventoryMainAction, "inv_use");
        else LogMissingBindingRef("equipmentPanelRefs.useOrEquipButton");

        if (combatPanelRefs != null && combatPanelRefs.quickUseButton != null) BindButton(combatPanelRefs.quickUseButton, HandleQuickUseButton, "quick_use");

        if (equipmentPanelRefs.sellItemButton != null) BindButton(equipmentPanelRefs.sellItemButton, () => invenstoryPanel?.SellSelected(), "inv_sell");
        else LogMissingBindingRef("equipmentPanelRefs.sellItemButton");

        if (equipmentPanelRefs.sellTenButton != null) BindButton(equipmentPanelRefs.sellTenButton, () => invenstoryPanel?.SellSelectedTen(), "inv_sell_10");
        if (equipmentPanelRefs.sellAllButton != null) BindButton(equipmentPanelRefs.sellAllButton, () => invenstoryPanel?.SellSelectedAll(), "inv_sell_all");

        if (shopPanelRefs.closeButton != null) BindButton(shopPanelRefs.closeButton, CloseShop, "shop_close");
        else LogMissingBindingRef("shopPanelRefs.closeButton");

        if (soulPanelRefs != null && soulPanelRefs.closeButton != null) BindButton(soulPanelRefs.closeButton, CloseSoulPanel, "soul_close");
        else LogMissingBindingRef("soulPanelRefs.closeButton");

        if (skillPanelRefs != null && skillPanelRefs.closeButton != null) BindButton(skillPanelRefs.closeButton, CloseSkillPanel, "skill_close");
        else LogMissingBindingRef("skillPanelRefs.closeButton");

        if (gachaShopPanelRefs != null && gachaShopPanelRefs.closeButton != null) BindButton(gachaShopPanelRefs.closeButton, CloseGachaShopPanel, "gacha_shop_close");
        else LogMissingBindingRef("gachaShopPanelRefs.closeButton");

        if (soulPanelRefs != null && soulPanelRefs.socketButton != null) BindButton(soulPanelRefs.socketButton, HandleSoulSocketButton, "soul_socket");
        else LogMissingBindingRef("soulPanelRefs.socketButton");

        if (soulPanelRefs != null && soulPanelRefs.unsocketButton != null) BindButton(soulPanelRefs.unsocketButton, HandleSoulUnsocketButton, "soul_unsocket");
        else LogMissingBindingRef("soulPanelRefs.unsocketButton");

        if (shopPanelRefs != null && shopPanelRefs.refreshButton != null) BindButton(shopPanelRefs.refreshButton, () => shopPanel?.ManualRefresh(), "shop_refresh");

        if (shopPanelRefs.buyButton != null) BindButton(shopPanelRefs.buyButton, () => shopPanel?.BuySelected(), "shop_buy");
        else LogMissingBindingRef("shopPanelRefs.buyButton");
        
        if (areaButtons != null) {
            for (int i = 0; i < areaButtons.Length; i++) {
                int cIndex = i + 1;
                if (areaButtons[i] == null)
                {
                    LogMissingBindingRef($"areaButtons[{i}]");
                    continue;
                }

                if (areaDefinitions == null || cIndex >= areaDefinitions.Length)
                {
                    areaButtons[i].interactable = false;
                    LogFlow($"Disabled extra area button index={i}. No area definition for areaIndex={cIndex}.");
                    continue;
                }

                BindButton(areaButtons[i], () => PreviewArea(cIndex), "area");
            }
        } else {
            LogMissingBindingRef("areaButtons");
        }

        LogFlow("InitBindings completed.");
    }

    private void RefreshAreaPreviewContent(GameAreaDefinition areaDef)
    {
        if (areaDef == null) return;

        string areaName = GetAreaDisplayName(areaDef);
        List<EnemyConfig> enemies = CollectAreaEnemies(areaDef);
        List<AreaLootPreviewEntry> lootEntries = CollectAreaLootEntries(areaDef);
        bool isUnlocked = combat != null && combat.IsAreaUnlocked(areaDef);

        if (areaPreviewRefs.areaNameText != null) areaPreviewRefs.areaNameText.text = areaName;
        if (areaPreviewRefs.enemiesListText != null)
        {
            EnsureAreaEnemyListScrollView();
            areaPreviewRefs.enemiesListText.text = BuildAreaPreviewSummary(areaDef, enemies, lootEntries, isUnlocked);
            ConfigureAreaPreviewTooltip(areaDef, enemies, isUnlocked);
            UpdateAreaEnemyListScrollSize();
        }
        UpdateAreaPreviewTravelButton(isUnlocked);

        RebuildAreaLootGrid(lootEntries);
        LogFlow($"Area preview content ready. area={areaName}, unlocked={isUnlocked}, enemies={enemies.Count}, loot={lootEntries.Count}.");
    }

    private string GetAreaDisplayName(GameAreaDefinition areaDef)
    {
        if (areaDef == null || string.IsNullOrWhiteSpace(areaDef.displayName)) return "Unknown Area";
        return areaDef.displayName.Trim();
    }

    private List<EnemyConfig> CollectAreaEnemies(GameAreaDefinition areaDef)
    {
        List<EnemyConfig> enemies = new List<EnemyConfig>();
        if (areaDef == null || !areaDef.hasEnemies || areaDef.possibleEnemies == null) return enemies;

        foreach (EnemyConfig enemy in areaDef.possibleEnemies)
        {
            if (areaDef.bossEnemy != null && enemy == areaDef.bossEnemy) continue;
            if (enemy != null && !enemies.Contains(enemy)) enemies.Add(enemy);
        }

        return enemies;
    }

    private List<AreaLootPreviewEntry> CollectAreaLootEntries(GameAreaDefinition areaDef)
    {
        Dictionary<ItemConfig, float> lootByItem = new Dictionary<ItemConfig, float>();
        foreach (EnemyConfig enemy in CollectAreaEnemies(areaDef))
        {
            if (enemy == null || enemy.lootTable == null) continue;

            foreach (LootDrop drop in enemy.lootTable)
            {
                if (drop == null || drop.item == null) continue;

                float chance = Mathf.Clamp01(drop.dropChance * Combat.ItemDropChanceMultiplier);
                if (lootByItem.TryGetValue(drop.item, out float currentBest))
                {
                    lootByItem[drop.item] = Mathf.Max(currentBest, chance);
                }
                else
                {
                    lootByItem.Add(drop.item, chance);
                }
            }
        }

        if (areaDef != null && areaDef.bossEnemy != null && areaDef.bossEnemy.lootTable != null)
        {
            foreach (LootDrop drop in areaDef.bossEnemy.lootTable)
            {
                if (drop == null || drop.item == null) continue;

                float chance = Mathf.Clamp01(drop.dropChance * Combat.ItemDropChanceMultiplier);
                if (lootByItem.TryGetValue(drop.item, out float currentBest))
                {
                    lootByItem[drop.item] = Mathf.Max(currentBest, chance);
                }
                else
                {
                    lootByItem.Add(drop.item, chance);
                }
            }
        }

        List<AreaLootPreviewEntry> entries = new List<AreaLootPreviewEntry>();
        foreach (KeyValuePair<ItemConfig, float> pair in lootByItem)
        {
            entries.Add(new AreaLootPreviewEntry { item = pair.Key, bestChance = pair.Value });
        }

        entries.Sort((left, right) => right.bestChance.CompareTo(left.bestChance));
        return entries;
    }

    private int CountUniqueEnemiesInArea(GameAreaDefinition areaDef)
    {
        if (areaDef == null || areaDef.possibleEnemies == null) return 0;

        HashSet<string> uniqueNames = new HashSet<string>();
        foreach (EnemyConfig enemy in areaDef.possibleEnemies)
        {
            if (enemy == null || string.IsNullOrWhiteSpace(enemy.enemyName)) continue;
            uniqueNames.Add(enemy.enemyName.Trim());
        }

        return uniqueNames.Count;
    }

    private int CountDefeatedUniqueEnemiesInArea(GameAreaDefinition areaDef)
    {
        if (areaDef == null || combat == null || areaDef.possibleEnemies == null) return 0;

        HashSet<string> defeatedNames = new HashSet<string>();
        foreach (EnemyConfig enemy in areaDef.possibleEnemies)
        {
            if (enemy == null || string.IsNullOrWhiteSpace(enemy.enemyName)) continue;
            string enemyName = enemy.enemyName.Trim();
            if (combat.KilledUniqueEnemies.Contains(enemyName)) defeatedNames.Add(enemyName);
        }

        return defeatedNames.Count;
    }

    private int GetRequiredKillsPerEnemy(GameAreaDefinition areaDef)
    {
        return areaDef == null ? 0 : Mathf.Max(0, areaDef.requiredKillsPerEnemyToUnlock);
    }

    private int CountEnemiesMeetingKillRequirement(GameAreaDefinition areaDef, int requiredKills)
    {
        if (areaDef == null || combat == null || areaDef.possibleEnemies == null || requiredKills <= 0) return 0;

        HashSet<string> processedNames = new HashSet<string>();
        int count = 0;
        foreach (EnemyConfig enemy in areaDef.possibleEnemies)
        {
            if (enemy == null || string.IsNullOrWhiteSpace(enemy.enemyName)) continue;
            string enemyName = enemy.enemyName.Trim();
            if (!processedNames.Add(enemyName)) continue;
            if (combat.GetEnemyKillCount(enemyName) >= requiredKills) count++;
        }

        return count;
    }

    private void AppendEnemyKillRequirementProgress(List<string> lines, GameAreaDefinition areaDef, int requiredKills)
    {
        if (lines == null || areaDef == null || areaDef.possibleEnemies == null || requiredKills <= 0) return;

        HashSet<string> processedNames = new HashSet<string>();
        foreach (EnemyConfig enemy in areaDef.possibleEnemies)
        {
            if (enemy == null || string.IsNullOrWhiteSpace(enemy.enemyName)) continue;
            string enemyName = enemy.enemyName.Trim();
            if (!processedNames.Add(enemyName)) continue;

            int currentKills = combat != null ? combat.GetEnemyKillCount(enemyName) : 0;
            lines.Add($"- {enemyName}: {Mathf.Min(currentKills, requiredKills)}/{requiredKills}");
        }
    }

    private string BuildAreaPreviewStatus(GameAreaDefinition areaDef, bool isUnlocked)
    {
        if (areaDef == null) return "STATUS:\n- Unknown";

        List<string> lines = new List<string> { $"STATUS: {(isUnlocked ? "READY" : "LOCKED")}" };
        int areaIndex = Array.IndexOf(areaDefinitions, areaDef);

        if (!isUnlocked && areaDef.requiredPreviousAreaIndex >= 0 && areaDef.requiredPreviousAreaIndex < areaDefinitions.Length)
        {
            GameAreaDefinition previousArea = areaDefinitions[areaDef.requiredPreviousAreaIndex];
            int requiredKills = GetRequiredKillsPerEnemy(areaDef);
            if (requiredKills > 0)
            {
                int totalRequired = CountUniqueEnemiesInArea(previousArea);
                int completedEnemies = CountEnemiesMeetingKillRequirement(previousArea, requiredKills);

                lines.Add($"Defeat each enemy in {GetAreaDisplayName(previousArea)} {requiredKills} times.");
                if (totalRequired > 0) lines.Add($"Progress: {completedEnemies}/{totalRequired} enemies complete");
                AppendEnemyKillRequirementProgress(lines, previousArea, requiredKills);
                return string.Join("\n", lines);
            }

            int legacyTotalRequired = CountUniqueEnemiesInArea(previousArea);
            int defeatedRequired = combat != null ? Mathf.Min(combat.GetUniqueKillsInArea(areaDef.requiredPreviousAreaIndex), legacyTotalRequired) : 0;

            lines.Add($"Clear all unique enemies in {GetAreaDisplayName(previousArea)}.");
            if (legacyTotalRequired > 0) lines.Add($"Progress: {defeatedRequired}/{legacyTotalRequired} defeated");
            return string.Join("\n", lines);
        }

        GameAreaDefinition nextArea = GetNextAreaDefinition(areaIndex);
        if (nextArea != null && nextArea.requiredPreviousAreaIndex == areaIndex)
        {
            int requiredKills = GetRequiredKillsPerEnemy(nextArea);
            if (requiredKills > 0)
            {
                int totalInArea = CountUniqueEnemiesInArea(areaDef);
                int completedEnemies = CountEnemiesMeetingKillRequirement(areaDef, requiredKills);
                if (totalInArea > 0)
                {
                    lines.Add($"Unlock {GetAreaDisplayName(nextArea)} by defeating each enemy here {requiredKills} times.");
                    lines.Add($"Progress: {completedEnemies}/{totalInArea} enemies complete");
                    AppendEnemyKillRequirementProgress(lines, areaDef, requiredKills);
                    return string.Join("\n", lines);
                }
            }
            else if (nextArea.requireAllUniqueEnemiesDefeated)
            {
                int totalInArea = CountUniqueEnemiesInArea(areaDef);
                int defeatedInArea = Mathf.Min(CountDefeatedUniqueEnemiesInArea(areaDef), totalInArea);
                if (totalInArea > 0)
                {
                    lines.Add($"Unlock {GetAreaDisplayName(nextArea)} by defeating every unique enemy here.");
                    lines.Add($"Progress: {defeatedInArea}/{totalInArea} defeated");
                    return string.Join("\n", lines);
                }
            }
        }

        if (isUnlocked && areaDef != null && areaDef.bossEnemy != null)
        {
            if (combat != null && combat.IsBossCleared(areaDef.bossEnemy)) lines.Add("Boss Status: Cleared. Echoes can still appear here.");
            else lines.Add("Boss Status: First-clear boss awaits in this area.");
            return string.Join("\n", lines);
        }

        lines.Add("You can travel to this area now.");
        return string.Join("\n", lines);
    }

    private GameAreaDefinition GetNextAreaDefinition(int areaIndex)
    {
        int nextIndex = areaIndex + 1;
        if (nextIndex < 0 || nextIndex >= areaDefinitions.Length) return null;
        return areaDefinitions[nextIndex];
    }

    private string BuildAreaPreviewDetails(GameAreaDefinition areaDef, List<EnemyConfig> enemies, bool isUnlocked)
    {
        List<string> lines = new List<string> { BuildAreaPreviewStatus(areaDef, isUnlocked), "" };

        if (areaDef != null && areaDef.bossEnemy != null)
        {
            EnemyConfig boss = areaDef.bossEnemy;
            bool bossCleared = combat != null && combat.IsBossCleared(boss);
            lines.Add("Boss:");
            lines.Add($"- {boss.enemyName} {(bossCleared ? "[Cleared]" : "[Undefeated]")} | Lv.{boss.level}");
            if (!string.IsNullOrWhiteSpace(boss.bossTheme)) lines.Add($"  Theme: {boss.bossTheme}");
            if (!string.IsNullOrWhiteSpace(boss.bossPassiveName)) lines.Add($"  Passive: {boss.bossPassiveName}");
            string rewardSummary = combat != null ? combat.GetBossFirstClearRewardSummary(boss) : string.Empty;
            if (!string.IsNullOrWhiteSpace(rewardSummary)) lines.Add($"  First Clear: {rewardSummary}");
            lines.Add(string.Empty);
        }

        lines.Add("Enemies:");
        if (enemies == null || enemies.Count == 0)
        {
            lines.Add("- None");
        }
        else
        {
            foreach (EnemyConfig enemy in enemies)
            {
                if (enemy == null) continue;

                string enemyName = string.IsNullOrWhiteSpace(enemy.enemyName) ? "Unknown Enemy" : enemy.enemyName.Trim();
                lines.Add($"- {enemyName} (Lv.{enemy.level}) | Gold {enemy.minGoldReward}-{enemy.maxGoldReward}");
            }
        }

        return string.Join("\n", lines);
    }

    private string BuildAreaPreviewSummary(GameAreaDefinition areaDef, List<EnemyConfig> enemies, List<AreaLootPreviewEntry> lootEntries, bool isUnlocked)
    {
        List<string> lines = new List<string>
        {
            isUnlocked ? "Status: ready" : "Status: locked"
        };

        if (areaDef != null && areaDef.bossEnemy != null)
        {
            bool bossCleared = combat != null && combat.IsBossCleared(areaDef.bossEnemy);
            lines.Add($"Boss: {areaDef.bossEnemy.enemyName} ({(bossCleared ? "cleared" : "undefeated")})");
        }

        int enemyCount = enemies != null ? enemies.Count : 0;
        int lootCount = lootEntries != null ? lootEntries.Count : 0;
        lines.Add($"Enemies: {enemyCount}");
        lines.Add($"Loot: {lootCount}");

        if (!isUnlocked && areaDef != null)
        {
            lines.Add("Unlock: requirements pending");
        }

        return string.Join("\n", lines);
    }

    private void ConfigureAreaPreviewTooltip(GameAreaDefinition areaDef, List<EnemyConfig> enemies, bool isUnlocked)
    {
        Func<TooltipContent> resolver = () => new TooltipContent(
            areaDef != null ? GetAreaDisplayName(areaDef) : "Area",
            BuildAreaPreviewDetails(areaDef, enemies, isUnlocked));

        AttachDynamicTooltip(areaPreviewRefs.areaNameText, resolver);

        if (areaEnemyListScrollRect != null)
        {
            Graphic scrollGraphic = areaEnemyListScrollRect.GetComponent<Graphic>();
            if (scrollGraphic != null) AttachDynamicTooltip(scrollGraphic, resolver);
        }
        else
        {
            AttachDynamicTooltip(areaPreviewRefs.enemiesListText, resolver);
        }
    }

    private void UpdateAreaPreviewTravelButton(bool isUnlocked)
    {
        if (areaPreviewRefs.travelButton != null) areaPreviewRefs.travelButton.interactable = isUnlocked;
        TextMeshProUGUI buttonLabel = areaPreviewRefs.travelButton != null ? areaPreviewRefs.travelButton.GetComponentInChildren<TextMeshProUGUI>() : null;
        if (buttonLabel != null) buttonLabel.text = isUnlocked ? "TRAVEL" : "LOCKED";
    }

    private void EnsureAreaEnemyListScrollView()
    {
        if (areaPreviewRefs.enemiesListText == null) return;

        RectTransform contentRect = areaPreviewRefs.enemiesListText.rectTransform;
        if (contentRect == null) return;

        ScrollRect existingScroll = contentRect.GetComponentInParent<ScrollRect>();
        if (existingScroll != null)
        {
            areaEnemyListScrollRect = existingScroll;
            ConfigureAreaEnemyListScrollRect(areaEnemyListScrollRect, contentRect);
            return;
        }

        Transform originalParent = contentRect.parent;
        if (originalParent == null) return;

        int siblingIndex = contentRect.GetSiblingIndex();
        Vector2 anchorMin = contentRect.anchorMin;
        Vector2 anchorMax = contentRect.anchorMax;
        Vector2 pivot = contentRect.pivot;
        Vector2 anchoredPosition = contentRect.anchoredPosition;
        Vector2 sizeDelta = contentRect.sizeDelta;

        GameObject scrollObject = new GameObject("EnemyListScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
        scrollObject.transform.SetParent(originalParent, false);
        scrollObject.transform.SetSiblingIndex(siblingIndex);

        RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = anchorMin;
        scrollRectTransform.anchorMax = anchorMax;
        scrollRectTransform.pivot = pivot;
        scrollRectTransform.anchoredPosition = anchoredPosition;
        scrollRectTransform.sizeDelta = sizeDelta;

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
        viewportRect.pivot = new Vector2(0.5f, 0.5f);

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = Color.clear;
        viewportImage.raycastTarget = true;

        contentRect.SetParent(viewportObject.transform, false);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, sizeDelta.y);

        areaEnemyListScrollRect = scrollObject.GetComponent<ScrollRect>();
        areaEnemyListScrollRect.viewport = viewportRect;
        ConfigureAreaEnemyListScrollRect(areaEnemyListScrollRect, contentRect);
    }

    private void ConfigureAreaEnemyListScrollRect(ScrollRect scrollRect, RectTransform contentRect)
    {
        if (scrollRect == null || contentRect == null) return;

        scrollRect.content = contentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 28f;

        if (scrollRect.viewport == null)
        {
            RectTransform viewport = contentRect.parent as RectTransform;
            if (viewport != null) scrollRect.viewport = viewport;
        }

        if (areaPreviewRefs.enemiesListText != null)
        {
            areaPreviewRefs.enemiesListText.raycastTarget = false;
            areaPreviewRefs.enemiesListText.overflowMode = TextOverflowModes.Overflow;
            areaPreviewRefs.enemiesListText.textWrappingMode = TextWrappingModes.Normal;
            areaPreviewRefs.enemiesListText.margin = new Vector4(0f, 14f, 0f, 14f);
        }
    }

    private void UpdateAreaEnemyListScrollSize()
    {
        if (areaPreviewRefs.enemiesListText == null) return;

        RectTransform contentRect = areaPreviewRefs.enemiesListText.rectTransform;
        RectTransform viewportRect = areaEnemyListScrollRect != null ? areaEnemyListScrollRect.viewport : (contentRect.parent as RectTransform);
        float viewportWidth = viewportRect != null && viewportRect.rect.width > 1f ? viewportRect.rect.width : contentRect.rect.width;
        float viewportHeight = viewportRect != null ? viewportRect.rect.height : 0f;
        const float verticalPadding = 28f;
        float contentWidth = Mathf.Max(1f, viewportWidth);

        contentRect.offsetMin = new Vector2(0f, contentRect.offsetMin.y);
        contentRect.offsetMax = new Vector2(0f, contentRect.offsetMax.y);
        contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentWidth);
        areaPreviewRefs.enemiesListText.ForceMeshUpdate();

        Vector2 preferredSize = areaPreviewRefs.enemiesListText.GetPreferredValues(areaPreviewRefs.enemiesListText.text, contentWidth, Mathf.Infinity);
        float contentHeight = preferredSize.y + verticalPadding;
        bool needsScroll = contentHeight > viewportHeight;

        areaPreviewRefs.enemiesListText.alignment = needsScroll ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
        contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewportHeight, contentHeight));
        contentRect.anchoredPosition = Vector2.zero;

        if (areaEnemyListScrollRect != null)
        {
            areaEnemyListScrollRect.verticalNormalizedPosition = 1f;
        }

        Canvas.ForceUpdateCanvases();
    }

    private void RebuildAreaLootGrid(List<AreaLootPreviewEntry> lootEntries)
    {
        if (areaPreviewRefs.lootGridParent == null) return;

        EnsureAreaLootGridScrollView();

        for (int i = areaPreviewRefs.lootGridParent.childCount - 1; i >= 0; i--)
        {
            Transform child = areaPreviewRefs.lootGridParent.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }

        if (lootEntries == null || lootEntries.Count == 0)
        {
            CreateAreaLootPlaceholder("No loot");
            UpdateAreaLootGridScrollSize();
            return;
        }

        foreach (AreaLootPreviewEntry entry in lootEntries)
        {
            if (entry.item == null) continue;
            CreateAreaLootEntry(entry);
        }

        UpdateAreaLootGridScrollSize();
    }

    private void EnsureAreaLootGridScrollView()
    {
        RectTransform contentRect = areaPreviewRefs.lootGridParent as RectTransform;
        if (contentRect == null) return;

        ScrollRect existingScroll = contentRect.GetComponentInParent<ScrollRect>();
        if (existingScroll != null)
        {
            areaLootScrollRect = existingScroll;
            ConfigureAreaLootScrollRect(areaLootScrollRect, contentRect);
            return;
        }

        Transform originalParent = contentRect.parent;
        if (originalParent == null) return;

        int siblingIndex = contentRect.GetSiblingIndex();
        Vector2 anchorMin = contentRect.anchorMin;
        Vector2 anchorMax = contentRect.anchorMax;
        Vector2 pivot = contentRect.pivot;
        Vector2 anchoredPosition = contentRect.anchoredPosition;
        Vector2 sizeDelta = contentRect.sizeDelta;

        GameObject scrollObject = new GameObject("LootGridScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
        scrollObject.transform.SetParent(originalParent, false);
        scrollObject.transform.SetSiblingIndex(siblingIndex);

        RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = anchorMin;
        scrollRectTransform.anchorMax = anchorMax;
        scrollRectTransform.pivot = pivot;
        scrollRectTransform.anchoredPosition = anchoredPosition;
        scrollRectTransform.sizeDelta = sizeDelta;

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
        viewportRect.pivot = new Vector2(0.5f, 0.5f);

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = Color.clear;
        viewportImage.raycastTarget = true;

        contentRect.SetParent(viewportObject.transform, false);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, sizeDelta.y);

        areaLootScrollRect = scrollObject.GetComponent<ScrollRect>();
        areaLootScrollRect.viewport = viewportRect;
        ConfigureAreaLootScrollRect(areaLootScrollRect, contentRect);
    }

    private void ConfigureAreaLootScrollRect(ScrollRect scrollRect, RectTransform contentRect)
    {
        if (scrollRect == null || contentRect == null) return;

        scrollRect.content = contentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 28f;

        if (scrollRect.viewport == null)
        {
            RectTransform viewport = contentRect.parent as RectTransform;
            if (viewport != null) scrollRect.viewport = viewport;
        }
    }

    private void UpdateAreaLootGridScrollSize()
    {
        RectTransform contentRect = areaPreviewRefs.lootGridParent as RectTransform;
        if (contentRect == null) return;

        GridLayoutGroup grid = areaPreviewRefs.lootGridParent.GetComponent<GridLayoutGroup>();
        if (grid == null) return;

        RectTransform viewportRect = areaLootScrollRect != null ? areaLootScrollRect.viewport : (contentRect.parent as RectTransform);
        float viewportWidth = viewportRect != null && viewportRect.rect.width > 1f ? viewportRect.rect.width : contentRect.rect.width;
        float contentWidth = Mathf.Max(1f, viewportWidth);
        contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentWidth);

        int childCount = areaPreviewRefs.lootGridParent.childCount;
        int columns = CalculateAreaLootGridColumnCount(grid, contentWidth, childCount);
        int rows = childCount <= 0 ? 0 : Mathf.CeilToInt(childCount / (float)Mathf.Max(1, columns));
        float height = grid.padding.top + grid.padding.bottom;
        if (rows > 0)
        {
            height += rows * grid.cellSize.y;
            height += Mathf.Max(0, rows - 1) * grid.spacing.y;
        }

        float minHeight = viewportRect != null ? viewportRect.rect.height : 0f;
        contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(minHeight, height));
        contentRect.anchoredPosition = Vector2.zero;

        if (areaLootScrollRect != null)
        {
            areaLootScrollRect.verticalNormalizedPosition = 1f;
        }

        Canvas.ForceUpdateCanvases();
    }

    private int CalculateAreaLootGridColumnCount(GridLayoutGroup grid, float contentWidth, int childCount)
    {
        if (grid == null) return Mathf.Max(1, childCount);

        if (grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
        {
            return Mathf.Max(1, grid.constraintCount);
        }

        if (grid.constraint == GridLayoutGroup.Constraint.FixedRowCount)
        {
            int rows = Mathf.Max(1, grid.constraintCount);
            return Mathf.Max(1, Mathf.CeilToInt(childCount / (float)rows));
        }

        float availableWidth = Mathf.Max(1f, contentWidth - grid.padding.left - grid.padding.right);
        float cellWidth = Mathf.Max(1f, grid.cellSize.x);
        float stride = cellWidth + Mathf.Max(0f, grid.spacing.x);
        return Mathf.Max(1, Mathf.FloorToInt((availableWidth + grid.spacing.x) / stride));
    }

    private void CreateAreaLootPlaceholder(string message)
    {
        GameObject go = new GameObject("LootPlaceholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        go.transform.SetParent(areaPreviewRefs.lootGridParent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(180f, 48f);

        LayoutElement layout = go.GetComponent<LayoutElement>();
        layout.preferredWidth = 180f;
        layout.preferredHeight = 48f;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        ApplyAreaPreviewTextStyle(tmp, 20f, TextAlignmentOptions.Center);
        tmp.text = message;
        tmp.color = new Color(0f, 0f, 0f, 0.7f);
    }

    private void CreateAreaLootEntry(AreaLootPreviewEntry entry)
    {
        GameObject prefab = equipmentPanelRefs != null ? equipmentPanelRefs.itemSlotPrefab : null;
        GameObject root = prefab != null
            ? Instantiate(prefab, areaPreviewRefs.lootGridParent)
            : new GameObject($"Loot_{entry.item.itemName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        root.transform.SetParent(areaPreviewRefs.lootGridParent, false);
        root.name = $"Loot_{entry.item.itemName}";

        RectTransform rootRect = root.GetComponent<RectTransform>();
        if (rootRect != null && prefab == null) rootRect.sizeDelta = new Vector2(128f, 150f);

        LayoutElement layout = root.GetComponent<LayoutElement>() ?? root.AddComponent<LayoutElement>();
        if (rootRect != null)
        {
            layout.preferredWidth = rootRect.rect.width > 1f ? rootRect.rect.width : 128f;
            layout.preferredHeight = rootRect.rect.height > 1f ? rootRect.rect.height : 128f;
        }

        Image rootImage = root.GetComponent<Image>();
        if (rootImage != null) rootImage.raycastTarget = true;

        Outline rarityOutline = root.GetComponent<Outline>() ?? root.AddComponent<Outline>();
        rarityOutline.effectColor = GetAreaPreviewLootBorderColor(entry.item != null ? entry.item.rarity : ItemRarity.Common);
        rarityOutline.effectDistance = new Vector2(3f, 3f);
        rarityOutline.useGraphicAlpha = false;

        Image iconImage = FindAreaLootSlotIconImage(root);
        GameSceneUIStyler.SetItemIcon(iconImage, entry.item.itemIcon);
        if (iconImage != null)
        {
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
        }

        TextMeshProUGUI chanceText = GetOrCreateAreaLootChanceText(root, out bool createdChanceText);
        ConfigureAreaLootChanceText(chanceText, FormatDropChancePercent(entry.bestChance), createdChanceText);

        Button button = root.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = true;
        }

        ConfigureAreaLootTooltip(root, entry);
    }

    private void ConfigureAreaLootTooltip(GameObject slotRoot, AreaLootPreviewEntry entry)
    {
        if (slotRoot == null || entry.item == null) return;

        EnsureHoverTooltipSystem();

        GameObject hoverObject = EnsureAreaLootHoverTarget(slotRoot);
        HoverTooltipTarget tooltip = hoverObject.GetComponent<HoverTooltipTarget>() ?? hoverObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() => BuildAreaLootTooltip(entry));
    }

    private GameObject EnsureAreaLootHoverTarget(GameObject slotRoot)
    {
        Transform existing = slotRoot.transform.Find("LootHoverTarget");
        GameObject hoverObject = existing != null ? existing.gameObject : new GameObject("LootHoverTarget", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        if (existing == null) hoverObject.transform.SetParent(slotRoot.transform, false);

        RectTransform rect = hoverObject.transform as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        Image image = hoverObject.GetComponent<Image>() ?? hoverObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;

        hoverObject.transform.SetAsLastSibling();
        hoverObject.SetActive(true);
        return hoverObject;
    }

    private Image FindAreaLootSlotIconImage(GameObject slotRoot)
    {
        if (slotRoot == null) return null;

        Transform iconTransform = slotRoot.transform.Find("Icon") ?? slotRoot.transform.Find("Image");
        Image namedIcon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (namedIcon != null) return namedIcon;

        Image rootImage = slotRoot.GetComponent<Image>();
        Image[] images = slotRoot.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image != null && image != rootImage) return image;
        }

        return rootImage;
    }

    private TextMeshProUGUI GetOrCreateAreaLootChanceText(GameObject slotRoot, out bool created)
    {
        created = false;
        if (slotRoot == null) return null;

        Transform textTransform = slotRoot.transform.Find("QtyText") ?? slotRoot.transform.Find("ChanceText");
        TextMeshProUGUI tmp = textTransform != null ? textTransform.GetComponent<TextMeshProUGUI>() : null;
        if (tmp != null) return tmp;

        tmp = slotRoot.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) return tmp;

        GameObject textObject = new GameObject("ChanceText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(slotRoot.transform, false);
        tmp = textObject.GetComponent<TextMeshProUGUI>();
        created = true;

        RectTransform rect = tmp.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-6f, 6f);
        rect.sizeDelta = new Vector2(82f, 34f);
        return tmp;
    }

    private void ConfigureAreaLootChanceText(TextMeshProUGUI tmp, string text, bool created)
    {
        if (tmp == null) return;

        if (created) ApplyAreaPreviewTextStyle(tmp, 16f, TextAlignmentOptions.BottomRight, FontStyles.Bold);
        else
        {
            tmp.fontSize = 16f;
            tmp.alignment = TextAlignmentOptions.BottomRight;
            tmp.fontStyle = FontStyles.Bold;
        }

        tmp.text = text;
        tmp.color = Color.black;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = Color.black;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.gameObject.SetActive(true);
    }

    private Color GetAreaPreviewLootBorderColor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Rare: return new Color32(0x00, 0x3A, 0x8C, 0xFF);
            case ItemRarity.Epic: return new Color32(0x7B, 0x2C, 0xBF, 0xFF);
            case ItemRarity.Ancient: return new Color32(0xD0, 0x00, 0x00, 0xFF);
            case ItemRarity.Mythic: return new Color32(0xD4, 0xA3, 0x00, 0xFF);
            default: return new Color32(0x2E, 0x8B, 0x57, 0xFF);
        }
    }

    private TooltipContent BuildAreaLootTooltip(AreaLootPreviewEntry entry)
    {
        if (entry.item == null) return default;

        string title = $"{entry.item.itemName} [{entry.item.rarity}]";
        List<string> lines = new List<string>();
        lines.Add($"Drop Chance: {FormatDropChancePercent(entry.bestChance)}");
        lines.Add($"Type: {entry.item.category}");

        if (entry.item.category == ItemCategory.Equipment)
        {
            lines.Add($"Slot: {entry.item.slot}");

            if (!string.IsNullOrWhiteSpace(entry.item.setId))
            {
                string setName = string.IsNullOrWhiteSpace(entry.item.setDisplayName) ? entry.item.setId : entry.item.setDisplayName;
                lines.Add($"Set: {setName} ({Mathf.Max(1, entry.item.setPieceCount)} pieces)");
            }

            List<string> stats = new List<string>();
            AddAreaLootStatLine(stats, "HP", entry.item.hpBonus);
            AddAreaLootStatLine(stats, "ATK", entry.item.attackBonus);
            AddAreaLootStatLine(stats, "DEF", entry.item.armorBonus);
            AddAreaLootStatLine(stats, "PEN", entry.item.armorPenetrationBonus);
            AddAreaLootStatLine(stats, "SPD", entry.item.speedBonus);
            AddAreaLootPercentStatLine(stats, "RES", entry.item.effectResistanceBonus);

            if (stats.Count > 0)
            {
                lines.Add("");
                lines.Add("Stats:");
                lines.AddRange(stats);
            }

            if (entry.item.weaponEffect != WeaponEffect.None)
            {
                TooltipContent effectTooltip = GlossaryDatabase.GetWeaponEffectTooltip(entry.item.weaponEffect);
                lines.Add("");
                lines.Add("Special:");
                lines.Add($"- {effectTooltip.Title}: {Mathf.RoundToInt(entry.item.effectChance * 100f)}% proc");
                lines.Add($"- {DescribeAreaLootWeaponEffect(entry.item)}");
            }
        }
        else if (entry.item.category == ItemCategory.Consumable)
        {
            TooltipContent effectTooltip = GlossaryDatabase.GetConsumableTooltip(entry.item.effectType);
            lines.Add("");
            lines.Add("Effect:");
            lines.Add($"- {DescribeAreaLootConsumableEffect(entry.item)}");
            lines.Add($"- {effectTooltip.Body}");
        }
        else
        {
            lines.Add("");
            lines.Add("Material:");
            lines.Add("- Used for selling or collection.");
        }

        if (entry.item.sellPrice > 0)
        {
            lines.Add("");
            lines.Add($"Sell Price: {entry.item.sellPrice}G");
        }

        return new TooltipContent(title, string.Join("\n", lines));
    }

    private string FormatDropChancePercent(float chance)
    {
        float percent = Mathf.Clamp01(chance) * 100f;

        if (percent <= 0f) return "0%";
        if (percent < 1f) return "Under 1%";
        return $"{Mathf.RoundToInt(percent)}%";
    }

    private void AddAreaLootStatLine(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        lines.Add($"- {label}: {GameTextFormatter.FormatSignedWhole(value)}");
    }

    private void AddAreaLootPercentStatLine(List<string> lines, string label, float value)
    {
        if (lines == null || Mathf.Approximately(value, 0f)) return;
        int percent = Mathf.RoundToInt(value * 100f);
        lines.Add($"- {label}: {(percent > 0 ? "+" : string.Empty)}{percent}%");
    }

    private string DescribeAreaLootWeaponEffect(ItemConfig item)
    {
        if (item == null) return "No effect";

        switch (item.weaponEffect)
        {
            case WeaponEffect.Stun: return $"Stuns for {GameTextFormatter.FormatSeconds(item.effectMagnitude)}";
            case WeaponEffect.Blind: return $"Blinds for {GameTextFormatter.FormatSeconds(item.effectMagnitude)}";
            case WeaponEffect.Burn: return $"Burns for {GameTextFormatter.FormatWholeNonZero(item.effectMagnitude)} HP/s";
            case WeaponEffect.Poison: return $"Poisons for {GameTextFormatter.FormatWholeNonZero(item.effectMagnitude)} HP/s";
            case WeaponEffect.Bleed: return $"Bleeds for {GameTextFormatter.FormatWholeNonZero(item.effectMagnitude)} HP/s";
            case WeaponEffect.HealOverTime: return $"Regenerates {GameTextFormatter.FormatWholeNonZero(item.effectMagnitude)} HP/s";
            case WeaponEffect.Execute: return $"Executes below {Mathf.RoundToInt(item.effectMagnitude * 100f)}% HP";
            case WeaponEffect.LowHpDamageBoost: return $"Damage {GameTextFormatter.FormatMultiplierPercent(item.effectMagnitude)} below low HP";
            default: return item.weaponEffect.ToString();
        }
    }

    private string DescribeAreaLootConsumableEffect(ItemConfig item)
    {
        if (item == null) return "No effect";

        switch (item.effectType)
        {
            case ConsumableEffect.HealHP: return $"Restore {GameTextFormatter.FormatWholeNonZero(item.effectAmount)} HP";
            case ConsumableEffect.BuffAttack: return $"ATK {GameTextFormatter.FormatSignedWhole(item.effectAmount)} for {GameTextFormatter.FormatSeconds(item.effectDuration)}";
            case ConsumableEffect.BuffSpeed: return $"SPD {GameTextFormatter.FormatSignedWhole(item.effectAmount)} for {GameTextFormatter.FormatSeconds(item.effectDuration)}";
            case ConsumableEffect.BuffMaxHP: return $"Max HP {GameTextFormatter.FormatSignedWhole(item.effectAmount)} for {GameTextFormatter.FormatSeconds(item.effectDuration)}";
            default: return "No usable effect";
        }
    }

    private void ApplyAreaPreviewTextStyle(TextMeshProUGUI target, float fontSize, TextAlignmentOptions alignment, FontStyles fontStyle = FontStyles.Normal)
    {
        if (target == null) return;

        TMP_FontAsset fontAsset = null;
        Material fontMaterial = null;

        if (areaPreviewRefs.areaNameText != null)
        {
            fontAsset = areaPreviewRefs.areaNameText.font;
            fontMaterial = areaPreviewRefs.areaNameText.fontSharedMaterial;
        }
        else if (areaPreviewRefs.enemiesListText != null)
        {
            fontAsset = areaPreviewRefs.enemiesListText.font;
            fontMaterial = areaPreviewRefs.enemiesListText.fontSharedMaterial;
        }
        else if (combatPanelRefs != null && combatPanelRefs.playerNameText != null)
        {
            fontAsset = combatPanelRefs.playerNameText.font;
            fontMaterial = combatPanelRefs.playerNameText.fontSharedMaterial;
        }

        if (fontAsset != null) target.font = fontAsset;
        if (fontMaterial != null) target.fontSharedMaterial = fontMaterial;

        target.fontSize = fontSize;
        target.color = Color.black;
        target.alignment = alignment;
        target.fontStyle = fontStyle;
        target.textWrappingMode = TextWrappingModes.Normal;
        target.overflowMode = TextOverflowModes.Ellipsis;
        target.raycastTarget = false;
    }

    private void UpdateInfoPanelText() {
        SafeUI(() => {
            if (combat == null) return;
            EnsureInfoPanelStatTextRefs();

            if (infoLevelExpText != null) {
                infoLevelExpText.text = "";
                if (infoLevelExpText.gameObject.activeSelf) infoLevelExpText.gameObject.SetActive(false);
            }

            if (infoCurrencyText != null) {
                infoCurrencyText.text = "";
                if (infoCurrencyText.gameObject.activeSelf) infoCurrencyText.gameObject.SetActive(false);
            }

            if (infoHpText != null) infoHpText.text = $"HP: {GameTextFormatter.FormatWholeNonZero(combat.PlayerHP)}/{GameTextFormatter.FormatWholeNonZero(combat.GetEffectivePlayerMaxHP())}";
            if (infoAtkText != null) infoAtkText.text = $"ATK: {GameTextFormatter.FormatWholeNonZero(combat.GetEffectivePlayerAttack())}";
            if (infoArmorText != null) infoArmorText.text = $"DEF: {GameTextFormatter.FormatWholeNonZero(combat.GetEffectivePlayerArmor())}";
            if (infoArmorPenText != null) infoArmorPenText.text = $"PEN: {GameTextFormatter.FormatWholeNonZero(combat.GetEffectivePlayerArmorPenetration())}";
            if (infoSpeedText != null) infoSpeedText.text = $"SPD: {GameTextFormatter.FormatWholeNonZero(combat.GetEffectivePlayerSpeed())}";
            if (infoCritText != null) {
                int effectiveCrit = Mathf.RoundToInt(combat.GetEffectivePlayerCrit() * 100f);
                int rawCrit = Mathf.RoundToInt(combat.GetRawPlayerCrit() * 100f);
                infoCritText.text = rawCrit > effectiveCrit + 1 ? $"CRT: {effectiveCrit}% (RAW {rawCrit}%)" : $"CRT: {effectiveCrit}%";
            }
            if (infoCritDmgText != null) {
                int critDamage = Mathf.RoundToInt(combat.GetPlayerCritDamage() * 100f);
                int overflowCritDamage = Mathf.RoundToInt(combat.GetPlayerCritOverflowBonus() * 100f);
                infoCritDmgText.text = overflowCritDamage > 0 ? $"CDMG: {critDamage}% (+{overflowCritDamage}% OVR)" : $"CDMG: {critDamage}%";
            }
            if (infoDoubleText != null) {
                int effectiveDouble = Mathf.RoundToInt(combat.GetEffectivePlayerDouble() * 100f);
                int rawDouble = Mathf.RoundToInt(combat.GetRawPlayerDouble() * 100f);
                int comboOverflow = Mathf.RoundToInt(combat.GetPlayerComboOverflowBonus() * 100f);
                string comboSuffix = comboOverflow > 0 ? $" | 2ND +{comboOverflow}%" : "";
                infoDoubleText.text = rawDouble > effectiveDouble + 1 ? $"DOUBLE: {effectiveDouble}% (RAW {rawDouble}%){comboSuffix}" : $"DOUBLE: {effectiveDouble}%{comboSuffix}";
            }
            if (infoDodgeText != null) infoDodgeText.text = $"DODGE: {Mathf.RoundToInt(combat.GetEffectivePlayerDodge()*100)}%";
            if (infoAccText != null) infoAccText.text = $"ACC: {Mathf.RoundToInt(combat.GetEffectivePlayerAccuracy()*100)}%";
            if (infoEffectResistText != null) infoEffectResistText.text = $"RES: {Mathf.RoundToInt(combat.GetEffectivePlayerEffectResistance()*100)}%";
        });
    }

    private void EnsureManualNavigationAndAchievementsUi()
    {
        if (manualAchievementsPanel != null) return;
        if (returnToMainMenuButton != null) BindButton(returnToMainMenuButton, ReturnToMainMenuFromGame, "return_menu");

        manualAchievementsPanel = new ManualAchievementsPanel(
            openAchievementsButton,
            achievementsPanelObject,
            closeAchievementsButton,
            achievementsListParent,
            achievementsScrollRect,
            achievementEntryPrefab,
            BuildAchievementViewData,
            () => PlayUISFX(clickSound));
        manualAchievementsPanel.Bind();
    }

    public void OpenAchievementsPanel()
    {
        EnsureManualNavigationAndAchievementsUi();
        manualAchievementsPanel?.Show();
    }

    public void CloseAchievementsPanel()
    {
        manualAchievementsPanel?.Hide();
    }

    public void ReturnToMainMenuButtonClicked()
    {
        ReturnToMainMenuFromGame();
    }

    private IReadOnlyList<AchievementViewData> BuildAchievementViewData()
    {
        AchievementDefinition[] definitions = GetEffectiveAchievementDefinitions();
        List<AchievementViewData> achievements = new List<AchievementViewData>();
        if (definitions == null) return achievements;

        for (int i = 0; i < definitions.Length; i++)
        {
            AchievementDefinition definition = definitions[i];
            if (definition == null) continue;

            int target = Mathf.Max(1, definition.targetValue);
            int current = GetAchievementCurrentValue(definition.metric);
            bool unlocked = current >= target;

            achievements.Add(new AchievementViewData
            {
                id = GetAchievementRuntimeId(definition, i),
                title = string.IsNullOrWhiteSpace(definition.title) ? "Achievement" : definition.title.Trim(),
                description = string.IsNullOrWhiteSpace(definition.description) ? "Keep playing to unlock this achievement." : definition.description.Trim(),
                icon = ResolveAchievementIcon(definition),
                isUnlocked = unlocked,
                currentValue = current,
                targetValue = target,
                progressText = FormatAchievementProgress(current, target)
            });
        }

        return achievements;
    }

    private AchievementDefinition[] GetEffectiveAchievementDefinitions()
    {
        AchievementDefinition[] baseline = achievementDefinitions != null && achievementDefinitions.Length > 0
            ? achievementDefinitions
            : GetDefaultAchievementDefinitions();

        return MergeAchievementDefinitions(baseline, GetSupplementalAchievementDefinitions());
    }

    private AchievementDefinition[] GetDefaultAchievementDefinitions()
    {
        return new[]
        {
            new AchievementDefinition { id = "first_adventure", title = "First Adventure", description = "Create or load a character.", metric = AchievementMetric.HasCharacter, targetValue = 1 },
            new AchievementDefinition { id = "level_5", title = "Growing Strong", description = "Reach player level 5.", metric = AchievementMetric.PlayerLevel, targetValue = 5 },
            new AchievementDefinition { id = "level_10", title = "Veteran Delver", description = "Reach player level 10.", metric = AchievementMetric.PlayerLevel, targetValue = 10 },
            new AchievementDefinition { id = "gold_500", title = "Full Coin Pouch", description = "Hold 500 gold at once.", metric = AchievementMetric.GoldOwned, targetValue = 500 },
            new AchievementDefinition { id = "unique_5", title = "Field Notes", description = "Defeat 5 different enemy types.", metric = AchievementMetric.UniqueEnemiesDefeated, targetValue = 5 },
            new AchievementDefinition { id = "kills_30", title = "Hunter's Rhythm", description = "Defeat 30 enemies in total.", metric = AchievementMetric.TotalEnemyKills, targetValue = 30 },
            new AchievementDefinition { id = "area_5", title = "Road Opener", description = "Reach area index 5 or deeper.", metric = AchievementMetric.AreaReached, targetValue = 5 },
            new AchievementDefinition { id = "boss_1", title = "Boss Breaker", description = "Clear one boss for the first time.", metric = AchievementMetric.BossesCleared, targetValue = 1 }
        };
    }

    private AchievementDefinition[] GetSupplementalAchievementDefinitions()
    {
        return new[]
        {
            new AchievementDefinition { id = "kills_1", title = "First Blood", description = "Defeat your first enemy.", metric = AchievementMetric.TotalEnemyKills, targetValue = 1 },
            new AchievementDefinition { id = "perfect_strike_1", title = "Perfect Strike", description = "Land a perfect timing strike for the first time.", metric = AchievementMetric.PerfectStrikes, targetValue = 1 },
            new AchievementDefinition { id = "skill_point_1", title = "First Skill Point", description = "Earn your first Skill Tree SP.", metric = AchievementMetric.SkillTreePointsEarned, targetValue = 1 },
            new AchievementDefinition { id = "death_1", title = "Lesson Learned", description = "Die for the first time.", metric = AchievementMetric.PlayerDeaths, targetValue = 1 },
            new AchievementDefinition { id = "shop_purchase_1", title = "First Purchase", description = "Buy an item from a shop for the first time.", metric = AchievementMetric.ShopPurchases, targetValue = 1 },
            new AchievementDefinition { id = "item_rare_1", title = "Rare Find", description = "Receive a Rare item for the first time.", metric = AchievementMetric.RareItemsReceived, targetValue = 1 },
            new AchievementDefinition { id = "item_epic_1", title = "Epic Find", description = "Receive an Epic item for the first time.", metric = AchievementMetric.EpicItemsReceived, targetValue = 1 },
            new AchievementDefinition { id = "item_ancient_1", title = "Ancient Find", description = "Receive an Ancient item for the first time.", metric = AchievementMetric.AncientItemsReceived, targetValue = 1 },
            new AchievementDefinition { id = "item_mythic_1", title = "Mythic Find", description = "Receive a Mythic item for the first time.", metric = AchievementMetric.MythicItemsReceived, targetValue = 1 },
            new AchievementDefinition { id = "soul_rare_1", title = "Rare Soul", description = "Awaken a Rare soul for the first time.", metric = AchievementMetric.RareSoulsReceived, targetValue = 1 },
            new AchievementDefinition { id = "soul_epic_1", title = "Epic Soul", description = "Awaken an Epic soul for the first time.", metric = AchievementMetric.EpicSoulsReceived, targetValue = 1 },
            new AchievementDefinition { id = "soul_legend_1", title = "Legend Soul", description = "Awaken a Legend soul for the first time.", metric = AchievementMetric.LegendSoulsReceived, targetValue = 1 },
            new AchievementDefinition { id = "soul_ancient_1", title = "Ancient Soul", description = "Awaken an Ancient soul for the first time.", metric = AchievementMetric.AncientSoulsReceived, targetValue = 1 },
            new AchievementDefinition { id = "soul_mythic_1", title = "Mythic Soul", description = "Awaken a Mythic soul for the first time.", metric = AchievementMetric.MythicSoulsReceived, targetValue = 1 }
        };
    }

    private AchievementDefinition[] MergeAchievementDefinitions(AchievementDefinition[] baseline, AchievementDefinition[] supplemental)
    {
        List<AchievementDefinition> merged = new List<AchievementDefinition>();
        HashSet<string> seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddAchievementDefinitions(merged, seenIds, baseline);
        AddAchievementDefinitions(merged, seenIds, supplemental);

        return merged.ToArray();
    }

    private void AddAchievementDefinitions(List<AchievementDefinition> target, HashSet<string> seenIds, AchievementDefinition[] source)
    {
        if (target == null || source == null) return;

        for (int i = 0; i < source.Length; i++)
        {
            AchievementDefinition definition = source[i];
            if (definition == null) continue;

            string id = !string.IsNullOrWhiteSpace(definition.id)
                ? definition.id.Trim()
                : $"{definition.metric}_{Mathf.Max(1, definition.targetValue)}_{i}";

            if (!seenIds.Add(id)) continue;
            target.Add(definition);
        }
    }

    private int GetAchievementCurrentValue(AchievementMetric metric)
    {
        if (combat == null) return 0;

        switch (metric)
        {
            case AchievementMetric.HasCharacter:
                return combat.CurrentClass != null ? 1 : 0;
            case AchievementMetric.PlayerLevel:
                return combat.PlayerLevel;
            case AchievementMetric.GoldOwned:
                return combat.Coins;
            case AchievementMetric.TotalEnemyKills:
                return GetTotalEnemyKillCount();
            case AchievementMetric.UniqueEnemiesDefeated:
                return combat.KilledUniqueEnemies != null ? combat.KilledUniqueEnemies.Count : 0;
            case AchievementMetric.AreaReached:
                return GetDeepestKnownAreaIndex();
            case AchievementMetric.BossesCleared:
                return combat.GetSavedClearedBossIds() != null ? combat.GetSavedClearedBossIds().Count : 0;
            case AchievementMetric.PerfectStrikes:
                return achievementPerfectStrikes;
            case AchievementMetric.SkillTreePointsEarned:
                return achievementSkillTreePointsEarned;
            case AchievementMetric.PlayerDeaths:
                return achievementPlayerDeaths;
            case AchievementMetric.ShopPurchases:
                return achievementShopPurchases;
            case AchievementMetric.RareItemsReceived:
                return achievementRareItemsReceived;
            case AchievementMetric.EpicItemsReceived:
                return achievementEpicItemsReceived;
            case AchievementMetric.AncientItemsReceived:
                return achievementAncientItemsReceived;
            case AchievementMetric.MythicItemsReceived:
                return achievementMythicItemsReceived;
            case AchievementMetric.RareSoulsReceived:
                return CountUnlockedSoulsByRarity(UpgradeRarity.Rare);
            case AchievementMetric.EpicSoulsReceived:
                return CountUnlockedSoulsByRarity(UpgradeRarity.Epic);
            case AchievementMetric.LegendSoulsReceived:
                return CountUnlockedSoulsByRarity(UpgradeRarity.Legend);
            case AchievementMetric.AncientSoulsReceived:
                return CountUnlockedSoulsByRarity(UpgradeRarity.Ancient);
            case AchievementMetric.MythicSoulsReceived:
                return CountUnlockedSoulsByRarity(UpgradeRarity.Mythic);
            default:
                return 0;
        }
    }

    private int GetTotalEnemyKillCount()
    {
        if (combat == null) return 0;

        int total = 0;
        List<SaveManager.SavedEnemyKillCount> counts = combat.GetSavedEnemyKillCounts();
        if (counts == null) return total;

        foreach (SaveManager.SavedEnemyKillCount count in counts)
        {
            if (count == null || count.killCount <= 0) continue;
            total += count.killCount;
        }

        return total;
    }

    private int CountUnlockedSoulsByRarity(UpgradeRarity rarity)
    {
        if (combat == null) return 0;

        EnemyConfig[] souls = CollectUniqueEnemyConfigsForSouls();
        if (souls == null || souls.Length == 0) return 0;

        int count = 0;
        HashSet<string> countedSoulIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < souls.Length; i++)
        {
            EnemyConfig enemy = souls[i];
            if (enemy == null || !combat.HasUnlockedSoul(enemy)) continue;

            string soulId = EnemySoulUtility.GetSoulId(enemy);
            if (string.IsNullOrWhiteSpace(soulId) || !countedSoulIds.Add(soulId)) continue;
            if (EnemySoulUtility.Resolve(enemy).Rarity == rarity) count++;
        }

        return count;
    }

    private int GetDeepestKnownAreaIndex()
    {
        if (combat == null) return 0;

        int deepest = Mathf.Max(0, combat.CurrentAreaIndex);
        RunSummaryData runSummary = combat.GetCurrentRunSummarySnapshot();
        deepest = Mathf.Max(deepest, runSummary.deepestAreaIndex);
        return deepest;
    }

    private Sprite ResolveAchievementIcon(AchievementDefinition definition)
    {
        if (definition != null && definition.icon != null) return definition.icon;
        if (achievementDefaultIcon != null) return achievementDefaultIcon;
        if (combat != null && combat.CurrentClass != null && combat.CurrentClass.classIcon != null) return combat.CurrentClass.classIcon;

        if (availableClasses != null)
        {
            foreach (CharacterClassConfig config in availableClasses)
            {
                if (config != null && config.classIcon != null) return config.classIcon;
            }
        }

        return null;
    }

    private string FormatAchievementProgress(int current, int target)
    {
        if (combat == null || combat.CurrentClass == null) return "No active save";
        return $"{Mathf.Clamp(current, 0, target)}/{target}";
    }

    private string GetAchievementRuntimeId(AchievementDefinition definition, int index)
    {
        if (definition != null && !string.IsNullOrWhiteSpace(definition.id)) return definition.id.Trim();
        if (definition == null) return $"achievement_{index}";

        string title = string.IsNullOrWhiteSpace(definition.title) ? "achievement" : definition.title.Trim();
        return $"{definition.metric}_{Mathf.Max(1, definition.targetValue)}_{index}_{title}";
    }

    private string GetAchievementToastId(AchievementViewData data)
    {
        if (!string.IsNullOrWhiteSpace(data.id)) return data.id.Trim();
        if (!string.IsNullOrWhiteSpace(data.title)) return data.title.Trim();
        return $"achievement_{data.targetValue}_{data.currentValue}";
    }

    private void CheckAchievementUnlockPopups()
    {
        if (achievementUnlockPopupsSuppressed) return;
        if (combat == null || combat.CurrentClass == null) return;

        SyncKnownUnlockedAchievements(true);
    }

    private void SyncKnownUnlockedAchievements(bool showNewUnlocks)
    {
        IReadOnlyList<AchievementViewData> achievements = BuildAchievementViewData();
        if (achievements == null) return;

        for (int i = 0; i < achievements.Count; i++)
        {
            AchievementViewData achievement = achievements[i];
            if (!achievement.isUnlocked) continue;

            string id = GetAchievementToastId(achievement);
            if (!knownUnlockedAchievementIds.Add(id)) continue;

            if (showNewUnlocks)
            {
                EnqueueAchievementToast(achievement);
            }
        }
    }

    private void EnqueueAchievementToast(AchievementViewData achievement)
    {
        SafeUI(() =>
        {
            pendingAchievementToasts.Enqueue(achievement);
            if (achievementToastCoroutine == null)
            {
                achievementToastCoroutine = StartCoroutine(RunAchievementToastQueue());
            }
        });
    }

    private IEnumerator RunAchievementToastQueue()
    {
        while (pendingAchievementToasts.Count > 0)
        {
            AchievementViewData achievement = pendingAchievementToasts.Dequeue();
            yield return ShowAchievementToast(achievement);
        }

        achievementToastCoroutine = null;
    }

    private IEnumerator ShowAchievementToast(AchievementViewData achievement)
    {
        if (!EnsureAchievementToastUi()) yield break;

        achievementToastObject.SetActive(true);
        achievementToastObject.transform.SetAsLastSibling();
        achievementToastCanvasGroup.alpha = 1f;

        if (achievementToastIconImage != null)
        {
            achievementToastIconImage.sprite = achievement.icon;
            achievementToastIconImage.enabled = achievement.icon != null;
            achievementToastIconImage.preserveAspect = true;
        }

        if (achievementToastTitleText != null)
        {
            achievementToastTitleText.text = "Achievement Unlocked";
        }

        if (achievementToastBodyText != null)
        {
            string title = string.IsNullOrWhiteSpace(achievement.title) ? "Achievement" : achievement.title.Trim();
            string description = string.IsNullOrWhiteSpace(achievement.description) ? string.Empty : achievement.description.Trim();
            achievementToastBodyText.text = string.IsNullOrEmpty(description)
                ? title
                : $"{title}\n<size=78%>{description}</size>";
        }

        yield return new WaitForSecondsRealtime(5f);

        float fadeDuration = 0.25f;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            achievementToastCanvasGroup.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        achievementToastObject.SetActive(false);
    }

    private bool EnsureAchievementToastUi()
    {
        if (achievementToastObject != null && achievementToastCanvasGroup != null) return true;

        Canvas canvas = FindAchievementToastCanvas();
        if (canvas == null)
        {
            Debug.LogWarning("[Achievements] Cannot show unlock popup because no Canvas was found.");
            return false;
        }

        achievementToastObject = new GameObject("AchievementUnlockToast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        achievementToastObject.layer = canvas.gameObject.layer;
        achievementToastObject.transform.SetParent(canvas.transform, false);

        RectTransform toastRect = achievementToastObject.GetComponent<RectTransform>();
        toastRect.anchorMin = new Vector2(1f, 0f);
        toastRect.anchorMax = new Vector2(1f, 0f);
        toastRect.pivot = new Vector2(1f, 0f);
        toastRect.anchoredPosition = new Vector2(-24f, 24f);
        toastRect.sizeDelta = new Vector2(430f, 132f);

        Image background = achievementToastObject.GetComponent<Image>();
        background.color = new Color32(0x18, 0x14, 0x10, 0xEE);
        background.raycastTarget = false;

        achievementToastCanvasGroup = achievementToastObject.GetComponent<CanvasGroup>();
        achievementToastCanvasGroup.alpha = 0f;
        achievementToastCanvasGroup.interactable = false;
        achievementToastCanvasGroup.blocksRaycasts = false;

        achievementToastIconImage = CreateToastIcon(achievementToastObject.transform, canvas.gameObject.layer);
        achievementToastTitleText = CreateToastText("AchievementToastTitle", achievementToastObject.transform, canvas.gameObject.layer, 120f, -15f, 290f, 32f, 21f, FontStyles.Bold, new Color32(0xF6, 0xD2, 0x76, 0xFF));
        achievementToastBodyText = CreateToastText("AchievementToastBody", achievementToastObject.transform, canvas.gameObject.layer, 120f, -48f, 290f, 74f, 19f, FontStyles.Normal, Color.white);

        achievementToastObject.SetActive(false);
        return true;
    }

    private Image CreateToastIcon(Transform parent, int layer)
    {
        GameObject iconObject = new GameObject("AchievementToastIcon", typeof(RectTransform), typeof(Image));
        iconObject.layer = layer;
        iconObject.transform.SetParent(parent, false);

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(20f, 0f);
        iconRect.sizeDelta = new Vector2(82f, 82f);

        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.raycastTarget = false;
        iconImage.preserveAspect = true;
        return iconImage;
    }

    private TextMeshProUGUI CreateToastText(string objectName, Transform parent, int layer, float x, float y, float width, float height, float fontSize, FontStyles fontStyle, Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.layer = layer;
        textObject.transform.SetParent(parent, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(0f, 1f);
        textRect.pivot = new Vector2(0f, 1f);
        textRect.anchoredPosition = new Vector2(x, y);
        textRect.sizeDelta = new Vector2(width, height);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        TextMeshProUGUI template = GetAchievementToastFontTemplate();
        if (template != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
        }

        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        text.margin = Vector4.zero;
        return text;
    }

    private TextMeshProUGUI GetAchievementToastFontTemplate()
    {
        if (combatPanelRefs != null && combatPanelRefs.playerNameText != null) return combatPanelRefs.playerNameText;
        if (popupTitleText != null) return popupTitleText;
        if (combatOverlayRefs != null && combatOverlayRefs.cornerNoticeText != null) return combatOverlayRefs.cornerNoticeText;
        return null;
    }

    private Canvas FindAchievementToastCanvas()
    {
        Canvas canvas = GetCanvasFrom(panelCombat);
        if (canvas != null) return canvas;

        canvas = GetCanvasFrom(achievementsPanelObject);
        if (canvas != null) return canvas;

        canvas = mainMenuRefs != null ? GetCanvasFrom(mainMenuRefs.panelObject) : null;
        if (canvas != null) return canvas;

        canvas = panelPopup != null ? GetCanvasFrom(panelPopup) : null;
        if (canvas != null) return canvas;

        return UnityEngine.Object.FindFirstObjectByType<Canvas>();
    }

    private Canvas GetCanvasFrom(GameObject source)
    {
        return source != null ? source.GetComponentInParent<Canvas>(true) : null;
    }

    private void ResetAchievementToastState(bool clearKnownUnlocks)
    {
        if (clearKnownUnlocks) knownUnlockedAchievementIds.Clear();
        pendingAchievementToasts.Clear();

        if (achievementToastCoroutine != null)
        {
            StopCoroutine(achievementToastCoroutine);
            achievementToastCoroutine = null;
        }

        if (achievementToastObject != null)
        {
            achievementToastObject.SetActive(false);
        }
    }

    private void ReturnToMainMenuFromGame()
    {
        LogFlow("Manual main menu button clicked.");
        ResetAchievementToastState(false);
        achievementUnlockPopupsSuppressed = true;

        if (combat != null && combat.CurrentClass != null && currentSaveSlot >= 0)
        {
            SaveCurrentGame(combat.CurrentClass.className);
        }

        if (combatCoroutine != null)
        {
            StopCoroutine(combatCoroutine);
            combatCoroutine = null;
        }

        if (areaPreviewLayoutRefreshCoroutine != null)
        {
            StopCoroutine(areaPreviewLayoutRefreshCoroutine);
            areaPreviewLayoutRefreshCoroutine = null;
        }

        tutorialStep = 0;
        SafeUI(() =>
        {
            manualAchievementsPanel?.Hide();
            if (tutorialText != null) tutorialText.text = "";
            if (tutorialArrow != null) tutorialArrow.gameObject.SetActive(false);
            if (infoPanelObject != null) infoPanelObject.SetActive(false);
            if (glossaryPanelObject != null) glossaryPanelObject.SetActive(false);

            gameFlowView?.HideAreaPreviewPanel();
            gameFlowView?.HideEquipmentPanel();
            gameFlowView?.HideShopPanel();
            gameFlowView?.HideSoulPanel();
            gameFlowView?.HideSkillPanel();
            gameFlowView?.HideGachaShopPanel();
            gameFlowView?.HideSkillTree();
            skillGachaPanel?.ClearPendingRoll();
            skillGachaPanel?.CloseAll();
            SetSkillCinematicMode(false);
            HideArenaPanelImmediate();
            mainPanel?.EnterMenu();
        });

        RefreshContextBGM();
    }

    private void EnsureGlossaryUi()
    {
        EnsureHoverTooltipSystem();

        Canvas rootCanvas = FindRootCanvas();
        TMP_FontAsset fontAsset = GetPreferredTooltipFont();
        Material fontMaterial = GetPreferredTooltipMaterial();

        EnsureRuntimeGlossaryPanel(rootCanvas, fontAsset, fontMaterial);
        HideGlossaryAccessUi();
        PopulateGlossaryPanel();
    }

    private void EnsureHoverTooltipSystem()
    {
        if (hoverTooltipSystem != null && HoverTooltipSystem.Instance != null) return;

        Canvas rootCanvas = FindRootCanvas();
        if (rootCanvas == null) return;

        hoverTooltipSystem = HoverTooltipSystem.Ensure(rootCanvas, GetPreferredTooltipFont(), GetPreferredTooltipMaterial(), hoverTooltipPrefab);
    }

    private Canvas FindRootCanvas()
    {
        GameObject[] candidates =
        {
            panelCombat,
            panelPopup,
            infoPanelObject,
            skillTreeRefs != null ? skillTreeRefs.panelObject : null,
            equipmentPanelRefs != null ? equipmentPanelRefs.panelObject : null,
            shopPanelRefs != null ? shopPanelRefs.panelObject : null
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] == null) continue;
            Canvas canvas = candidates[i].GetComponentInParent<Canvas>();
            if (canvas != null) return canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
        }

        return FindFirstObjectByType<Canvas>();
    }

    private TMP_FontAsset GetPreferredTooltipFont()
    {
        TextMeshProUGUI[] candidates =
        {
            infoHpText,
            popupTitleText,
            combatPanelRefs != null ? combatPanelRefs.playerNameText : null,
            skillTreeRefs != null ? skillTreeRefs.infoText : null
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] != null && candidates[i].font != null) return candidates[i].font;
        }

        return null;
    }

    private Material GetPreferredTooltipMaterial()
    {
        TextMeshProUGUI[] candidates =
        {
            infoHpText,
            popupTitleText,
            combatPanelRefs != null ? combatPanelRefs.playerNameText : null,
            skillTreeRefs != null ? skillTreeRefs.infoText : null
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] != null && candidates[i].fontSharedMaterial != null) return candidates[i].fontSharedMaterial;
        }

        return null;
    }

    private void HideGlossaryAccessUi()
    {
        if (openGlossaryButton != null) openGlossaryButton.gameObject.SetActive(false);
        if (glossaryPanelObject != null) glossaryPanelObject.SetActive(false);
    }

    private void EnsureRuntimeGlossaryPanel(Canvas rootCanvas, TMP_FontAsset fontAsset, Material fontMaterial)
    {
        if (glossaryPanelObject != null && glossaryTitleText != null && glossaryBodyText != null && closeGlossaryButton != null) return;
        if (rootCanvas == null) return;

        GameObject panel = new GameObject("GlossaryPanelAuto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(rootCanvas.transform, false);
        panel.transform.SetAsLastSibling();
        glossaryPanelObject = panel;

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(860f, 720f);

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color32(0x14, 0x0E, 0x09, 0xF3);
        Outline panelOutline = panel.AddComponent<Outline>();
        panelOutline.effectColor = new Color32(0xD0, 0xA8, 0x63, 0xFF);
        panelOutline.effectDistance = new Vector2(3f, -3f);
        panelOutline.useGraphicAlpha = false;

        GameObject header = new GameObject("Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        header.transform.SetParent(panel.transform, false);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.sizeDelta = new Vector2(0f, 78f);
        headerRect.anchoredPosition = Vector2.zero;
        header.GetComponent<Image>().color = new Color32(0x2A, 0x1A, 0x0F, 0xFF);

        GameObject titleObject = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleObject.transform.SetParent(header.transform, false);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(28f, 0f);
        titleRect.offsetMax = new Vector2(-110f, 0f);
        glossaryTitleText = titleObject.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) glossaryTitleText.font = fontAsset;
        if (fontMaterial != null) glossaryTitleText.fontSharedMaterial = fontMaterial;
        glossaryTitleText.fontSize = 34f;
        glossaryTitleText.fontStyle = FontStyles.Bold;
        glossaryTitleText.color = Color.black;
        glossaryTitleText.alignment = TextAlignmentOptions.Left;
        glossaryTitleText.text = "CODEX";

        GameObject closeButtonObject = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        closeButtonObject.transform.SetParent(header.transform, false);
        RectTransform closeRect = closeButtonObject.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 0.5f);
        closeRect.anchorMax = new Vector2(1f, 0.5f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.sizeDelta = new Vector2(72f, 42f);
        closeRect.anchoredPosition = new Vector2(-22f, 0f);
        Image closeImage = closeButtonObject.GetComponent<Image>();
        closeImage.color = new Color32(0x6B, 0x15, 0x12, 0xFF);
        closeGlossaryButton = closeButtonObject.GetComponent<Button>();
        closeGlossaryButton.targetGraphic = closeImage;

        GameObject closeLabelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        closeLabelObject.transform.SetParent(closeButtonObject.transform, false);
        RectTransform closeLabelRect = closeLabelObject.GetComponent<RectTransform>();
        closeLabelRect.anchorMin = Vector2.zero;
        closeLabelRect.anchorMax = Vector2.one;
        closeLabelRect.offsetMin = Vector2.zero;
        closeLabelRect.offsetMax = Vector2.zero;
        TextMeshProUGUI closeLabel = closeLabelObject.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) closeLabel.font = fontAsset;
        if (fontMaterial != null) closeLabel.fontSharedMaterial = fontMaterial;
        closeLabel.fontSize = 24f;
        closeLabel.fontStyle = FontStyles.Bold;
        closeLabel.color = Color.black;
        closeLabel.alignment = TextAlignmentOptions.Center;
        closeLabel.text = "X";
        closeLabel.raycastTarget = false;

        GameObject scrollView = new GameObject("ScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask), typeof(ScrollRect));
        scrollView.transform.SetParent(panel.transform, false);
        RectTransform scrollRectTransform = scrollView.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = new Vector2(0f, 0f);
        scrollRectTransform.anchorMax = new Vector2(1f, 1f);
        scrollRectTransform.offsetMin = new Vector2(26f, 24f);
        scrollRectTransform.offsetMax = new Vector2(-26f, -96f);
        Image scrollImage = scrollView.GetComponent<Image>();
        scrollImage.color = new Color32(0x24, 0x18, 0x11, 0xC0);
        scrollView.GetComponent<Mask>().showMaskGraphic = false;

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
        content.transform.SetParent(scrollView.transform, false);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = new Vector2(12f, 0f);
        contentRect.offsetMax = new Vector2(-12f, 0f);

        glossaryBodyText = content.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) glossaryBodyText.font = fontAsset;
        if (fontMaterial != null) glossaryBodyText.fontSharedMaterial = fontMaterial;
        glossaryBodyText.fontSize = 24f;
        glossaryBodyText.color = Color.black;
        glossaryBodyText.alignment = TextAlignmentOptions.TopLeft;
        glossaryBodyText.overflowMode = TextOverflowModes.Overflow;
        glossaryBodyText.textWrappingMode = TextWrappingModes.Normal;
        glossaryBodyText.raycastTarget = false;

        ContentSizeFitter bodyFitter = content.GetComponent<ContentSizeFitter>();
        bodyFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = scrollView.GetComponent<ScrollRect>();
        scroll.viewport = scrollRectTransform;
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }

    private void PopulateGlossaryPanel()
    {
        if (glossaryTitleText != null) glossaryTitleText.text = "CODEX / GLOSSARY";
        if (glossaryBodyText != null) glossaryBodyText.text = GlossaryDatabase.BuildCodexBody();
    }

    private void ConfigureStaticGlossaryTooltips()
    {
        EnsureInfoPanelStatTextRefs();
        ConfigureInfoGlossaryTooltips();
        ConfigureCombatGlossaryTooltips();
    }

    private void ConfigureInfoGlossaryTooltips()
    {
        AttachStaticTooltip(infoHpText, "HP");
        AttachStaticTooltip(infoAtkText, "ATK");
        AttachStaticTooltip(infoArmorText, "DEF");
        AttachStaticTooltip(infoArmorPenText, "PEN");
        AttachStaticTooltip(infoSpeedText, "SPD");
        AttachDynamicTooltip(infoCritText, BuildCritTooltip);
        AttachDynamicTooltip(infoCritDmgText, BuildCritDamageTooltip);
        AttachDynamicTooltip(infoDoubleText, BuildDoubleTooltip);
        AttachStaticTooltip(infoDodgeText, "DODGE");
        AttachStaticTooltip(infoAccText, "ACC");
        AttachStaticTooltip(infoEffectResistText, "RES");
    }

    private void ConfigureCombatGlossaryTooltips()
    {
        AttachDynamicTooltip(combatPanelRefs != null ? combatPanelRefs.enemyNameText : null, BuildCurrentEnemyTooltip);
        AttachDynamicTooltip(combatPanelRefs != null ? combatPanelRefs.enemyImage : null, BuildCurrentEnemyTooltip);
    }

    private void AttachStaticTooltip(Graphic target, string glossaryKey)
    {
        if (target == null) return;
        target.raycastTarget = true;
        HoverTooltipTarget tooltip = target.gameObject.GetComponent<HoverTooltipTarget>() ?? target.gameObject.AddComponent<HoverTooltipTarget>();
        TooltipContent content = GlossaryDatabase.GetTooltip(glossaryKey);
        tooltip.SetStaticContent(content.Title, content.Body);
    }

    private void AttachDynamicTooltip(Graphic target, Func<TooltipContent> resolver)
    {
        if (target == null) return;
        target.raycastTarget = true;
        HoverTooltipTarget tooltip = target.gameObject.GetComponent<HoverTooltipTarget>() ?? target.gameObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(resolver);
    }

    private TooltipContent BuildCritTooltip()
    {
        if (combat == null) return GlossaryDatabase.GetTooltip("CRT");

        int effectiveCrit = Mathf.RoundToInt(combat.GetEffectivePlayerCrit() * 100f);
        int rawCrit = Mathf.RoundToInt(combat.GetRawPlayerCrit() * 100f);
        string body = GlossaryDatabase.GetTooltip("CRT").Body;

        if (rawCrit > effectiveCrit)
        {
            body += $"\n\nEffective: {effectiveCrit}%\nRaw: {rawCrit}%\nOverflow is converted into crit damage.";
        }
        else
        {
            body += $"\n\nCurrent chance: {effectiveCrit}%";
        }

        return new TooltipContent("CRT", body);
    }

    private TooltipContent BuildCritDamageTooltip()
    {
        if (combat == null) return GlossaryDatabase.GetTooltip("CDMG");

        int critDamage = Mathf.RoundToInt(combat.GetPlayerCritDamage() * 100f);
        int overflowCritDamage = Mathf.RoundToInt(combat.GetPlayerCritOverflowBonus() * 100f);
        string body = GlossaryDatabase.GetTooltip("CDMG").Body;

        if (overflowCritDamage > 0)
        {
            body += $"\n\nCurrent crit damage: {critDamage}%\nOverflow bonus: +{overflowCritDamage}%";
            TooltipContent overflow = GlossaryDatabase.GetTooltip("CRIT_OVERFLOW");
            body += $"\n\n{overflow.Title}: {overflow.Body}";
        }
        else
        {
            body += $"\n\nCurrent crit damage: {critDamage}%";
        }

        return new TooltipContent("CDMG", body);
    }

    private TooltipContent BuildDoubleTooltip()
    {
        if (combat == null) return GlossaryDatabase.GetTooltip("DOUBLE");

        int effectiveDouble = Mathf.RoundToInt(combat.GetEffectivePlayerDouble() * 100f);
        int rawDouble = Mathf.RoundToInt(combat.GetRawPlayerDouble() * 100f);
        int comboOverflow = Mathf.RoundToInt(combat.GetPlayerComboOverflowBonus() * 100f);
        string body = GlossaryDatabase.GetTooltip("DOUBLE").Body;

        body += $"\n\nEffective: {effectiveDouble}%\nRaw: {rawDouble}%";
        if (comboOverflow > 0)
        {
            body += $"\nSecond-hit bonus: +{comboOverflow}%";
            TooltipContent overflow = GlossaryDatabase.GetTooltip("DOUBLE_OVERFLOW");
            body += $"\n\n{overflow.Title}: {overflow.Body}";
        }

        return new TooltipContent("DOUBLE", body);
    }

    private TooltipContent BuildCurrentEnemyTooltip()
    {
        if (combat == null || combat.CurrentEnemyConfig == null) return default;

        EnemyConfig enemy = combat.CurrentEnemyConfig;
        List<string> lines = new List<string>();
        string displayName = combat.GetCurrentEnemyDisplayName();
        bool isBossEncounter = combat.IsCurrentBossEncounter();
        bool isEchoEncounter = combat.IsCurrentEchoEncounter();

        if (isBossEncounter) lines.Add(GlossaryDatabase.GetTooltip("BOSS").Body);
        else if (isEchoEncounter) lines.Add("An echo version of a defeated boss. It still keeps part of its signature pattern, but rewards are reduced.");

        string bossTheme = combat.GetCurrentEnemyTheme();
        if (!string.IsNullOrWhiteSpace(bossTheme)) lines.Add($"Theme: {bossTheme}");

        lines.Add($"Lv.{enemy.level} | HP {GameTextFormatter.FormatWholeNonZero(combat.EnemyMaxHP)} | ATK {GameTextFormatter.FormatWholeNonZero(combat.EnemyATK)}");
        lines.Add($"DEF {GameTextFormatter.FormatWholeNonZero(combat.EnemyArmor)} | PEN {GameTextFormatter.FormatWholeNonZero(combat.CurrentEnemyArmorPenetration)} | RES {Mathf.RoundToInt(combat.CurrentEnemyEffectResistance * 100f)}%");
        lines.Add($"SPD {GameTextFormatter.FormatWholeNonZero(combat.CurrentEnemyEffectiveSpeed)} | CRT {Mathf.RoundToInt(enemy.critChance * 100f)}% | DOUBLE {Mathf.RoundToInt(enemy.doubleAttackRate * 100f)}%");

        string passiveName = combat.GetCurrentEnemyPassiveName();
        string passiveDescription = combat.GetCurrentEnemyPassiveDescription();
        if (!string.IsNullOrWhiteSpace(passiveName) || !string.IsNullOrWhiteSpace(passiveDescription))
        {
            lines.Add(string.Empty);
            lines.Add($"Passive: {passiveName}");
            if (!string.IsNullOrWhiteSpace(passiveDescription)) lines.Add(passiveDescription);
        }

        BossSkillDefinition[] bossSkills = combat.GetCurrentEnemyBossSkills();
        if (bossSkills != null && bossSkills.Length > 0)
        {
            lines.Add(string.Empty);
            lines.Add("Boss Skills:");
            foreach (BossSkillDefinition skill in bossSkills)
            {
                if (skill == null || string.IsNullOrWhiteSpace(skill.skillName)) continue;
                string description = string.IsNullOrWhiteSpace(skill.description) ? "Signature boss technique." : skill.description.Trim();
                lines.Add($"- {skill.skillName}: {description}");
            }
        }

        if (isBossEncounter)
        {
            string rewardSummary = combat.GetBossFirstClearRewardSummary(enemy);
            if (!string.IsNullOrWhiteSpace(rewardSummary))
            {
                lines.Add(string.Empty);
                lines.Add($"First Clear Reward: {rewardSummary}");
            }
        }

        if (enemy.onHitEffect != StatusEffectType.None)
        {
            TooltipContent effectTooltip = GlossaryDatabase.GetStatusTooltip(enemy.onHitEffect);
            lines.Add($"On Hit: {effectTooltip.Title} {Mathf.RoundToInt(enemy.effectChance * 100f)}% for {GameTextFormatter.FormatSeconds(enemy.effectDuration)}");
            lines.Add(effectTooltip.Body);
        }

        string title = isBossEncounter ? $"{displayName} [BOSS]" : isEchoEncounter ? $"{displayName} [ECHO]" : displayName;
        return new TooltipContent(title, string.Join("\n", lines));
    }

    private void OpenGlossaryPanel()
    {
        PopulateGlossaryPanel();
        ShowLoosePanel(glossaryPanelObject);
        if (glossaryPanelObject != null) glossaryPanelObject.transform.SetAsLastSibling();
        RefreshContextBGM();
    }

    private void CloseGlossaryPanel()
    {
        HideLoosePanel(glossaryPanelObject);
        RefreshContextBGM();
    }

    private void UpdateUI(string m) {
        if (combat == null) return;
        bool isBase = combat.GetCurrentAreaDefinition().area == GameArea.Base;
        
        SafeUI(() => {
            if (combatPanelRefs != null) {
                SetEnemyPanelVisible(!isBase);
                ApplyPlayerClassIcon();
                if (combatPanelRefs.enemyImage != null && !isBase && combat.CurrentEnemyConfig != null) combatPanelRefs.enemyImage.sprite = combat.CurrentEnemyConfig.enemyImage;
                GameSceneUIStyler.UpdateBattleBackground(combatPanelRefs, combat.CurrentAreaIndex);
                
                GameSceneUIStyler.UpdateCombatPanel(combatPanelRefs, GetCurrentPlayerDisplayName(), combat.PlayerLevel, combat.PlayerHP, combat.GetEffectivePlayerMaxHP(), combat.GetEffectivePlayerAttack(), combat.PlayerExp, combat.PlayerExpToNext, combat.PlayerCadenceNormalized, isBase ? "" : combat.GetCurrentEnemyDisplayName(), combat.EnemyLevel, combat.EnemyHP, combat.EnemyMaxHP, combat.EnemyATK, combat.EnemyCadenceNormalized, !isBase, isBase ? "BASE" : combat.GetCurrentAreaDefinition()?.displayName);
                RefreshStatusEffectIcons(isBase);
                UpdateQuickUseButtonUI();
                RefreshArenaLockOverlays();
            }
        });

        SafeUI(() => {
            if (combatOverlayRefs != null && combatOverlayRefs.cornerNoticeText != null && !string.IsNullOrEmpty(m))
            {
                combatOverlayRefs.cornerNoticeText.text = m;
                PulseRewardNotice(combatOverlayRefs.cornerNoticeText);
            }
            if (infoPanelObject != null && infoPanelObject.activeInHierarchy) UpdateInfoPanelText();
        });

        CheckAchievementUnlockPopups();
    }

    private void SetEnemyPanelVisible(bool isVisible)
    {
        if (combatPanelRefs == null) return;

        GameObject enemyPanelObject = ResolveEnemyPanelObject();
        if (enemyPanelObject != null)
        {
            enemyPanelObject.SetActive(isVisible);
            return;
        }

        SetSafeActive(combatPanelRefs.enemyNameText != null ? combatPanelRefs.enemyNameText.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyLevelText != null ? combatPanelRefs.enemyLevelText.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyAttackText != null ? combatPanelRefs.enemyAttackText.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyImage != null ? combatPanelRefs.enemyImage.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyBars != null && combatPanelRefs.enemyBars.hpSlider != null ? combatPanelRefs.enemyBars.hpSlider.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyBars != null && combatPanelRefs.enemyBars.hpLabel != null ? combatPanelRefs.enemyBars.hpLabel.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyBars != null && combatPanelRefs.enemyBars.cadenceSlider != null ? combatPanelRefs.enemyBars.cadenceSlider.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyBars != null && combatPanelRefs.enemyBars.cadenceLabel != null ? combatPanelRefs.enemyBars.cadenceLabel.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyDeadOverlay, isVisible && combatPanelRefs.enemyDeadOverlay != null && combatPanelRefs.enemyDeadOverlay.activeSelf);
        SetSafeActive(combatPanelRefs.enemyDeadTimerText != null ? combatPanelRefs.enemyDeadTimerText.gameObject : null, isVisible);
        SetSafeActive(combatPanelRefs.enemyStatusGrid != null ? combatPanelRefs.enemyStatusGrid.gameObject : null, isVisible);
    }

    private IEnumerator PlaySkillCinematic(SkillCinematicRequest request)
    {
        float duration = request != null ? Mathf.Max(0.1f, request.duration) : 0.85f;
        SetSkillCinematicMode(true, request);
        yield return AnimateSkillCinematic(duration);
        SetSkillCinematicMode(false);
    }

    private void SetSkillCinematicMode(bool isActive, SkillCinematicRequest request = null)
    {
        if (panelCombat == null || combatPanelRefs == null) return;

        if (!isActive)
        {
            if (skillCinematicLayerObject != null) skillCinematicLayerObject.SetActive(false);

            foreach (KeyValuePair<GameObject, bool> entry in skillCinematicRestoreStates)
            {
                if (entry.Key != null) entry.Key.SetActive(entry.Value);
            }

            skillCinematicRestoreStates.Clear();
            return;
        }

        skillCinematicRestoreStates.Clear();
        EnsureSkillCinematicLayer();
        RefreshSkillCinematicLayer(request);

        HashSet<GameObject> keepRoots = new HashSet<GameObject>();
        AddSkillCinematicKeeper(keepRoots, combatPanelRefs.battleBackgroundImage != null ? combatPanelRefs.battleBackgroundImage.gameObject : null);

        foreach (Transform child in panelCombat.transform)
        {
            if (child == null) continue;
            GameObject childObject = child.gameObject;
            if (childObject == skillCinematicLayerObject) continue;

            skillCinematicRestoreStates[childObject] = childObject.activeSelf;
            childObject.SetActive(keepRoots.Contains(childObject));
        }

        if (skillCinematicLayerObject != null)
        {
            skillCinematicLayerObject.SetActive(true);
            skillCinematicLayerObject.transform.SetAsLastSibling();
        }
    }

    private IEnumerator AnimateSkillCinematic(float duration)
    {
        float safeDuration = Mathf.Max(0.1f, duration);
        float fadeDuration = Mathf.Clamp(safeDuration * 0.2f, 0.08f, 0.18f);
        float elapsed = 0f;

        Vector3 playerBaseScale = skillCinematicPlayerClone != null ? skillCinematicPlayerClone.rectTransform.localScale : Vector3.one;
        Vector3 enemyBaseScale = skillCinematicEnemyClone != null ? skillCinematicEnemyClone.rectTransform.localScale : Vector3.one;

        while (elapsed < safeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float fadeIn = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
            float fadeOut = fadeDuration > 0f ? Mathf.Clamp01((safeDuration - elapsed) / fadeDuration) : 1f;
            float alpha = Mathf.Min(fadeIn, fadeOut);
            float pulse = 1f + Mathf.Sin(Mathf.Clamp01(elapsed / safeDuration) * Mathf.PI) * Mathf.Max(0f, skillCinematicActorPulse);

            if (skillCinematicLayerCanvasGroup != null) skillCinematicLayerCanvasGroup.alpha = alpha;
            if (skillCinematicPlayerClone != null) skillCinematicPlayerClone.rectTransform.localScale = playerBaseScale * pulse;
            if (skillCinematicEnemyClone != null) skillCinematicEnemyClone.rectTransform.localScale = enemyBaseScale * pulse;

            yield return null;
        }

        if (skillCinematicLayerCanvasGroup != null) skillCinematicLayerCanvasGroup.alpha = 1f;
        if (skillCinematicPlayerClone != null) skillCinematicPlayerClone.rectTransform.localScale = playerBaseScale;
        if (skillCinematicEnemyClone != null) skillCinematicEnemyClone.rectTransform.localScale = enemyBaseScale;
    }

    private void EnsureSkillCinematicLayer()
    {
        if (skillCinematicLayerObject != null) return;
        if (panelCombat == null) return;

        skillCinematicLayerObject = new GameObject("SkillCinematicLayer", typeof(RectTransform), typeof(CanvasGroup));
        skillCinematicLayerObject.transform.SetParent(panelCombat.transform, false);

        RectTransform layerRect = skillCinematicLayerObject.GetComponent<RectTransform>();
        StretchToParent(layerRect);

        skillCinematicLayerCanvasGroup = skillCinematicLayerObject.GetComponent<CanvasGroup>();
        skillCinematicLayerCanvasGroup.interactable = false;
        skillCinematicLayerCanvasGroup.blocksRaycasts = false;

        GameObject dimObject = new GameObject("DimOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimObject.transform.SetParent(skillCinematicLayerObject.transform, false);
        RectTransform dimRect = dimObject.GetComponent<RectTransform>();
        StretchToParent(dimRect);
        skillCinematicDimImage = dimObject.GetComponent<Image>();
        skillCinematicDimImage.color = skillCinematicDimColor;
        skillCinematicDimImage.raycastTarget = false;

        skillCinematicPlayerClone = CreateSkillCinematicActorClone("PlayerSpotlight");
        skillCinematicEnemyClone = CreateSkillCinematicActorClone("EnemySpotlight");
        skillCinematicNameText = CreateSkillCinematicNameText();

        skillCinematicLayerObject.SetActive(false);
    }

    private Image CreateSkillCinematicActorClone(string objectName)
    {
        GameObject cloneObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        cloneObject.transform.SetParent(skillCinematicLayerObject.transform, false);

        Image cloneImage = cloneObject.GetComponent<Image>();
        cloneImage.raycastTarget = false;
        cloneImage.preserveAspect = true;

        Outline outline = cloneObject.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.92f, 0.55f, Mathf.Clamp01(skillCinematicOutlineAlpha));
        outline.effectDistance = new Vector2(4f, -4f);
        outline.useGraphicAlpha = true;

        return cloneImage;
    }

    private TextMeshProUGUI CreateSkillCinematicNameText()
    {
        GameObject textObject = new GameObject("SkillNameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(skillCinematicLayerObject.transform, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.67f);
        rect.anchorMax = new Vector2(0.5f, 0.67f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(780f, 96f);

        TextMeshProUGUI tmp = textObject.GetComponent<TextMeshProUGUI>();
        if (combatPanelRefs != null && combatPanelRefs.playerNameText != null)
        {
            tmp.font = combatPanelRefs.playerNameText.font;
            tmp.fontSharedMaterial = combatPanelRefs.playerNameText.fontSharedMaterial;
        }

        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 44f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.92f, 0.72f, 1f);
        tmp.outlineColor = Color.black;
        tmp.outlineWidth = 0.28f;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void RefreshSkillCinematicLayer(SkillCinematicRequest request)
    {
        ApplySkillCinematicStyle();
        CopyActorToSkillCinematicClone(combatPanelRefs != null ? combatPanelRefs.playerImage : null, skillCinematicPlayerClone);
        CopyActorToSkillCinematicClone(combatPanelRefs != null ? combatPanelRefs.enemyImage : null, skillCinematicEnemyClone);

        if (skillCinematicNameText != null)
        {
            string skillName = request != null && !string.IsNullOrWhiteSpace(request.skillName)
                ? request.skillName.Trim()
                : "SKILL";
            skillCinematicNameText.text = skillName;
        }

        if (skillCinematicLayerCanvasGroup != null) skillCinematicLayerCanvasGroup.alpha = 0f;
    }

    private void ApplySkillCinematicStyle()
    {
        if (skillCinematicDimImage != null) skillCinematicDimImage.color = skillCinematicDimColor;
        ApplySkillCinematicCloneOutline(skillCinematicPlayerClone);
        ApplySkillCinematicCloneOutline(skillCinematicEnemyClone);
    }

    private void ApplySkillCinematicCloneOutline(Image clone)
    {
        if (clone == null) return;

        Outline outline = clone.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = new Color(1f, 0.92f, 0.55f, Mathf.Clamp01(skillCinematicOutlineAlpha));
        }
    }

    private void CopyActorToSkillCinematicClone(Image source, Image clone)
    {
        if (clone == null) return;

        if (source == null || source.sprite == null)
        {
            clone.gameObject.SetActive(false);
            return;
        }

        clone.gameObject.SetActive(true);
        clone.sprite = source.sprite;
        clone.type = source.type;
        clone.preserveAspect = source.preserveAspect;
        clone.color = Color.white;

        RectTransform cloneRect = clone.rectTransform;
        RectTransform sourceRect = source.rectTransform;
        RectTransform parentRect = panelCombat != null ? panelCombat.transform as RectTransform : null;
        if (sourceRect == null || parentRect == null) return;

        cloneRect.anchorMin = new Vector2(0.5f, 0.5f);
        cloneRect.anchorMax = new Vector2(0.5f, 0.5f);
        cloneRect.pivot = sourceRect.pivot;
        cloneRect.rotation = sourceRect.rotation;
        cloneRect.localScale = Vector3.one;
        cloneRect.anchoredPosition = WorldPositionToPanelPoint(sourceRect.position, parentRect);
        cloneRect.sizeDelta = GetRectSizeInPanelSpace(sourceRect, parentRect);
    }

    private Vector2 WorldPositionToPanelPoint(Vector3 worldPosition, RectTransform parentRect)
    {
        if (parentRect == null) return Vector2.zero;

        Canvas canvas = GetCanvasFrom(panelCombat);
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(camera, worldPosition);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPoint, camera, out Vector2 localPoint);
        return localPoint;
    }

    private Vector2 GetRectSizeInPanelSpace(RectTransform sourceRect, RectTransform parentRect)
    {
        if (sourceRect == null) return new Vector2(160f, 160f);
        if (parentRect == null) return sourceRect.rect.size;

        Vector3[] corners = new Vector3[4];
        sourceRect.GetWorldCorners(corners);

        float parentScaleX = Mathf.Max(0.0001f, Mathf.Abs(parentRect.lossyScale.x));
        float parentScaleY = Mathf.Max(0.0001f, Mathf.Abs(parentRect.lossyScale.y));
        float width = Vector3.Distance(corners[0], corners[3]) / parentScaleX;
        float height = Vector3.Distance(corners[0], corners[1]) / parentScaleY;
        return new Vector2(Mathf.Max(1f, width), Mathf.Max(1f, height));
    }

    private void StretchToParent(RectTransform rect)
    {
        if (rect == null) return;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private void AddSkillCinematicKeeper(HashSet<GameObject> keepRoots, GameObject target)
    {
        if (keepRoots == null || target == null || panelCombat == null) return;

        Transform current = target.transform;
        Transform panelTransform = panelCombat.transform;
        while (current != null && current.parent != panelTransform)
        {
            current = current.parent;
        }

        if (current != null) keepRoots.Add(current.gameObject);
    }

    private GameObject ResolveEnemyPanelObject()
    {
        if (combatPanelRefs == null) return null;
        if (combatPanelRefs.enemyParentPanel != null) return combatPanelRefs.enemyParentPanel;
        if (inferredEnemyPanelObject != null) return inferredEnemyPanelObject;

        Transform candidate = combatPanelRefs.enemyImage != null ? combatPanelRefs.enemyImage.transform.parent : null;
        if (IsValidInferredEnemyPanel(candidate))
        {
            inferredEnemyPanelObject = candidate.gameObject;
            return inferredEnemyPanelObject;
        }

        candidate = combatPanelRefs.enemyStatusGrid != null ? combatPanelRefs.enemyStatusGrid.parent : null;
        if (IsValidInferredEnemyPanel(candidate))
        {
            inferredEnemyPanelObject = candidate.gameObject;
            return inferredEnemyPanelObject;
        }

        return null;
    }

    private bool IsValidInferredEnemyPanel(Transform candidate)
    {
        if (candidate == null) return false;
        if (panelCombat != null && candidate == panelCombat.transform) return false;
        return true;
    }

    private void ApplyPlayerClassIcon()
    {
        if (combatPanelRefs == null || combatPanelRefs.playerImage == null) return;

        CharacterClassConfig currentClass = combat != null ? combat.CurrentClass : null;
        Sprite playerIcon = ResolveClassIcon(currentClass);
        GameSceneUIStyler.SetItemIcon(combatPanelRefs.playerImage, playerIcon);
        combatPanelRefs.playerImage.preserveAspect = combatPanelRefs.playerImagePreserveAspect;

        string iconName = playerIcon != null ? playerIcon.name : "NULL";
        string className = currentClass != null ? currentClass.className : "NULL";
        string logKey = $"{className}:{iconName}";

        if (logKey != lastPlayerIconLogKey)
        {
            LogFlow($"Player image update. class={className}, sprite={iconName}.");
            lastPlayerIconLogKey = logKey;
        }
    }

    private Sprite ResolveClassIcon(CharacterClassConfig config)
    {
        if (config == null) return null;
        if (config.classIcon != null) return config.classIcon;

        Sprite fallbackIcon = GetClassIconFallback(config.className, GetPreferredClassIndex(config.className));
        if (fallbackIcon != null)
        {
            config.classIcon = fallbackIcon;
            return fallbackIcon;
        }

        return null;
    }

    private void HandleQuickUseButton()
    {
        if (invenstoryPanel == null) return;

        bool inventoryOpen = equipmentPanelRefs != null && equipmentPanelRefs.panelObject != null && equipmentPanelRefs.panelObject.activeInHierarchy;
        if (inventoryOpen)
        {
            LogFlow("Quick slot button clicked while inventory is open.");
            invenstoryPanel.AssignSelectedToQuickSlot();
        }
        else
        {
            LogFlow("Quick slot item used from combat HUD.");
            invenstoryPanel.UseQuickSlotItem();
        }

        UpdateQuickUseButtonUI();
    }

    private void UpdateQuickUseButtonUI()
    {
        if (combatPanelRefs == null || combatPanelRefs.quickUseButton == null || invenstoryPanel == null) return;

        EnsureQuickUseOverlayRefs();

        ItemConfig quickConfig = invenstoryPanel.GetQuickUseConfig();
        int quantity = invenstoryPanel.GetQuickUseQuantity();
        float cooldown = combat != null ? Mathf.Max(0f, combat.ConsumableCooldownTimer) : 0f;
        bool inventoryOpen = equipmentPanelRefs != null && equipmentPanelRefs.panelObject != null && equipmentPanelRefs.panelObject.activeInHierarchy;
        bool canAssign = inventoryOpen && invenstoryPanel.HasSelectedConsumableForQuickSlot();
        bool canUse = !inventoryOpen && quickConfig != null && quantity > 0 && cooldown <= 0.05f;

        if (combatPanelRefs.quickUseImage != null)
        {
            GameSceneUIStyler.SetItemIcon(combatPanelRefs.quickUseImage, quickConfig != null ? quickConfig.itemIcon : null);
            combatPanelRefs.quickUseImage.preserveAspect = true;

            if (quickConfig != null && quantity <= 0)
            {
                combatPanelRefs.quickUseImage.color = new Color(1f, 1f, 1f, 0.35f);
            }
            else if (quickConfig != null && cooldown > 0.05f)
            {
                combatPanelRefs.quickUseImage.color = new Color(1f, 1f, 1f, 0.55f);
            }
        }

        if (combatPanelRefs.quickUseQuantityText != null)
        {
            combatPanelRefs.quickUseQuantityText.text = quickConfig != null ? $"x{quantity}" : "";
            combatPanelRefs.quickUseQuantityText.gameObject.SetActive(quickConfig != null);
        }

        if (combatPanelRefs.quickUseCooldownText != null)
        {
            if (canAssign)
            {
                combatPanelRefs.quickUseCooldownText.text = "SET";
                combatPanelRefs.quickUseCooldownText.color = new Color(0.04f, 0.36f, 0.12f, 1f);
                combatPanelRefs.quickUseCooldownText.gameObject.SetActive(true);
            }
            else if (quickConfig != null && cooldown > 0.05f)
            {
                combatPanelRefs.quickUseCooldownText.text = $"{Mathf.CeilToInt(cooldown)}s";
                combatPanelRefs.quickUseCooldownText.color = new Color(0.55f, 0f, 0f, 1f);
                combatPanelRefs.quickUseCooldownText.gameObject.SetActive(true);
            }
            else
            {
                combatPanelRefs.quickUseCooldownText.text = "";
                combatPanelRefs.quickUseCooldownText.gameObject.SetActive(false);
            }
        }

        combatPanelRefs.quickUseButton.interactable = canAssign || canUse;
    }

    private void EnsureQuickUseOverlayRefs()
    {
        if (combatPanelRefs == null || combatPanelRefs.quickUseButton == null) return;

        if (combatPanelRefs.quickUseImage == null)
        {
            Transform iconTransform = combatPanelRefs.quickUseButton.transform.Find("Icon") ?? combatPanelRefs.quickUseButton.transform.Find("Image");
            combatPanelRefs.quickUseImage = iconTransform != null ? iconTransform.GetComponent<Image>() : combatPanelRefs.quickUseButton.GetComponent<Image>();
        }

        if (combatPanelRefs.quickUseQuantityText == null)
        {
            combatPanelRefs.quickUseQuantityText = EnsureQuickUseText("QuickUseQtyText", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-6f, 6f), 22f, TextAlignmentOptions.BottomRight, Color.black);
        }

        if (combatPanelRefs.quickUseCooldownText == null)
        {
            combatPanelRefs.quickUseCooldownText = EnsureQuickUseText("QuickUseCooldownText", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, 18f, TextAlignmentOptions.Center, new Color(0.55f, 0f, 0f, 1f));
        }
    }

    private TextMeshProUGUI EnsureQuickUseText(string objectName, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        if (combatPanelRefs == null || combatPanelRefs.quickUseButton == null) return null;

        Transform existing = combatPanelRefs.quickUseButton.transform.Find(objectName);
        TextMeshProUGUI tmp = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
        if (tmp == null)
        {
            GameObject textObject = new GameObject(objectName);
            textObject.transform.SetParent(combatPanelRefs.quickUseButton.transform, false);
            tmp = textObject.AddComponent<TextMeshProUGUI>();
        }

        if (combatPanelRefs.playerNameText != null)
        {
            tmp.font = combatPanelRefs.playerNameText.font;
            tmp.fontSharedMaterial = combatPanelRefs.playerNameText.fontSharedMaterial;
        }

        RectTransform rect = tmp.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(72f, 34f);

        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.outlineColor = Color.black;
        tmp.outlineWidth = 0.25f;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private IEnumerator PlayQuickTimeEvent(Action<QuickTimeResult> onResolved)
    {
        if (isQuickTimeActive)
        {
            onResolved?.Invoke(QuickTimeResult.Miss);
            yield break;
        }

        EnsureQuickTimeOverlayRefs();
        if (combatPanelRefs == null || combatPanelRefs.quickTimeGroup == null || combatPanelRefs.quickTimeTrackImage == null || combatPanelRefs.quickTimeCursorImage == null)
        {
            LogFlow("Quick time UI refs missing. Resolving as miss.");
            onResolved?.Invoke(QuickTimeResult.Miss);
            yield break;
        }

        isQuickTimeActive = true;
        quickTimeInputQueued = false;

        const float duration = 2.5f;
        const float perfectWindow = 0.045f;
        const float goodWindow = 0.14f;

        ShowQuickTimeOverlay(true);
        SetQuickTimeTexts("TIMING STRIKE\n<size=58%>Tap / Click / Space</size>", "", Color.black);
        UpdateQuickTimeMeterVisuals(0f, perfectWindow, goodWindow);
        Canvas.ForceUpdateCanvases();
        yield return null;

        float elapsed = 0f;
        QuickTimeResult result = QuickTimeResult.Miss;
        bool pressed = false;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            UpdateQuickTimeMeterVisuals(progress, perfectWindow, goodWindow);

            if (ConsumeQuickTimeInput())
            {
                result = EvaluateQuickTimeResult(progress, perfectWindow, goodWindow);
                pressed = true;
                break;
            }

            yield return null;
        }

        if (!pressed) result = QuickTimeResult.Miss;

        ApplyQuickTimeFeedback(result);
        if (result == QuickTimeResult.Perfect) RecordPerfectStrike();
        onResolved?.Invoke(result);

        yield return new WaitForSecondsRealtime(0.38f);
        ShowQuickTimeOverlay(false);
        quickTimeInputQueued = false;
        isQuickTimeActive = false;
    }

    private bool ConsumeQuickTimeInput()
    {
        bool pressed = quickTimeInputQueued;

        if (!pressed && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            pressed = true;
        }

        if (!pressed && Input.GetMouseButtonDown(0))
        {
            pressed = true;
        }

        if (!pressed && Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                if (Input.GetTouch(i).phase == TouchPhase.Began)
                {
                    pressed = true;
                    break;
                }
            }
        }

        quickTimeInputQueued = false;
        return pressed;
    }

    private QuickTimeResult EvaluateQuickTimeResult(float progress, float perfectWindow, float goodWindow)
    {
        float distanceToCenter = Mathf.Abs(progress - 0.5f);
        if (distanceToCenter <= perfectWindow) return QuickTimeResult.Perfect;
        if (distanceToCenter <= goodWindow) return QuickTimeResult.Good;
        return QuickTimeResult.Miss;
    }

    private void ApplyQuickTimeFeedback(QuickTimeResult result)
    {
        switch (result)
        {
            case QuickTimeResult.Perfect:
                SetQuickTimeTexts("<color=#7A4A00>PERFECT!</color>", "Enemy stunned for 5s", new Color(0.48f, 0.29f, 0f, 1f));
                break;
            case QuickTimeResult.Good:
                SetQuickTimeTexts("<color=#0B5D1E>GOOD!</color>", "Enemy stunned for 3s", new Color(0.04f, 0.36f, 0.12f, 1f));
                break;
            default:
                SetQuickTimeTexts("<color=#303030>MISS</color>", "No stun", new Color(0.19f, 0.19f, 0.19f, 1f));
                break;
        }
    }

    private void SetQuickTimeTexts(string prompt, string result, Color resultColor)
    {
        if (combatPanelRefs == null) return;

        if (combatPanelRefs.quickTimePromptText != null) combatPanelRefs.quickTimePromptText.text = prompt;
        if (combatPanelRefs.quickTimeResultText != null)
        {
            combatPanelRefs.quickTimeResultText.text = result;
            combatPanelRefs.quickTimeResultText.color = resultColor;
            combatPanelRefs.quickTimeResultText.gameObject.SetActive(!string.IsNullOrWhiteSpace(result));
        }
    }

    private void ShowQuickTimeOverlay(bool isVisible)
    {
        if (combatPanelRefs == null || combatPanelRefs.quickTimeGroup == null) return;

        combatPanelRefs.quickTimeGroup.SetActive(isVisible);
        if (isVisible) combatPanelRefs.quickTimeGroup.transform.SetAsLastSibling();
    }

    private void OnQuickTimeTapPressed()
    {
        quickTimeInputQueued = true;
    }

    private void EnsureQuickTimeOverlayRefs()
    {
        if (combatPanelRefs == null || panelCombat == null) return;

        if (combatPanelRefs.quickTimeGroup == null)
        {
            GameObject group = new GameObject("QuickTimeGroup");
            group.transform.SetParent(panelCombat.transform, false);

            RectTransform rect = group.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = group.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.18f);

            Button button = group.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = background;

            combatPanelRefs.quickTimeGroup = group;
            combatPanelRefs.quickTimeTapButton = button;
        }

        if (combatPanelRefs.quickTimeTapButton == null)
        {
            combatPanelRefs.quickTimeTapButton = combatPanelRefs.quickTimeGroup.GetComponent<Button>() ?? combatPanelRefs.quickTimeGroup.AddComponent<Button>();
            combatPanelRefs.quickTimeTapButton.transition = Selectable.Transition.None;
        }

        combatPanelRefs.quickTimeTapButton.onClick.RemoveListener(OnQuickTimeTapPressed);
        combatPanelRefs.quickTimeTapButton.onClick.AddListener(OnQuickTimeTapPressed);

        if (combatPanelRefs.quickTimePromptText == null)
        {
            combatPanelRefs.quickTimePromptText = EnsureQuickTimeText("QuickTimePromptText", combatPanelRefs.quickTimeGroup.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 82f), new Vector2(420f, 84f), 28f, TextAlignmentOptions.Center, Color.black);
        }

        if (combatPanelRefs.quickTimeResultText == null)
        {
            combatPanelRefs.quickTimeResultText = EnsureQuickTimeText("QuickTimeResultText", combatPanelRefs.quickTimeGroup.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(420f, 52f), 24f, TextAlignmentOptions.Center, Color.black);
        }

        if (combatPanelRefs.quickTimeTrackImage == null)
        {
            combatPanelRefs.quickTimeTrackImage = EnsureQuickTimeImage("QuickTimeTrack", combatPanelRefs.quickTimeGroup.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 26f), new Color(0.12f, 0.05f, 0.05f, 0.92f));
        }

        EnsureQuickTimeTrackMask();

        if (combatPanelRefs.quickTimeGoodZoneImage == null)
        {
            combatPanelRefs.quickTimeGoodZoneImage = EnsureQuickTimeImage("QuickTimeGoodZone", combatPanelRefs.quickTimeTrackImage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 18f), new Color(0.3f, 0.85f, 0.45f, 0.65f));
        }

        if (combatPanelRefs.quickTimePerfectZoneImage == null)
        {
            combatPanelRefs.quickTimePerfectZoneImage = EnsureQuickTimeImage("QuickTimePerfectZone", combatPanelRefs.quickTimeTrackImage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 22f), new Color(1f, 0.82f, 0.25f, 0.95f));
        }

        if (combatPanelRefs.quickTimeCursorImage == null)
        {
            combatPanelRefs.quickTimeCursorImage = EnsureQuickTimeImage("QuickTimeCursor", combatPanelRefs.quickTimeTrackImage.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 34f), new Color(1f, 1f, 1f, 1f));
        }

        NormalizeQuickTimeVisualHierarchy();

        if (combatPanelRefs.quickTimeResultText != null) combatPanelRefs.quickTimeResultText.gameObject.SetActive(false);
        combatPanelRefs.quickTimeGroup.SetActive(false);
    }

    private void EnsureQuickTimeTrackMask()
    {
        if (combatPanelRefs == null || combatPanelRefs.quickTimeTrackImage == null) return;

        GameObject trackObject = combatPanelRefs.quickTimeTrackImage.gameObject;
        if (trackObject.GetComponent<RectMask2D>() == null)
        {
            trackObject.AddComponent<RectMask2D>();
        }
    }

    private void NormalizeQuickTimeVisualHierarchy()
    {
        if (combatPanelRefs == null || combatPanelRefs.quickTimeTrackImage == null) return;

        Transform trackTransform = combatPanelRefs.quickTimeTrackImage.transform;
        ConfigureQuickTimeTrackChild(combatPanelRefs.quickTimeGoodZoneImage, trackTransform, new Vector2(110f, 18f), Vector2.zero);
        ConfigureQuickTimeTrackChild(combatPanelRefs.quickTimePerfectZoneImage, trackTransform, new Vector2(36f, 22f), Vector2.zero);
        ConfigureQuickTimeTrackChild(combatPanelRefs.quickTimeCursorImage, trackTransform, new Vector2(14f, 34f), Vector2.zero);

        if (combatPanelRefs.quickTimeGoodZoneImage != null) combatPanelRefs.quickTimeGoodZoneImage.transform.SetSiblingIndex(0);
        if (combatPanelRefs.quickTimePerfectZoneImage != null) combatPanelRefs.quickTimePerfectZoneImage.transform.SetSiblingIndex(1);
        if (combatPanelRefs.quickTimeCursorImage != null) combatPanelRefs.quickTimeCursorImage.transform.SetSiblingIndex(2);
    }

    private void ConfigureQuickTimeTrackChild(Image image, Transform trackTransform, Vector2 defaultSize, Vector2 anchoredPosition)
    {
        if (image == null || trackTransform == null) return;

        if (image.transform.parent != trackTransform)
        {
            image.transform.SetParent(trackTransform, false);
        }

        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        if (rect.sizeDelta == Vector2.zero) rect.sizeDelta = defaultSize;
        image.raycastTarget = false;
    }

    private TextMeshProUGUI EnsureQuickTimeText(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        if (parent == null) return null;

        Transform existing = parent.Find(objectName);
        TextMeshProUGUI tmp = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
        if (tmp == null)
        {
            GameObject textObject = new GameObject(objectName);
            textObject.transform.SetParent(parent, false);
            tmp = textObject.AddComponent<TextMeshProUGUI>();
        }

        if (combatPanelRefs != null && combatPanelRefs.playerNameText != null)
        {
            tmp.font = combatPanelRefs.playerNameText.font;
            tmp.fontSharedMaterial = combatPanelRefs.playerNameText.fontSharedMaterial;
        }

        RectTransform rect = tmp.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.outlineColor = Color.black;
        tmp.outlineWidth = 0.28f;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private Image EnsureQuickTimeImage(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
    {
        if (parent == null) return null;

        Transform existing = parent.Find(objectName);
        Image image = existing != null ? existing.GetComponent<Image>() : null;
        if (image == null)
        {
            GameObject imageObject = new GameObject(objectName);
            imageObject.transform.SetParent(parent, false);
            image = imageObject.AddComponent<Image>();
        }

        RectTransform rect = image.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void UpdateQuickTimeMeterVisuals(float progress, float perfectWindow, float goodWindow)
    {
        if (combatPanelRefs == null || combatPanelRefs.quickTimeTrackImage == null) return;

        RectTransform trackRect = combatPanelRefs.quickTimeTrackImage.rectTransform;
        float trackWidth = trackRect.rect.width;
        if (trackWidth <= 0f) return;

        if (combatPanelRefs.quickTimeGoodZoneImage != null)
        {
            RectTransform goodRect = combatPanelRefs.quickTimeGoodZoneImage.rectTransform;
            float width = Mathf.Min(trackWidth * goodWindow * 2f, trackWidth);
            goodRect.sizeDelta = new Vector2(width, goodRect.sizeDelta.y);
            goodRect.anchoredPosition = Vector2.zero;
        }

        if (combatPanelRefs.quickTimePerfectZoneImage != null)
        {
            RectTransform perfectRect = combatPanelRefs.quickTimePerfectZoneImage.rectTransform;
            float width = Mathf.Min(trackWidth * perfectWindow * 2f, trackWidth);
            perfectRect.sizeDelta = new Vector2(width, perfectRect.sizeDelta.y);
            perfectRect.anchoredPosition = Vector2.zero;
        }

        if (combatPanelRefs.quickTimeCursorImage != null)
        {
            RectTransform cursorRect = combatPanelRefs.quickTimeCursorImage.rectTransform;
            float startX = -trackWidth / 2f;
            float endX = trackWidth / 2f;
            float newX = Mathf.Lerp(startX, endX, progress);
            cursorRect.anchoredPosition = new Vector2(newX, 0f);
        }
    }

    private struct StatusIconEntry
    {
        public Sprite icon;
        public string label;
        public float remainingSeconds;
        public Color fallbackColor;
        public string tooltipTitle;
        public string tooltipBody;

        public StatusIconEntry(Sprite icon, string label, float remainingSeconds, Color fallbackColor, string tooltipTitle, string tooltipBody)
        {
            this.icon = icon;
            this.label = label;
            this.remainingSeconds = remainingSeconds;
            this.fallbackColor = fallbackColor;
            this.tooltipTitle = string.IsNullOrWhiteSpace(tooltipTitle) ? label : tooltipTitle.Trim();
            this.tooltipBody = string.IsNullOrWhiteSpace(tooltipBody) ? "Temporary combat effect." : tooltipBody.Trim();
        }
    }

    private void RefreshStatusEffectIcons(bool isBase)
    {
        if (combat == null || combatPanelRefs == null) return;

        List<StatusIconEntry> playerStatuses = BuildPlayerStatusEntries();
        List<StatusIconEntry> enemyStatuses = isBase ? new List<StatusIconEntry>() : BuildEnemyStatusEntries();

        string playerKey = BuildStatusKey(playerStatuses);
        string enemyKey = BuildStatusKey(enemyStatuses);

        if (playerKey != lastPlayerStatusKey)
        {
            RebuildStatusGrid(combatPanelRefs.playerStatusGrid, playerStatuses, "PlayerStatus");
            lastPlayerStatusKey = playerKey;
        }

        if (enemyKey != lastEnemyStatusKey)
        {
            RebuildStatusGrid(combatPanelRefs.enemyStatusGrid, enemyStatuses, "EnemyStatus");
            lastEnemyStatusKey = enemyKey;
        }
    }

    private void RefreshEndlessStatusEffectIcons(IReadOnlyList<ActiveEffect> playerEffects, IReadOnlyList<ActiveWeaponEffect> enemyEffects)
    {
        if (combatPanelRefs == null) return;

        List<StatusIconEntry> playerStatuses = new List<StatusIconEntry>();
        if (playerEffects != null)
        {
            foreach (ActiveEffect effect in playerEffects)
            {
                if (effect == null || effect.effectType == StatusEffectType.None || effect.duration <= 0f) continue;
                playerStatuses.Add(GetStatusEffectIconEntry(effect.effectType, effect.duration));
            }
        }

        List<StatusIconEntry> enemyStatuses = new List<StatusIconEntry>();
        if (enemyEffects != null)
        {
            foreach (ActiveWeaponEffect effect in enemyEffects)
            {
                if (effect == null || effect.effectType == WeaponEffect.None || effect.duration <= 0f) continue;
                if (effect.effectType == WeaponEffect.HealOverTime || effect.effectType == WeaponEffect.LowHpDamageBoost) continue;
                enemyStatuses.Add(GetWeaponEffectIconEntry(effect.effectType, effect.duration));
            }
        }

        string playerKey = BuildStatusKey(playerStatuses);
        string enemyKey = BuildStatusKey(enemyStatuses);
        if (playerKey != lastPlayerStatusKey)
        {
            RebuildStatusGrid(combatPanelRefs.playerStatusGrid, playerStatuses, "PlayerStatus");
            lastPlayerStatusKey = playerKey;
        }

        if (enemyKey != lastEnemyStatusKey)
        {
            RebuildStatusGrid(combatPanelRefs.enemyStatusGrid, enemyStatuses, "EnemyStatus");
            lastEnemyStatusKey = enemyKey;
        }
    }

    private List<StatusIconEntry> BuildPlayerStatusEntries()
    {
        List<StatusIconEntry> entries = new List<StatusIconEntry>();

        if (combat.ActivePlayerBuff != ConsumableEffect.None && combat.BuffTimer > 0f)
        {
            entries.Add(GetPlayerBuffIconEntry(combat.ActivePlayerBuff, combat.BuffTimer));
        }

        if (combat.PlayerStatusEffects != null)
        {
            foreach (ActiveEffect effect in combat.PlayerStatusEffects)
            {
                if (effect == null || effect.effectType == StatusEffectType.None || effect.duration <= 0f) continue;
                entries.Add(GetStatusEffectIconEntry(effect.effectType, effect.duration));
            }
        }

        if (combat.EnemyWeaponEffects != null)
        {
            foreach (ActiveWeaponEffect effect in combat.EnemyWeaponEffects)
            {
                if (effect == null || effect.duration <= 0f) continue;
                if (effect.effectType == WeaponEffect.HealOverTime)
                {
                    TooltipContent tooltip = GlossaryDatabase.GetTooltip("REGEN");
                    entries.Add(new StatusIconEntry(iconHeal, "REGEN", effect.duration, new Color(0.1f, 0.75f, 0.25f, 0.9f), tooltip.Title, tooltip.Body));
                }

                if (effect.effectType == WeaponEffect.LowHpDamageBoost)
                {
                    TooltipContent tooltip = GlossaryDatabase.GetTooltip("LOW_HP_DMG");
                    entries.Add(new StatusIconEntry(iconLowHpDmg, "LOW", effect.duration, new Color(0.8f, 0.1f, 0.1f, 0.9f), tooltip.Title, tooltip.Body));
                }
            }
        }

        return entries;
    }

    private List<StatusIconEntry> BuildEnemyStatusEntries()
    {
        List<StatusIconEntry> entries = new List<StatusIconEntry>();
        if (combat.CurrentEnemyConfig == null || combat.EnemyWeaponEffects == null) return entries;

        foreach (ActiveWeaponEffect effect in combat.EnemyWeaponEffects)
        {
            if (effect == null || effect.effectType == WeaponEffect.None || effect.duration <= 0f) continue;
            if (effect.effectType == WeaponEffect.HealOverTime || effect.effectType == WeaponEffect.LowHpDamageBoost) continue;
            entries.Add(GetWeaponEffectIconEntry(effect.effectType, effect.duration));
        }

        return entries;
    }

    private StatusIconEntry GetPlayerBuffIconEntry(ConsumableEffect effect, float timer)
    {
        switch (effect)
        {
            case ConsumableEffect.BuffAttack:
                return new StatusIconEntry(iconBuffAtk, "ATK", timer, new Color(0.85f, 0.15f, 0.1f, 0.9f), "Attack Buff", GlossaryDatabase.GetConsumableTooltip(ConsumableEffect.BuffAttack).Body);
            case ConsumableEffect.BuffSpeed:
                return new StatusIconEntry(iconBuffSpd, "SPD", timer, new Color(0.1f, 0.55f, 0.9f, 0.9f), "Speed Buff", GlossaryDatabase.GetConsumableTooltip(ConsumableEffect.BuffSpeed).Body);
            case ConsumableEffect.BuffMaxHP:
                return new StatusIconEntry(iconBuffHp, "HP", timer, new Color(0.1f, 0.7f, 0.25f, 0.9f), "Max HP Buff", GlossaryDatabase.GetConsumableTooltip(ConsumableEffect.BuffMaxHP).Body);
            default:
                return new StatusIconEntry(iconHeal, effect.ToString(), timer, new Color(0.2f, 0.6f, 0.2f, 0.9f), effect.ToString(), "Temporary consumable effect.");
        }
    }

    private StatusIconEntry GetStatusEffectIconEntry(StatusEffectType effect, float timer)
    {
        switch (effect)
        {
            case StatusEffectType.Burn:
                return BuildStatusEntry(iconBurn, "BURN", timer, new Color(1f, 0.25f, 0.05f, 0.9f), StatusEffectType.Burn);
            case StatusEffectType.Poison:
                return BuildStatusEntry(iconPoison, "POISON", timer, new Color(0.25f, 0.8f, 0.1f, 0.9f), StatusEffectType.Poison);
            case StatusEffectType.Bleed:
                return BuildStatusEntry(iconBleed, "BLEED", timer, new Color(0.8f, 0.02f, 0.02f, 0.9f), StatusEffectType.Bleed);
            case StatusEffectType.Stun:
                return BuildStatusEntry(iconStun, "STUN", timer, new Color(1f, 0.82f, 0.1f, 0.9f), StatusEffectType.Stun);
            case StatusEffectType.Blind:
                return BuildStatusEntry(iconBlind, "BLIND", timer, new Color(0.1f, 0.1f, 0.12f, 0.9f), StatusEffectType.Blind);
            case StatusEffectType.AttackBuff:
                return BuildStatusEntry(iconBuffAtk, "ATK", timer, new Color(0.85f, 0.15f, 0.1f, 0.9f), StatusEffectType.AttackBuff);
            case StatusEffectType.SpeedBuff:
                return BuildStatusEntry(iconBuffSpd, "SPD", timer, new Color(0.1f, 0.55f, 0.9f, 0.9f), StatusEffectType.SpeedBuff);
            case StatusEffectType.Regeneration:
                return BuildStatusEntry(iconHeal, "REGEN", timer, new Color(0.1f, 0.75f, 0.25f, 0.9f), StatusEffectType.Regeneration);
            default:
                return BuildStatusEntry(iconBuffHp, effect.ToString(), timer, new Color(0.35f, 0.35f, 0.35f, 0.9f), effect);
        }
    }

    private StatusIconEntry GetWeaponEffectIconEntry(WeaponEffect effect, float timer)
    {
        switch (effect)
        {
            case WeaponEffect.Burn:
                return BuildWeaponEffectEntry(iconBurn, "BURN", timer, new Color(1f, 0.25f, 0.05f, 0.9f), WeaponEffect.Burn);
            case WeaponEffect.Poison:
                return BuildWeaponEffectEntry(iconPoison, "POISON", timer, new Color(0.25f, 0.8f, 0.1f, 0.9f), WeaponEffect.Poison);
            case WeaponEffect.Bleed:
                return BuildWeaponEffectEntry(iconBleed, "BLEED", timer, new Color(0.8f, 0.02f, 0.02f, 0.9f), WeaponEffect.Bleed);
            case WeaponEffect.Stun:
                return BuildWeaponEffectEntry(iconStun, "STUN", timer, new Color(1f, 0.82f, 0.1f, 0.9f), WeaponEffect.Stun);
            case WeaponEffect.Blind:
                return BuildWeaponEffectEntry(iconBlind, "BLIND", timer, new Color(0.1f, 0.1f, 0.12f, 0.9f), WeaponEffect.Blind);
            case WeaponEffect.Execute:
                return BuildWeaponEffectEntry(iconLowHpDmg, "EXEC", timer, new Color(0.8f, 0.1f, 0.1f, 0.9f), WeaponEffect.Execute);
            default:
                return BuildWeaponEffectEntry(iconLowHpDmg, effect.ToString(), timer, new Color(0.35f, 0.35f, 0.35f, 0.9f), effect);
        }
    }

    private StatusIconEntry BuildStatusEntry(Sprite icon, string label, float timer, Color fallbackColor, StatusEffectType effect)
    {
        TooltipContent tooltip = GlossaryDatabase.GetStatusTooltip(effect);
        return new StatusIconEntry(icon, label, timer, fallbackColor, tooltip.Title, tooltip.Body);
    }

    private StatusIconEntry BuildWeaponEffectEntry(Sprite icon, string label, float timer, Color fallbackColor, WeaponEffect effect)
    {
        TooltipContent tooltip = GlossaryDatabase.GetWeaponEffectTooltip(effect);
        return new StatusIconEntry(icon, label, timer, fallbackColor, tooltip.Title, tooltip.Body);
    }

    private string BuildStatusKey(List<StatusIconEntry> entries)
    {
        if (entries == null || entries.Count == 0) return "none";

        List<string> parts = new List<string>();
        foreach (StatusIconEntry entry in entries)
        {
            parts.Add($"{entry.label}:{Mathf.CeilToInt(Mathf.Max(0f, entry.remainingSeconds))}:{(entry.icon != null ? entry.icon.name : "fallback")}");
        }

        return string.Join("|", parts);
    }

    private void RebuildStatusGrid(Transform grid, List<StatusIconEntry> entries, string objectPrefix)
    {
        if (grid == null)
        {
            if (entries != null && entries.Count > 0)
            {
                if (objectPrefix == "PlayerStatus" && !warnedMissingPlayerStatusGrid)
                {
                    Debug.LogWarning("[GameFlow] Player status effect is active, but combatPanelRefs.playerStatusGrid is not assigned.");
                    warnedMissingPlayerStatusGrid = true;
                }
                else if (objectPrefix == "EnemyStatus" && !warnedMissingEnemyStatusGrid)
                {
                    Debug.LogWarning("[GameFlow] Enemy status effect is active, but combatPanelRefs.enemyStatusGrid is not assigned.");
                    warnedMissingEnemyStatusGrid = true;
                }
            }

            return;
        }

        for (int i = grid.childCount - 1; i >= 0; i--)
        {
            Transform child = grid.GetChild(i);
            if (child != null && child.name.StartsWith(objectPrefix, StringComparison.Ordinal))
            {
                Destroy(child.gameObject);
            }
        }

        if (entries == null) return;
        foreach (StatusIconEntry entry in entries)
        {
            CreateStatusIcon(grid, entry, objectPrefix);
        }
    }

    private void CreateStatusIcon(Transform parent, StatusIconEntry entry, string objectPrefix)
    {
        bool usePrefab = combatPanelRefs != null && combatPanelRefs.statusEffectPrefab != null;
        GameObject iconObject = usePrefab
            ? Instantiate(combatPanelRefs.statusEffectPrefab, parent, false)
            : new GameObject($"{objectPrefix}_{entry.label}");

        iconObject.name = $"{objectPrefix}_{entry.label}";
        if (!usePrefab) iconObject.transform.SetParent(parent, false);
        iconObject.SetActive(true);

        RectTransform rect = iconObject.GetComponent<RectTransform>() ?? iconObject.AddComponent<RectTransform>();
        if (rect.sizeDelta == Vector2.zero) rect.sizeDelta = new Vector2(42f, 42f);

        Image image = usePrefab
            ? ResolveStatusPrefabImage(iconObject)
            : iconObject.AddComponent<Image>();

        if (image == null) image = iconObject.AddComponent<Image>();
        image.raycastTarget = true;
        if (entry.icon != null)
        {
            image.sprite = entry.icon;
            image.color = Color.white;
            image.preserveAspect = true;
        }
        else
        {
            image.color = entry.fallbackColor;
        }

        if (!usePrefab)
        {
            Outline outline = iconObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = false;
        }

        HoverTooltipTarget tooltip = iconObject.GetComponent<HoverTooltipTarget>() ?? iconObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() =>
        {
            string body = $"{entry.tooltipBody}\n\nTime Left: {GameTextFormatter.FormatSeconds(entry.remainingSeconds)}";
            return new TooltipContent(entry.tooltipTitle, body);
        });

        TextMeshProUGUI timerText = usePrefab
            ? ResolveStatusPrefabText(iconObject)
            : CreateStatusIconText(iconObject.transform, entry.icon == null ? entry.label : Mathf.CeilToInt(entry.remainingSeconds).ToString(), entry.icon == null ? 10f : 14f);

        if (timerText != null)
        {
            ApplyStatusIconText(timerText, entry.icon == null ? entry.label : Mathf.CeilToInt(entry.remainingSeconds).ToString(), entry.icon == null ? 10f : 14f);
        }
    }

    private Image ResolveStatusPrefabImage(GameObject root)
    {
        if (root == null) return null;

        string[] preferredNames = { "Icon", "Image", "EffectIcon", "StatusIcon" };
        Image[] images = root.GetComponentsInChildren<Image>(true);
        foreach (string preferredName in preferredNames)
        {
            Transform child = root.transform.Find(preferredName);
            Image namedImage = child != null ? child.GetComponent<Image>() : null;
            if (namedImage != null) return namedImage;

            if (images == null) continue;
            foreach (Image image in images)
            {
                if (image != null && string.Equals(image.gameObject.name, preferredName, StringComparison.OrdinalIgnoreCase))
                {
                    return image;
                }
            }
        }

        return images != null && images.Length > 0 ? images[0] : null;
    }

    private TextMeshProUGUI ResolveStatusPrefabText(GameObject root)
    {
        if (root == null) return null;

        string[] preferredNames = { "Timer", "Time", "Label", "Text", "Count" };
        TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (string preferredName in preferredNames)
        {
            Transform child = root.transform.Find(preferredName);
            TextMeshProUGUI namedText = child != null ? child.GetComponent<TextMeshProUGUI>() : null;
            if (namedText != null) return namedText;

            if (texts == null) continue;
            foreach (TextMeshProUGUI text in texts)
            {
                if (text != null && string.Equals(text.gameObject.name, preferredName, StringComparison.OrdinalIgnoreCase))
                {
                    return text;
                }
            }
        }

        return texts != null && texts.Length > 0 ? texts[0] : null;
    }

    private TextMeshProUGUI CreateStatusIconText(Transform parent, string text, float fontSize)
    {
        GameObject textObject = new GameObject("Timer");
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        ApplyStatusIconText(tmp, text, fontSize);
        return tmp;
    }

    private void ApplyStatusIconText(TextMeshProUGUI tmp, string text, float fontSize)
    {
        if (tmp == null) return;

        tmp.gameObject.SetActive(true);

        if (combatPanelRefs != null && combatPanelRefs.playerNameText != null)
        {
            tmp.font = combatPanelRefs.playerNameText.font;
            tmp.fontSharedMaterial = combatPanelRefs.playerNameText.fontSharedMaterial;
        }

        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.black;
        tmp.outlineColor = Color.black;
        tmp.outlineWidth = 0.25f;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void ToggleSettings() { 
        isAudioMuted = !isAudioMuted; 
        LogFlow($"Toggle settings. isAudioMuted={isAudioMuted}.");
        PlayerPrefs.SetInt("GameMuted", isAudioMuted ? 1 : 0); 
        ApplyAudioSettings(); 
    }

    private void ApplyAudioSettings() { 
        AudioListener.volume = isAudioMuted ? 0f : 1f; 
        SafeUI(() => { if (mainMenuRefs.soundStatusText != null) mainMenuRefs.soundStatusText.text = isAudioMuted ? "Sound: OFF" : "Sound: ON"; });
    }

    private void BindButton(Button b, UnityEngine.Events.UnityAction a, string n) { 
        if (b != null) { 
            ApplyButtonMotion(b);
            try {
                b.onClick.RemoveAllListeners(); 
                b.onClick.AddListener(() => { PlayUISFX(clickSound); a?.Invoke(); }); 
            } catch { } // Ignored if failed
        } 
    }

    private void ApplyButtonMotion(Button button, bool allowColorTransition = true)
    {
        ButtonChildGraphicState.Ensure(button, !allowColorTransition);
    }

    private void PlayBGM(AudioClip c)
    {
        EnsurePersistentBGMSource();
        if (bgmSource == null || c == null) return;

        if (!bgmSource.isPlaying && bgmSource.clip != c)
        {
            bgmSource.clip = c;
        }

        bgmSource.loop = true;
        if (!bgmSource.isPlaying)
        {
            bgmSource.Play();
        }
    }
    private void PlayUISFX(AudioClip c) { if (uiSfxSource != null && c != null) uiSfxSource.PlayOneShot(c); }
    private void PlayPlayerSFX(AudioClip c) { if (playerSfxSource != null && c != null) playerSfxSource.PlayOneShot(c); }
    private void PlayEnemySFX(AudioClip c) { if (enemySfxSource != null && c != null) enemySfxSource.PlayOneShot(c); }
    private void RestoreAreaBGM() => RefreshContextBGM();
    private void OpenInventory() { LogFlow("Open inventory."); skillGachaPanel?.CloseAll(); soulPanel?.Close(); shopPanel?.Close(); invenstoryPanel?.Open(); RefreshContextBGM(); }
    private void CloseInventory() { LogFlow("Close inventory."); invenstoryPanel?.Close(); RefreshContextBGM(); }
    private void OpenShop() { LogFlow("Open shop."); skillGachaPanel?.CloseAll(); soulPanel?.Close(); invenstoryPanel?.Close(); shopPanel?.Open(); BringShopPanelToFront(); RefreshContextBGM(); }
    private void OpenShopAtIndex(int shopIndex) { LogFlow($"Open shop index={shopIndex}."); skillGachaPanel?.CloseAll(); soulPanel?.Close(); invenstoryPanel?.Close(); shopPanel?.OpenShop(shopIndex); BringShopPanelToFront(); RefreshContextBGM(); }
    private void CloseShop() { LogFlow("Close shop."); shopPanel?.Close(); RefreshContextBGM(); }
    private void OpenSoulPanel() { LogFlow("Open soul panel."); skillGachaPanel?.CloseAll(); invenstoryPanel?.Close(); shopPanel?.Close(); soulPanel?.Open(); RefreshContextBGM(); }
    private void CloseSoulPanel() { LogFlow("Close soul panel."); soulPanel?.Close(); RefreshContextBGM(); }
    private void OpenSkillPanel() { LogFlow("Open skill panel."); skillGachaPanel?.CloseGachaShopPanel(); soulPanel?.Close(); invenstoryPanel?.Close(); shopPanel?.Close(); skillGachaPanel?.OpenSkillPanel(); RefreshContextBGM(); }
    private void CloseSkillPanel() { LogFlow("Close skill panel."); skillGachaPanel?.CloseSkillPanel(); RefreshContextBGM(); }
    private void OpenGachaShopPanel() { LogFlow("Open gacha shop panel."); skillGachaPanel?.CloseSkillPanel(); soulPanel?.Close(); invenstoryPanel?.Close(); shopPanel?.Close(); skillGachaPanel?.OpenGachaShopPanel(); RefreshContextBGM(); }
    private void CloseGachaShopPanel() { LogFlow("Close gacha shop panel."); skillGachaPanel?.CloseGachaShopPanel(); RefreshContextBGM(); }

    private void HandleSoulSocketButton()
    {
        if (soulPanel == null) return;

        PlayerStatSnapshot before = CapturePlayerStatSnapshot();
        if (soulPanel.SocketSelectedSoul())
        {
            ShowStatIncreasePopup(before, "SOUL POWER RISES!");
            UpdateInfoPanelText();
        }
    }

    private void HandleSoulUnsocketButton()
    {
        if (soulPanel == null) return;

        if (soulPanel.UnsocketSelectedSoul())
        {
            UpdateInfoPanelText();
        }
    }

    private void HandleInventoryMainAction()
    {
        if (invenstoryPanel == null) return;

        pendingEquipmentStatSnapshot = CapturePlayerStatSnapshot();
        invenstoryPanel.ExecuteMainAction();
        if (!invenstoryPanel.HasPendingEquipmentChange())
        {
            pendingEquipmentStatSnapshot = default;
        }
    }

    private void HandleEquipmentChanged()
    {
        ShowStatIncreasePopup(pendingEquipmentStatSnapshot, "GEAR POWER RISES!");
        pendingEquipmentStatSnapshot = default;
        UpdateInfoPanelText();
    }

    private void BringShopPanelToFront()
    {
        if (shopPanelRefs != null && shopPanelRefs.panelObject != null)
        {
            shopPanelRefs.panelObject.transform.SetAsLastSibling();
        }
    }

    private void TravelToBase() {
        if (combat == null || combat.CurrentClass == null) return;
        LogFlow("Travel to base.");
        combat.TravelToArea(0, "Returning to BASE...");
        TryShowAreaStory(0, false);
        SaveCurrentGame(combat.CurrentClass.className);
        if (isArenaOpen) CloseArenaPanel();
        RefreshContextBGM();
    }
    private void UpdateHudBars() => UpdateUI("");

    private void InitializeCombatActionTextStyles()
    {
        if (combatOverlayRefs == null) return;

        StyleCombatActionText(combatOverlayRefs.playerActionText, new Color(0.48f, 0.29f, 0f, 1f));
        StyleCombatActionText(combatOverlayRefs.enemyActionText, new Color(0.48f, 0f, 0f, 1f));
    }

    private void StyleCombatActionText(TextMeshProUGUI text, Color color)
    {
        if (text == null) return;

        text.text = "";
        text.color = color;
        text.fontStyle = FontStyles.Bold;
        text.outlineColor = Color.black;
        text.outlineWidth = 0.25f;
    }
    
    private void TriggerAttackVisual(Image img, float moveX, bool isPlayerActor, string actionCue)
    {
        if (img == null) return;

        ShowCombatActionCue(isPlayerActor, actionCue);
        CaptureImageBaseTransform(img);
        RectTransform actorPanel = ResolveActorPanelRect(img);
        CapturePanelBaseTransform(actorPanel);
        StopImageMotion(img);
        Coroutine coroutine = StartCoroutine(AttackLungeCoroutine(img, actorPanel, GetBasePanelPosition(actorPanel), originalImageScales[img], originalImageColors[img], moveX, isPlayerActor));
        activeShakeCoroutines[img] = coroutine;
    }

    private void ShowCombatActionCue(bool isPlayerActor, string message)
    {
        if (combatOverlayRefs == null) return;

        TextMeshProUGUI actionText = isPlayerActor ? combatOverlayRefs.playerActionText : combatOverlayRefs.enemyActionText;
        if (actionText == null || string.IsNullOrWhiteSpace(message)) return;

        actionText.text = message;
    }

    private void PulseRewardNotice(TextMeshProUGUI noticeText)
    {
        if (noticeText == null || !gameObject.activeInHierarchy) return;

        if (rewardNoticePulseCoroutine != null)
        {
            StopCoroutine(rewardNoticePulseCoroutine);
            if (pulsingRewardNoticeText != null)
            {
                pulsingRewardNoticeText.rectTransform.localScale = rewardNoticeBaseScale;
                pulsingRewardNoticeText.color = rewardNoticeBaseColor;
            }
        }

        if (!hasRewardNoticeBaseVisual || pulsingRewardNoticeText != noticeText)
        {
            rewardNoticeBaseScale = noticeText.rectTransform.localScale;
            rewardNoticeBaseColor = noticeText.color;
            hasRewardNoticeBaseVisual = true;
        }

        pulsingRewardNoticeText = noticeText;
        rewardNoticePulseCoroutine = StartCoroutine(PulseRewardNoticeCoroutine(noticeText));
    }

    private IEnumerator PulseRewardNoticeCoroutine(TextMeshProUGUI noticeText)
    {
        if (noticeText == null) yield break;

        RectTransform rect = noticeText.rectTransform;
        Vector3 baseScale = rewardNoticeBaseScale;
        Color baseColor = rewardNoticeBaseColor;
        Color flashColor = new Color(1f, 0.93f, 0.55f, baseColor.a);
        float duration = 0.34f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (noticeText == null) yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float punch = Mathf.Sin(t * Mathf.PI);
            rect.localScale = baseScale * (1f + 0.12f * punch);
            noticeText.color = Color.Lerp(baseColor, flashColor, punch);
            yield return null;
        }

        if (noticeText != null)
        {
            rect.localScale = baseScale;
            noticeText.color = baseColor;
        }

        rewardNoticePulseCoroutine = null;
    }

    private IEnumerator AttackLungeCoroutine(Image img, RectTransform actorPanel, Vector2 basePanelPosition, Vector3 baseScale, Color baseColor, float moveX, bool isPlayerActor)
    {
        if (img == null) yield break;

        RectTransform rect = img.rectTransform;
        RectTransform motionRect = actorPanel != null ? actorPanel : rect;
        Vector2 motionBasePosition = actorPanel != null ? basePanelPosition : rect.anchoredPosition;
        Vector2 targetPosition = motionBasePosition + new Vector2(moveX, 0f);
        float durationOut = 0.12f;
        float durationBack = 0.16f;
        float elapsed = 0f;
        Color attackTint = isPlayerActor ? new Color(1f, 0.92f, 0.55f, 1f) : new Color(1f, 0.55f, 0.55f, 1f);

        while (elapsed < durationOut)
        {
            if (img == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / durationOut);
            motionRect.anchoredPosition = Vector2.Lerp(motionBasePosition, targetPosition, t);
            rect.localScale = Vector3.Lerp(baseScale, baseScale * 1.08f, t);
            img.color = Color.Lerp(baseColor, attackTint, t * 0.9f);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < durationBack)
        {
            if (img == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / durationBack);
            motionRect.anchoredPosition = Vector2.Lerp(targetPosition, motionBasePosition, t);
            rect.localScale = Vector3.Lerp(baseScale * 1.08f, baseScale, t);
            img.color = Color.Lerp(attackTint, baseColor, t);
            yield return null;
        }

        RestoreImageTransform(img);
        activeShakeCoroutines.Remove(img);
    }
    
    private void TriggerHitVisual(Image target, Image slash, GameObject crit, float dmg, bool isCrit, bool attackerFromLeft) { 
        if (target != null) {
            CaptureImageBaseTransform(target);
            RectTransform actorPanel = ResolveActorPanelRect(target);
            CapturePanelBaseTransform(actorPanel);
            StopImageMotion(target);
            Coroutine coroutine = StartCoroutine(HitShakeCoroutine(target, actorPanel, GetBasePanelPosition(actorPanel), originalImageScales[target], originalImageColors[target], isCrit));
            activeShakeCoroutines[target] = coroutine;
            SafeUI(() => SpawnDamagePopup(target.rectTransform, dmg, isCrit));
        }

        if (slash != null)
        {
            CaptureImageBaseTransform(slash);
            StopImageMotion(slash);
            Coroutine coroutine = StartCoroutine(SlashSweepCoroutine(slash, originalImagePositions[slash], originalImageScales[slash], originalImageColors[slash], attackerFromLeft, isCrit));
            activeShakeCoroutines[slash] = coroutine;
        }

        if (isCrit && crit != null)
        {
            ShowTemporaryObject(crit, 0.42f);
        }
    }
    
    private IEnumerator HitShakeCoroutine(Image img, RectTransform actorPanel, Vector2 basePanelPosition, Vector3 baseScale, Color baseColor, bool isCrit)
    {
        if (img == null) yield break;

        RectTransform rect = img.rectTransform;
        RectTransform motionRect = actorPanel != null ? actorPanel : rect;
        Vector2 motionBasePosition = actorPanel != null ? basePanelPosition : rect.anchoredPosition;
        float duration = isCrit ? 0.28f : 0.18f;
        float elapsed = 0f;
        float shakeStrength = isCrit ? 18f : 9f;

        img.color = Color.Lerp(baseColor, Color.red, 0.45f);
        rect.localScale = baseScale * (isCrit ? 1.12f : 1.06f);

        while (elapsed < duration)
        {
            if (img == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            motionRect.anchoredPosition = motionBasePosition + UnityEngine.Random.insideUnitCircle * Mathf.Lerp(shakeStrength, 0f, t);
            rect.localScale = Vector3.Lerp(rect.localScale, baseScale, t);
            img.color = Color.Lerp(img.color, baseColor, t);
            yield return null;
        }

        RestoreImageTransform(img);
        activeShakeCoroutines.Remove(img);
    }

    private IEnumerator SlashSweepCoroutine(Image slash, Vector2 basePosition, Vector3 baseScale, Color baseColor, bool attackerFromLeft, bool isCrit)
    {
        if (slash == null) yield break;

        slash.gameObject.SetActive(true);

        RectTransform rect = slash.rectTransform;
        float direction = attackerFromLeft ? 1f : -1f;
        float startOffset = 62f * direction * -1f;
        float endOffset = 72f * direction;
        float duration = isCrit ? 0.18f : 0.12f;
        float elapsed = 0f;
        float rotation = attackerFromLeft ? -28f : 28f;
        Color slashTint = isCrit ? new Color(1f, 0.68f, 0.3f, 0f) : new Color(1f, 1f, 1f, 0f);

        rect.anchoredPosition = basePosition + new Vector2(startOffset, 0f);
        rect.localScale = baseScale * (isCrit ? 1.18f : 1.05f);
        rect.localRotation = Quaternion.Euler(0f, attackerFromLeft ? 0f : 180f, rotation);

        while (elapsed < duration)
        {
            if (slash == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rect.anchoredPosition = Vector2.Lerp(basePosition + new Vector2(startOffset, 0f), basePosition + new Vector2(endOffset, 0f), t);
            float alpha = Mathf.Sin(t * Mathf.PI);
            slashTint.a = alpha * (isCrit ? 1f : 0.9f);
            slash.color = slashTint;
            yield return null;
        }

        rect.localRotation = Quaternion.identity;
        RestoreImageTransform(slash);
        slash.gameObject.SetActive(false);
        activeShakeCoroutines.Remove(slash);
    }

    private void ShowTemporaryObject(GameObject targetObject, float duration)
    {
        if (targetObject == null) return;

        if (activeTemporaryObjectCoroutines.TryGetValue(targetObject, out Coroutine coroutine) && coroutine != null)
        {
            StopCoroutine(coroutine);
        }

        Coroutine newCoroutine = StartCoroutine(TemporaryObjectCoroutine(targetObject, duration));
        activeTemporaryObjectCoroutines[targetObject] = newCoroutine;
    }

    private IEnumerator TemporaryObjectCoroutine(GameObject targetObject, float duration)
    {
        if (targetObject == null) yield break;

        targetObject.SetActive(true);
        yield return new WaitForSeconds(duration);

        if (targetObject != null) targetObject.SetActive(false);
        activeTemporaryObjectCoroutines.Remove(targetObject);
    }

    private void CaptureImageBaseTransform(Image img)
    {
        if (img == null) return;

        if (!originalImagePositions.ContainsKey(img)) originalImagePositions[img] = img.rectTransform.anchoredPosition;
        if (!originalImageScales.ContainsKey(img)) originalImageScales[img] = img.rectTransform.localScale;
        if (!originalImageColors.ContainsKey(img)) originalImageColors[img] = img.color;
    }

    private void CapturePanelBaseTransform(RectTransform rect)
    {
        if (rect == null) return;

        if (!originalPanelPositions.ContainsKey(rect)) originalPanelPositions[rect] = rect.anchoredPosition;
    }

    private Vector2 GetBasePanelPosition(RectTransform rect)
    {
        if (rect != null && originalPanelPositions.TryGetValue(rect, out Vector2 basePosition)) return basePosition;
        return rect != null ? rect.anchoredPosition : Vector2.zero;
    }

    private RectTransform ResolveActorPanelRect(Image img)
    {
        if (img == null || combatPanelRefs == null) return null;

        GameObject panelObject = null;
        if (img == combatPanelRefs.playerImage)
        {
            panelObject = ResolvePlayerPanelObject();
        }
        else if (img == combatPanelRefs.enemyImage)
        {
            panelObject = ResolveEnemyPanelObject();
        }

        return panelObject != null ? panelObject.transform as RectTransform : null;
    }

    private GameObject ResolvePlayerPanelObject()
    {
        if (combatPanelRefs == null || combatPanelRefs.playerImage == null) return null;

        Transform candidate = combatPanelRefs.playerImage.transform.parent;
        if (IsValidInferredPlayerPanel(candidate)) return candidate.gameObject;

        return null;
    }

    private bool IsValidInferredPlayerPanel(Transform candidate)
    {
        if (candidate == null) return false;
        if (panelCombat != null && candidate == panelCombat.transform) return false;
        return true;
    }

    private void StopImageMotion(Image img)
    {
        if (img == null) return;

        if (activeShakeCoroutines.TryGetValue(img, out Coroutine coroutine) && coroutine != null)
        {
            StopCoroutine(coroutine);
        }

        activeShakeCoroutines.Remove(img);
        RestoreImageTransform(img);
    }

    private void RestoreImageTransform(Image img)
    {
        if (img == null) return;

        if (originalImagePositions.TryGetValue(img, out Vector2 basePosition)) img.rectTransform.anchoredPosition = basePosition;
        if (originalImageScales.TryGetValue(img, out Vector3 baseScale)) img.rectTransform.localScale = baseScale;
        if (originalImageColors.TryGetValue(img, out Color baseColor)) img.color = baseColor;
        RestoreActorPanelTransform(img);
    }

    private void RestoreActorPanelTransform(Image img)
    {
        RectTransform rect = ResolveActorPanelRect(img);
        if (rect != null && originalPanelPositions.TryGetValue(rect, out Vector2 basePosition))
        {
            rect.anchoredPosition = basePosition;
        }
    }

    private void ShowUpgrade() { 
        LogFlow("Show level up upgrade choices.");
        ClearPendingChoicePanel();
        upgrades.Clear();
        List<UpgradeOption> pool = new List<UpgradeOption>();

        UpgradeOption[] basePool = null;
        if (combat != null && combat.CurrentClass != null)
        {
            basePool = combat.CurrentClass.levelUpOptions;
        }

        if (basePool != null)
        {
            foreach (UpgradeOption option in basePool)
            {
                if (option != null && (combat == null || combat.CanOfferUpgrade(option))) pool.Add(option);
            }
        }

        UpgradeOption classPassiveUpgrade = combat != null ? combat.GetRareClassPassiveUpgrade() : null;
        if (classPassiveUpgrade != null) pool.Add(classPassiveUpgrade);

        if (pool.Count == 0) return;

        int choiceCount = Mathf.Min(3, pool.Count);
        for (int i = 0; i < choiceCount; i++)
        {
            float totalWeight = 0f;
            foreach (UpgradeOption option in pool)
            {
                totalWeight += Mathf.Max(0.0001f, option.weight);
            }

            float randomVal = UnityEngine.Random.Range(0f, totalWeight);
            float currentWeight = 0f;
            int selectedIndex = 0;
            for (int optionIndex = 0; optionIndex < pool.Count; optionIndex++)
            {
                currentWeight += Mathf.Max(0.0001f, pool[optionIndex].weight);
                if (randomVal <= currentWeight)
                {
                    selectedIndex = optionIndex;
                    break;
                }
            }

            upgrades.Add(pool[selectedIndex]);
            pool.RemoveAt(selectedIndex);
        }

        mainPanel?.ShowUpgradeChoices(upgrades); 
        RefreshContextBGM();
        SafeUI(() => { if (combat != null && combat.PlayerLevel % 5 == 0 && popupTitleText != null) popupTitleText.text = "LEVEL UP!\n+1 Skill Point!"; });
    }

    private void ShowReusableChoicePanel(string title, string body, IReadOnlyList<ChoicePanelOption> choices, Action<int> onPicked)
    {
        ClearPendingChoicePanel();
        if (choices != null)
        {
            for (int i = 0; i < Mathf.Min(3, choices.Count); i++)
            {
                if (choices[i] != null) pendingChoicePanelOptions.Add(choices[i]);
            }
        }

        if (pendingChoicePanelOptions.Count == 0) return;

        pendingChoicePanelPickHandler = onPicked;
        mainPanel?.ShowChoicePanel(title, body, pendingChoicePanelOptions);
        RefreshContextBGM();
    }

    private void ClearPendingChoicePanel()
    {
        pendingChoicePanelOptions.Clear();
        pendingChoicePanelPickHandler = null;
    }

    private void PickReusableChoice(int index)
    {
        if (index < 0 || index >= pendingChoicePanelOptions.Count) return;

        ChoicePanelOption picked = pendingChoicePanelOptions[index];
        LogFlow($"Pick reusable choice index={index}, choice={picked?.title}.");
        Action<int> handler = pendingChoicePanelPickHandler;
        ClearPendingChoicePanel();
        handler?.Invoke(index);
        mainPanel?.CompleteUpgradeChoice();
        RefreshContextBGM();
    }
    
    private void PickUpgrade(int i) { 
        if (pendingChoicePanelOptions.Count > 0)
        {
            PickReusableChoice(i);
            return;
        }

        if (mainPanel != null && mainPanel.CurrentState == GameState.LevelUpChoice) { 
            if (i < 0 || i >= upgrades.Count) return;
            string upgradeName = !string.IsNullOrWhiteSpace(upgrades[i].displayName)
                ? upgrades[i].displayName
                : $"{upgrades[i].statType} {GameTextFormatter.FormatWholeNonZero(upgrades[i].amount)}";
            LogFlow($"Pick upgrade index={i}, choice={upgradeName}.");
            PlayerStatSnapshot before = CapturePlayerStatSnapshot();
            combat?.ApplyUpgrade(upgrades[i]);
            ShowStatIncreasePopup(before, "BREAKTHROUGH!");
            mainPanel.CompleteUpgradeChoice(); 
            RefreshContextBGM();
            UpdateUI("Upgraded!"); 
        } 
    }

    private void TriggerMissPopup(bool targetIsEnemy)
    {
        SpawnCombatPopup(ResolvePopupTargetRect(targetIsEnemy), "MISS", new Color(0.78f, 0.82f, 0.9f, 1f), 56f, true, "MissPopup");
    }

    private void SpawnStatusEffectPopup(bool targetIsEnemy, StatusEffectType effect)
    {
        if (effect == StatusEffectType.None) return;
        SpawnCombatPopup(ResolvePopupTargetRect(targetIsEnemy), GetStatusEffectPopupLabel(effect), GetStatusEffectPopupColor(effect), 56f, true, "StatusPopup");
    }

    private void SpawnWeaponEffectPopup(bool targetIsEnemy, WeaponEffect effect)
    {
        if (effect == WeaponEffect.None) return;
        SpawnCombatPopup(ResolvePopupTargetRect(targetIsEnemy), GetWeaponEffectPopupLabel(effect), GetWeaponEffectPopupColor(effect), 56f, true, "WeaponEffectPopup");
    }

    private RectTransform ResolvePopupTargetRect(bool targetIsEnemy)
    {
        if (combatPanelRefs == null) return null;
        Image target = targetIsEnemy ? combatPanelRefs.enemyImage : combatPanelRefs.playerImage;
        return target != null ? target.rectTransform : null;
    }

    private void SpawnDamagePopup(RectTransform targetRect, float dmg, bool isCrit) {
        SpawnCombatPopup(targetRect, GameTextFormatter.FormatWholeNonZero(dmg), isCrit ? Color.red : Color.white, isCrit ? 86f : 64f, isCrit, "DamagePopup");
    }

    private void SpawnCombatPopup(RectTransform targetRect, string popupText, Color popupColor, float fontSize, bool emphasized, string objectName) {
        if (targetRect == null) return;
        if (string.IsNullOrWhiteSpace(popupText)) return;
        GameObject popupObj = new GameObject(string.IsNullOrWhiteSpace(objectName) ? "CombatPopup" : objectName);
        Transform popupParent = targetRect.parent != null ? targetRect.parent : targetRect;
        popupObj.transform.SetParent(popupParent, false);
        popupObj.transform.SetAsLastSibling();
        RectTransform rect = popupObj.AddComponent<RectTransform>();
        rect.position = targetRect.position;
        rect.anchoredPosition += new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(-20f, 20f));
        float width = Mathf.Max(emphasized ? 190f : 155f, popupText.Length * fontSize * 0.74f);
        float height = Mathf.Max(emphasized ? 96f : 78f, fontSize * 1.35f);
        rect.sizeDelta = new Vector2(width, height);
        TextMeshProUGUI tmp = popupObj.AddComponent<TextMeshProUGUI>();
        if (combatPanelRefs != null && combatPanelRefs.playerNameText != null) tmp.font = combatPanelRefs.playerNameText.font;
        tmp.text = popupText;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        tmp.color = popupColor;
        tmp.fontStyle = emphasized ? FontStyles.Bold : FontStyles.Normal;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.outlineWidth = 0.22f; tmp.outlineColor = IsDarkPopupColor(popupColor) ? Color.white : Color.black;
        Destroy(popupObj, 2.5f);
        StartCoroutine(AnimateDamagePopup(popupObj, rect, tmp, emphasized));
    }

    private bool IsDarkPopupColor(Color color)
    {
        return (color.r * 0.299f + color.g * 0.587f + color.b * 0.114f) < 0.25f;
    }

    private IEnumerator AnimateDamagePopup(GameObject obj, RectTransform rect, TextMeshProUGUI tmp, bool emphasized) {
        float timer = 1.5f;
        Vector2 moveDir = new Vector2(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(120f, 180f));
        Color startColor = tmp.color; Color outlineColor = tmp.outlineColor;
        Vector3 startScale = Vector3.one * 0.55f; Vector3 targetScale = emphasized ? Vector3.one * 1.55f : Vector3.one * 1.08f;
        if (rect != null) rect.localScale = startScale;
        
        while (timer > 0 && obj != null && rect != null && tmp != null) { 
            float dt = Time.unscaledDeltaTime;
            timer -= dt; 
            rect.anchoredPosition += moveDir * dt; 
            moveDir = Vector2.Lerp(moveDir, Vector2.zero, dt * 4f); 
            
            if (timer > 1.2f) { rect.localScale = Vector3.Lerp(rect.localScale, targetScale, dt * 20f); }
            else { rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one * (emphasized ? 1.25f : 1f), dt * 5f); }
            
            if (timer < 0.6f) { float alpha = Mathf.Clamp01(timer / 0.6f); startColor.a = alpha; outlineColor.a = alpha; tmp.color = startColor; tmp.outlineColor = outlineColor; } 
            yield return null; 
        } 
        if (obj != null) Destroy(obj); 
    }

    private string GetStatusEffectPopupLabel(StatusEffectType effect)
    {
        switch (effect)
        {
            case StatusEffectType.Burn: return "BURN";
            case StatusEffectType.Poison: return "POISON";
            case StatusEffectType.Bleed: return "BLEED";
            case StatusEffectType.Stun: return "STUN";
            case StatusEffectType.Blind: return "BLIND";
            case StatusEffectType.AttackBuff: return "ATK UP";
            case StatusEffectType.DefenseBuff: return "DEF UP";
            case StatusEffectType.SpeedBuff: return "SPD UP";
            case StatusEffectType.Regeneration: return "REGEN";
            case StatusEffectType.Invincible: return "INVINCIBLE";
            default: return effect.ToString().ToUpperInvariant();
        }
    }

    private Color GetStatusEffectPopupColor(StatusEffectType effect)
    {
        switch (effect)
        {
            case StatusEffectType.Burn: return new Color(1f, 0.25f, 0.05f, 1f);
            case StatusEffectType.Poison: return new Color(0.25f, 0.8f, 0.1f, 1f);
            case StatusEffectType.Bleed: return new Color(0.8f, 0.02f, 0.02f, 1f);
            case StatusEffectType.Stun: return new Color(1f, 0.82f, 0.1f, 1f);
            case StatusEffectType.Blind: return new Color(0.1f, 0.1f, 0.12f, 1f);
            case StatusEffectType.AttackBuff: return new Color(0.85f, 0.15f, 0.1f, 1f);
            case StatusEffectType.DefenseBuff: return new Color(0.25f, 0.45f, 1f, 1f);
            case StatusEffectType.SpeedBuff: return new Color(0.1f, 0.55f, 0.9f, 1f);
            case StatusEffectType.Regeneration: return new Color(0.1f, 0.75f, 0.25f, 1f);
            case StatusEffectType.Invincible: return new Color(1f, 0.92f, 0.35f, 1f);
            default: return new Color(0.35f, 0.35f, 0.35f, 1f);
        }
    }

    private string GetWeaponEffectPopupLabel(WeaponEffect effect)
    {
        switch (effect)
        {
            case WeaponEffect.Burn: return "BURN";
            case WeaponEffect.Poison: return "POISON";
            case WeaponEffect.Bleed: return "BLEED";
            case WeaponEffect.Stun: return "STUN";
            case WeaponEffect.Blind: return "BLIND";
            case WeaponEffect.HealOverTime: return "REGEN";
            case WeaponEffect.Execute: return "EXECUTE";
            case WeaponEffect.LowHpDamageBoost: return "LOW HP";
            default: return effect.ToString().ToUpperInvariant();
        }
    }

    private Color GetWeaponEffectPopupColor(WeaponEffect effect)
    {
        switch (effect)
        {
            case WeaponEffect.Burn: return new Color(1f, 0.25f, 0.05f, 1f);
            case WeaponEffect.Poison: return new Color(0.25f, 0.8f, 0.1f, 1f);
            case WeaponEffect.Bleed: return new Color(0.8f, 0.02f, 0.02f, 1f);
            case WeaponEffect.Stun: return new Color(1f, 0.82f, 0.1f, 1f);
            case WeaponEffect.Blind: return new Color(0.1f, 0.1f, 0.12f, 1f);
            case WeaponEffect.HealOverTime: return new Color(0.1f, 0.75f, 0.25f, 1f);
            case WeaponEffect.Execute: return new Color(0.8f, 0.1f, 0.1f, 1f);
            case WeaponEffect.LowHpDamageBoost: return new Color(0.8f, 0.1f, 0.1f, 1f);
            default: return new Color(0.35f, 0.35f, 0.35f, 1f);
        }
    }
}
