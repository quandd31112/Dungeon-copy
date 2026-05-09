using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Combat
{
    private enum EnemyEncounterKind
    {
        Normal,
        Boss,
        Echo
    }

    private sealed class BossCombatRuntime
    {
        public EnemyConfig sourceConfig;
        public string bossId = string.Empty;
        public EnemyEncounterKind encounterKind = EnemyEncounterKind.Normal;
        public string displayName = string.Empty;
        public float rewardGoldMultiplier = 1f;
        public float rewardExpMultiplier = 1f;
        public float rewardLootMultiplier = 1f;
        public float guardCooldownTimer = 0f;
        public int guardCharges = 0;
        public float passiveTimer = 0f;
        public float secondaryPassiveTimer = 0f;
        public float phaseTimer = 0f;
        public float webZoneTimer = 0f;
        public bool phaseTwoTriggered = false;
        public bool phaseThreeTriggered = false;
        public bool lowHpTriggered = false;
        public bool onHitBonusActive = false;
        public readonly float[] skillCooldowns = new float[3];

        public void Reset()
        {
            sourceConfig = null;
            bossId = string.Empty;
            encounterKind = EnemyEncounterKind.Normal;
            displayName = string.Empty;
            rewardGoldMultiplier = 1f;
            rewardExpMultiplier = 1f;
            rewardLootMultiplier = 1f;
            guardCooldownTimer = 0f;
            guardCharges = 0;
            passiveTimer = 0f;
            secondaryPassiveTimer = 0f;
            phaseTimer = 0f;
            webZoneTimer = 0f;
            phaseTwoTriggered = false;
            phaseThreeTriggered = false;
            lowHpTriggered = false;
            onHitBonusActive = false;
            Array.Clear(skillCooldowns, 0, skillCooldowns.Length);
        }
    }

    private static readonly HashSet<string> LegacyBossNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Ironback Boar",
        "Saber Tiger",
        "Broodmother Spider",
        "Leviathan",
        "Fire Dragon",
        "Night Chimera",
        "Void Hydra"
    };
    private const float BaseHealPerSecond = 1f;
    private const float ConsumableCooldownDuration = 8f;
    private const int LegacyUnlockKillCountFallback = 8;
    private const float QuickTimeTriggerChance = 0.03f;
    private const float QuickTimeTriggerChanceLevelOne = 0.5f;
    private const float QuickTimeGoodStunDuration = 3f;
    private const float QuickTimePerfectStunDuration = 5f;
    private const float ActiveSkillTriggerMultiplier = 0.45f;
    private const float RangerCounterChanceOnDodge = 0.15f;
    private const float RangerTreasureHunterGoldMultiplier = 1.2f;
    private const float RangerEvasiveShotCritChanceBonus = 0.35f;
    private const float RangerEvasiveShotCritDamageBonus = 0.35f;
    private const float TankerRegenPercentPerSecond = 0.01f;
    private const float TankerReflectChance = 0.08f;
    private const float TankerReflectDamagePercent = 0.10f;
    private const float TankerFortressHeartRegenPercentPerSecond = 0.004f;
    private const float TankerFortressHeartEffectResistanceBonus = 0.15f;
    private const float TankerLastStandHealthThreshold = 0.4f;
    private const float TankerLastStandArmorBonus = 3f;
    private const float TankerLastStandSpeedBonus = 0.8f;
    private const float WarriorStunChance = 0.06f;
    private const float WarriorStunDuration = 1.5f;
    private const float WarriorSpoilsGoldMultiplier = 1.2f;
    private const float WarriorSpoilsAttackBonus = 2f;
    private const float WarriorSpoilsDuration = 8f;
    private const float WarriorBreakerArmorPenBonus = 0.75f;
    private const float WarriorBreakerDamageVsArmoredMultiplier = 1.15f;
    private const float AssassinCritHealMissingHpPercent = 0.05f;
    private const float AssassinGoldBonusMultiplier = 1.25f;
    private const float AssassinShadowLootGoldMultiplier = 1.2f;
    private const float AssassinFatalPrecisionArmorPenBonus = 1f;
    private const float AssassinFatalPrecisionLowHpThreshold = 0.35f;
    private const float AssassinFatalPrecisionCritDamageMultiplier = 1.25f;
    private const float ClassPassiveUpgradeWeight = 0.5f;
    private const string RangerPassiveId = "RANGER_COUNTER_CRIT";
    private const string RangerTreasureHunterId = "RANGER_TREASURE_HUNTER";
    private const string RangerEvasiveShotId = "RANGER_EVASIVE_SHOT";
    private const string TankerPassiveId = "TANKER_REGEN_REFLECT";
    private const string TankerFortressHeartId = "TANKER_FORTRESS_HEART";
    private const string TankerLastStandId = "TANKER_LAST_STAND";
    private const string WarriorPassiveId = "WARRIOR_STUN_STRIKE";
    private const string WarriorSpoilsId = "WARRIOR_SPOILS_OF_WAR";
    private const string WarriorBreakerId = "WARRIOR_BREAKER";
    private const string AssassinPassiveId = "ASSASSIN_BLOOD_GOLD";
    private const string AssassinShadowLootId = "ASSASSIN_SHADOW_LOOT";
    private const string AssassinFatalPrecisionId = "ASSASSIN_FATAL_PRECISION";
    private const float EchoDefaultSpeedFloor = 0.8f;
    private const float GateCaptainGuardReduction = 0.35f;
    private const float GateCaptainGuardCooldown = 8f;
    private const float GateCaptainShieldRushStunDuration = 1.4f;
    private const float BearEnrageHealthThreshold = 0.4f;
    private const float BearEnrageAttackMultiplier = 1.25f;
    private const float BearEnrageSpeedMultiplier = 1.2f;
    private const float SpiderWebZoneDuration = 6f;
    private const float SpiderWebZoneSpeedPenalty = 1.4f;
    private const float SpiderQueenPoisonDuration = 6f;
    private const float TideVeilCleanseCooldown = 10f;
    private const float DragonBurnFieldTickInterval = 2.5f;
    private const float DragonBurnFieldDamagePercent = 0.015f;
    private const float GraveMatronHealPercent = 0.04f;
    private const float DarkKingPhaseOneThreshold = 0.66f;
    private const float DarkKingPhaseTwoThreshold = 0.33f;
    private const float DarkKingPhaseHealPercent = 0.06f;
    private const float DarkKingPhaseSpeedBonus = 0.45f;
    private const float DarkKnightBarrierCooldown = 9f;
    private const float DarkKnightBarrierReduction = 0.25f;
    private const float DarkKnightLowHpThreshold = 0.5f;
    private const float DarkKnightLowHpSpeedBonus = 0.28f;
    public const float ItemDropChanceMultiplier = 0.45f;
    private readonly GameAreaDefinition[] areaDefinitions;
    private readonly Func<bool> isCombatPaused;
    private readonly Action<string> updateUi;
    private readonly Action<string> logPlayerAction; 
    private readonly Action<string> logEnemyAction;
    private readonly Action showUpgradeChoices;
    private readonly Action<int> grantSkillTreePoints;
    private readonly Func<float> getEquippedHpBonus, getEquippedAttackBonus, getEquippedArmorBonus, getEquippedArmorPenetrationBonus, getEquippedSpeedBonus, getEquippedEffectResistanceBonus;
    private readonly Func<float> getEquippedSoulHpBonus, getEquippedSoulAttackBonus, getEquippedSoulArmorBonus, getEquippedSoulArmorPenetrationBonus, getEquippedSoulSpeedBonus, getEquippedSoulEffectResistanceBonus;
    private readonly Func<EquipmentItem> getEquippedWeapon;
    private readonly Func<WeaponEffect> getEquippedSoulWeaponEffect;
    private readonly Func<float> getEquippedSoulEffectChance;
    private readonly Func<float> getEquippedSoulEffectMagnitude;
    private readonly Action<int> setAreaButtonStates;
    private readonly Action updateHudBars;
    private readonly Action<float, bool> triggerPlayerHit;
    private readonly Action<float, bool> triggerEnemyHit;
    private readonly Action triggerPlayerAttackAnim;
    private readonly Action triggerEnemyAttackAnim;
    private readonly Action<Action<QuickTimeResult>> requestQuickTimeEvent;
    private readonly Action onEnemyDeath; 
    private readonly Action onPlayerDeath;
    private readonly Action onMiss;
    private readonly Action<bool> triggerMissPopup;
    private readonly Action<StatusEffectType, bool> triggerStatusEffectPopup;
    private readonly Action<WeaponEffect, bool> triggerWeaponEffectPopup;
    private readonly Action<EnemyConfig> onFirstBossCleared;
    private readonly Action<EquipmentItem> onLootDrop;
    private readonly Func<EnemyConfig> getEquippedSoulConfig;
    private readonly Func<SkillCinematicRequest, IEnumerator> playSkillCinematic;

    private float skMaxHp, skAtk, skArm, skArmorPen, skSpd;
    private float skCrit, skCritDmg, skDouble, skDodge, skAcc, skEffectResist;
    private readonly List<ActiveEffect> playerStatusEffects = new List<ActiveEffect>();
    private readonly List<ActiveWeaponEffect> enemyWeaponEffects = new List<ActiveWeaponEffect>();
    private readonly HashSet<string> unlockedGachaSkillIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> equippedGachaSkillIds = new List<string>();
    private readonly Dictionary<string, float> playerSkillCooldowns = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, float> enemySkillCooldowns = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
    private bool firstGachaRollUsed;
    private bool secondGachaRollUsed;

    public CharacterClassConfig CurrentClass { get; private set; }

    public Combat(
        GameAreaDefinition[] areaDefinitions, Func<bool> isCombatPaused, 
        Action<string> updateUi, Action<string> logPlayerAction, Action<string> logEnemyAction, 
        Action showUpgradeChoices,
        Action<int> grantSkillTreePoints, Func<float> getEquippedHpBonus, Func<float> getEquippedAttackBonus,
        Func<float> getEquippedArmorBonus, Func<float> getEquippedArmorPenetrationBonus, Func<float> getEquippedSpeedBonus, Func<float> getEquippedEffectResistanceBonus,
        Func<float> getEquippedSoulHpBonus, Func<float> getEquippedSoulAttackBonus, Func<float> getEquippedSoulArmorBonus, Func<float> getEquippedSoulArmorPenetrationBonus, Func<float> getEquippedSoulSpeedBonus, Func<float> getEquippedSoulEffectResistanceBonus,
        Func<EquipmentItem> getEquippedWeapon, Func<WeaponEffect> getEquippedSoulWeaponEffect, Func<float> getEquippedSoulEffectChance, Func<float> getEquippedSoulEffectMagnitude, Action<int> setAreaButtonStates, Action updateHudBars,
        Action<float, bool> triggerPlayerHit, Action<float, bool> triggerEnemyHit, 
        Action triggerPlayerAttackAnim, Action triggerEnemyAttackAnim, Action<Action<QuickTimeResult>> requestQuickTimeEvent,
        Action onEnemyDeath, Action onPlayerDeath, Action onMiss, Action<bool> triggerMissPopup,
        Action<StatusEffectType, bool> triggerStatusEffectPopup, Action<WeaponEffect, bool> triggerWeaponEffectPopup,
        Action<EnemyConfig> onFirstBossCleared, Action<EquipmentItem> onLootDrop,
        Func<EnemyConfig> getEquippedSoulConfig, Func<SkillCinematicRequest, IEnumerator> playSkillCinematic)
    {
        this.areaDefinitions = areaDefinitions; this.isCombatPaused = isCombatPaused; 
        this.updateUi = updateUi; this.logPlayerAction = logPlayerAction; this.logEnemyAction = logEnemyAction;
        this.showUpgradeChoices = showUpgradeChoices;
        this.grantSkillTreePoints = grantSkillTreePoints; this.getEquippedHpBonus = getEquippedHpBonus; this.getEquippedAttackBonus = getEquippedAttackBonus;
        this.getEquippedArmorBonus = getEquippedArmorBonus; this.getEquippedArmorPenetrationBonus = getEquippedArmorPenetrationBonus; this.getEquippedSpeedBonus = getEquippedSpeedBonus; this.getEquippedEffectResistanceBonus = getEquippedEffectResistanceBonus;
        this.getEquippedSoulHpBonus = getEquippedSoulHpBonus; this.getEquippedSoulAttackBonus = getEquippedSoulAttackBonus; this.getEquippedSoulArmorBonus = getEquippedSoulArmorBonus; this.getEquippedSoulArmorPenetrationBonus = getEquippedSoulArmorPenetrationBonus; this.getEquippedSoulSpeedBonus = getEquippedSoulSpeedBonus; this.getEquippedSoulEffectResistanceBonus = getEquippedSoulEffectResistanceBonus;
        this.getEquippedWeapon = getEquippedWeapon; this.getEquippedSoulWeaponEffect = getEquippedSoulWeaponEffect; this.getEquippedSoulEffectChance = getEquippedSoulEffectChance; this.getEquippedSoulEffectMagnitude = getEquippedSoulEffectMagnitude; this.setAreaButtonStates = setAreaButtonStates; this.updateHudBars = updateHudBars;
        this.triggerPlayerHit = triggerPlayerHit; this.triggerEnemyHit = triggerEnemyHit; 
        this.triggerPlayerAttackAnim = triggerPlayerAttackAnim; 
        this.triggerEnemyAttackAnim = triggerEnemyAttackAnim;
        this.requestQuickTimeEvent = requestQuickTimeEvent;
        this.onEnemyDeath = onEnemyDeath; this.onPlayerDeath = onPlayerDeath; 
        this.onMiss = onMiss; this.onLootDrop = onLootDrop;
        this.triggerMissPopup = triggerMissPopup;
        this.triggerStatusEffectPopup = triggerStatusEffectPopup;
        this.triggerWeaponEffectPopup = triggerWeaponEffectPopup;
        this.onFirstBossCleared = onFirstBossCleared;
        this.getEquippedSoulConfig = getEquippedSoulConfig;
        this.playSkillCinematic = playSkillCinematic;
    }

    public float PlayerHP { get; private set; }
    public int PlayerLevel { get; private set; }
    public int PlayerExp { get; private set; }
    public int PlayerExpToNext { get; private set; }
    public int Coins { get; private set; }
    public float EnemyHP { get; private set; }
    public float EnemyMaxHP { get; private set; }
    public int EnemyLevel { get; private set; }
    public float EnemyATK { get; private set; }
    public float EnemyArmor { get; private set; }
    public float EnemySpeed { get; private set; }
    public float CurrentEnemyEffectiveSpeed => GetEffectiveEnemySpeed();
    public float CurrentEnemyArmorPenetration => enemyArmorPen;
    public float CurrentEnemyEffectResistance => enemyEffectResist;
    
    public EnemyConfig CurrentEnemyConfig { get; private set; }
    public float PlayerCadenceNormalized { get; private set; } = 0f;
    public float EnemyCadenceNormalized { get; private set; } = 0f;
    public float EnemySpawnTimer { get; private set; } = 0f;

    public int CurrentAreaIndex { get; private set; } = 0;
    public HashSet<string> KilledUniqueEnemies { get; private set; } = new HashSet<string>();

    public StatusEffectType PlayerDebuff => GetPrimaryPlayerStatusType();
    public float PlayerDebuffTimer => GetPrimaryPlayerStatusTimer();
    public IReadOnlyList<ActiveEffect> PlayerStatusEffects => playerStatusEffects;

    public WeaponEffect EnemyDebuff => GetPrimaryEnemyWeaponEffectType();
    public float EnemyDebuffTimer => GetPrimaryEnemyWeaponEffectTimer();
    public IReadOnlyList<ActiveWeaponEffect> EnemyWeaponEffects => enemyWeaponEffects;
    private float enemyDebuffMagnitude => GetPrimaryEnemyWeaponEffectMagnitude();

    public ConsumableEffect ActivePlayerBuff { get; private set; } = ConsumableEffect.None;
    public float BuffTimer { get; private set; }
    public float ConsumableCooldownTimer { get; private set; } = 0f;

    private float activeBuffAtk, activeBuffSpd, activeBuffMaxHp;
    private float playerMaxHP, playerATK, playerArmor, playerArmorPen, playerSpeed;
    private float playerCrit, playerCritDmg, playerDouble, playerDodge, playerAcc;
    private float playerEffectResist;
    private float enemyCrit, enemyCritDmg, enemyDouble, enemyDodge, enemyAcc, enemyArmorPen, enemyEffectResist;
    
    private int enemyExpReward;
    private int enemyMinGoldReward;
    private int enemyMaxGoldReward;
    private readonly HashSet<string> unlockedClassPassives = new HashSet<string>();
    private readonly Dictionary<string, int> enemyKillCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> unlockedSoulIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> clearedBossIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<int> knownUnlockedAreasThisRun = new HashSet<int>();
    private readonly HashSet<string> recordedRunUnlocks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private bool rangerEvasiveShotReady = false;
    private float warriorSpoilsBuffTimer = 0f;
    private RunSummaryData currentRunSummary = new RunSummaryData();
    private string lastPlayerDeathCause = "Fell in battle";
    private readonly BossCombatRuntime bossRuntime = new BossCombatRuntime();

    public void SetupFromClass(CharacterClassConfig config, int startingGold = 0)
    {
        if (config == null)
        {
            Debug.LogError("[Combat] SetupFromClass failed: class config is null.");
            return;
        }

        CurrentClass = config; 
        PlayerLevel = 1; PlayerExp = 0; PlayerExpToNext = GetExpToNextForLevel(PlayerLevel); Coins = Mathf.Max(0, startingGold);
        playerMaxHP = config.initialMaxHP; PlayerHP = playerMaxHP;
        playerATK = config.initialAttack; playerArmor = config.initialArmor; playerArmorPen = config.initialArmorPenetration; playerSpeed = config.initialSpeed;
        playerCrit = config.initialCritChance; playerCritDmg = config.initialCritDamage; playerDouble = config.initialDoubleAttackRate;
        playerDodge = config.initialDodgeRate; playerAcc = config.initialAccuracy; playerEffectResist = config.initialEffectResistance;
        
        KilledUniqueEnemies.Clear();
        enemyKillCounts.Clear();
        unlockedSoulIds.Clear();
        clearedBossIds.Clear();
        unlockedClassPassives.Clear();
        ClearPlayerStatuses();
        ClearEnemyWeaponEffects();
        ResetActiveSkillState();
        rangerEvasiveShotReady = false;
        warriorSpoilsBuffTimer = 0f;
        bossRuntime.Reset();
        ResetRunSummaryTracking();
        Debug.Log($"[Combat] Setup class {config.className}: HP={playerMaxHP}, ATK={playerATK}, DEF={playerArmor}, PEN={playerArmorPen}, SPD={playerSpeed}, CRT={playerCrit}, CDMG={playerCritDmg}, DOUBLE={playerDouble}, DODGE={playerDodge}, ACC={playerAcc}, RES={playerEffectResist}.");
        ResetSkillUpgrades(); TravelToArea(0, $"Started as {config.className}"); 
    }

    public void LoadFromSave(SaveManager.SaveData data, CharacterClassConfig config)
    {
        SetupFromClass(config);
        if (data == null) return;

        if (data.hasSavedBaseStats)
        {
            bool useClassArmorPenFallback = Mathf.Approximately(data.baseArmorPenetration, 0f) && config != null && config.initialArmorPenetration > 0f;
            bool useClassEffectResistFallback = Mathf.Approximately(data.baseEffectResistance, 0f) && config != null && config.initialEffectResistance > 0f;
            playerMaxHP = data.baseMaxHP;
            playerATK = data.baseAttack;
            playerArmor = data.baseArmor;
            playerArmorPen = useClassArmorPenFallback ? config.initialArmorPenetration : data.baseArmorPenetration;
            playerSpeed = data.baseSpeed;
            playerCrit = data.baseCritChance;
            playerCritDmg = data.baseCritDamage;
            playerDouble = data.baseDoubleAttackRate;
            playerDodge = data.baseDodgeRate;
            playerAcc = data.baseAccuracy;
            playerEffectResist = useClassEffectResistFallback ? config.initialEffectResistance : data.baseEffectResistance;
            Debug.Log($"[Combat] Loaded saved base stats: HP={playerMaxHP}, ATK={playerATK}, DEF={playerArmor}, PEN={playerArmorPen}, SPD={playerSpeed}, CRT={playerCrit}, CDMG={playerCritDmg}, DOUBLE={playerDouble}, DODGE={playerDodge}, ACC={playerAcc}, RES={playerEffectResist}.");
        }
        else
        {
            Debug.LogWarning("[Combat] Save has no base stat block. Using class base stats; older saves cannot restore previous random level-up stats.");
        }

        PlayerLevel = data.level; PlayerExp = data.exp; Coins = data.gold; PlayerHP = data.currentHp;
        PlayerExpToNext = GetExpToNextForLevel(PlayerLevel);
        KilledUniqueEnemies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (data.killedUniqueEnemies != null)
        {
            for (int i = 0; i < data.killedUniqueEnemies.Count; i++)
            {
                AddMigratedKilledEnemyName(data.killedUniqueEnemies[i]);
            }
        }

        enemyKillCounts.Clear();
        if (data.enemyKillCounts != null && data.enemyKillCounts.Count > 0)
        {
            foreach (SaveManager.SavedEnemyKillCount entry in data.enemyKillCounts)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.enemyName)) continue;
                AddMigratedEnemyKillCount(entry.enemyName, Mathf.Max(0, entry.killCount));
            }
        }
        else if (data.killedUniqueEnemies != null)
        {
            for (int i = 0; i < data.killedUniqueEnemies.Count; i++)
            {
                string enemyName = data.killedUniqueEnemies[i];
                if (string.IsNullOrWhiteSpace(enemyName)) continue;
                AddMigratedEnemyKillCount(enemyName, LegacyUnlockKillCountFallback);
            }
        }
        unlockedSoulIds.Clear();
        if (data.unlockedSoulIds != null)
        {
            foreach (SavedUnlockedSoulData entry in data.unlockedSoulIds)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.soulId)) continue;
                AddMigratedSoulId(entry.soulId);
            }
        }
        unlockedClassPassives.Clear();
        clearedBossIds.Clear();
        if (data.clearedBossIds != null)
        {
            foreach (string bossId in data.clearedBossIds)
            {
                if (!string.IsNullOrWhiteSpace(bossId)) clearedBossIds.Add(bossId.Trim());
            }
        }
        if (data.unlockedClassPassives != null)
        {
            foreach (string passiveId in data.unlockedClassPassives)
            {
                if (!string.IsNullOrWhiteSpace(passiveId)) unlockedClassPassives.Add(passiveId);
            }
        }
        LoadSkillLoadout(data.activeSkillLoadout);
        rangerEvasiveShotReady = false;
        warriorSpoilsBuffTimer = 0f;
        bossRuntime.Reset();
        ResetRunSummaryTracking();

        if (data.saveVersion < 5)
        {
            MigrateLegacyGuaranteedSoulUnlocks();
        }

        if (data.equippedSoul != null && !string.IsNullOrWhiteSpace(data.equippedSoul.soulId))
        {
            AddMigratedSoulId(data.equippedSoul.soulId);
        }
    }

    private void AddMigratedKilledEnemyName(string enemyName)
    {
        foreach (string modernName in EnemySoulUtility.GetModernEnemyNames(enemyName))
        {
            if (!string.IsNullOrWhiteSpace(modernName)) KilledUniqueEnemies.Add(modernName.Trim());
        }
    }

    private void AddMigratedEnemyKillCount(string enemyName, int killCount)
    {
        foreach (string modernName in EnemySoulUtility.GetModernEnemyNames(enemyName))
        {
            if (string.IsNullOrWhiteSpace(modernName)) continue;

            string key = modernName.Trim();
            if (enemyKillCounts.TryGetValue(key, out int existingCount))
            {
                enemyKillCounts[key] = Mathf.Max(existingCount, killCount);
            }
            else
            {
                enemyKillCounts[key] = killCount;
            }
        }
    }

    private void AddMigratedSoulId(string soulId)
    {
        foreach (string modernSoulId in EnemySoulUtility.GetModernSoulIds(soulId))
        {
            if (!string.IsNullOrWhiteSpace(modernSoulId)) unlockedSoulIds.Add(modernSoulId.Trim());
        }
    }

    private string GetNormalizedClassName()
    {
        if (CurrentClass == null || string.IsNullOrWhiteSpace(CurrentClass.className)) return string.Empty;
        string normalized = CurrentClass.className.Trim().ToUpperInvariant();
        return normalized == "ASSASIN" ? "ASSASSIN" : normalized;
    }

    private bool IsCurrentClass(string className)
    {
        if (string.IsNullOrWhiteSpace(className)) return false;
        return string.Equals(GetNormalizedClassName(), className.Trim().ToUpperInvariant(), StringComparison.Ordinal);
    }

    private bool HasUnlockedPassive(string passiveId)
    {
        return !string.IsNullOrWhiteSpace(passiveId) && unlockedClassPassives.Contains(passiveId);
    }

    public bool CanOfferUpgrade(UpgradeOption option)
    {
        if (option == null) return false;
        return string.IsNullOrWhiteSpace(option.specialId) || !HasUnlockedPassive(option.specialId);
    }

    private bool IsPlayerInLastStandRange()
    {
        float maxHp = GetEffectivePlayerMaxHP();
        return maxHp > 0f && PlayerHP > 0f && PlayerHP <= maxHp * TankerLastStandHealthThreshold;
    }

    private void ApplyClassPassivesOverTime(float deltaTime)
    {
        if (deltaTime <= 0f || PlayerHP <= 0f) return;

        if (IsCurrentClass("TANKER") && HasUnlockedPassive(TankerPassiveId))
        {
            float maxHp = GetEffectivePlayerMaxHP();
            float previousHp = PlayerHP;
            PlayerHP = Mathf.Min(maxHp, PlayerHP + maxHp * TankerRegenPercentPerSecond * deltaTime);
            if (!Mathf.Approximately(previousHp, PlayerHP)) updateHudBars();
        }

        if (IsCurrentClass("TANKER") && HasUnlockedPassive(TankerFortressHeartId))
        {
            float maxHp = GetEffectivePlayerMaxHP();
            float previousHp = PlayerHP;
            PlayerHP = Mathf.Min(maxHp, PlayerHP + maxHp * TankerFortressHeartRegenPercentPerSecond * deltaTime);
            if (!Mathf.Approximately(previousHp, PlayerHP)) updateHudBars();
        }

        if (warriorSpoilsBuffTimer > 0f)
        {
            warriorSpoilsBuffTimer = Mathf.Max(0f, warriorSpoilsBuffTimer - deltaTime);
        }
    }

    private int HandleEnemyDefeatRewards()
    {
        if (CurrentEnemyConfig == null) return 0;

        List<string> rewardFeedback = new List<string>();
        string defeatedEnemyName = GetCurrentEnemyDisplayName();
        EnemyConfig firstClearedBossConfig = null;
        rewardFeedback.Add($"<color=#7A4A00>{defeatedEnemyName}</color> defeated");

        string enemyName = CurrentEnemyConfig.enemyName;
        if (!string.IsNullOrWhiteSpace(enemyName))
        {
            string normalizedName = enemyName.Trim();
            KilledUniqueEnemies.Add(normalizedName);
            enemyKillCounts.TryGetValue(normalizedName, out int currentKills);
            int newKillCount = currentKills + 1;
            enemyKillCounts[normalizedName] = newKillCount;
            string soulFeedback = TryUnlockSoulReward(CurrentEnemyConfig, newKillCount);
            if (!string.IsNullOrWhiteSpace(soulFeedback)) rewardFeedback.Add(soulFeedback);
        }
        currentRunSummary.enemiesKilled++;
        if (IsCurrentBossEncounter())
        {
            currentRunSummary.bossesDefeated++;
            AddUniqueString(currentRunSummary.bossNames, GetCurrentEnemyDisplayName());
            rewardFeedback.AddRange(ApplyFirstClearBossRewards(CurrentEnemyConfig, out bool firstClearApplied));
            if (firstClearApplied) firstClearedBossConfig = CurrentEnemyConfig;
        }
        rewardFeedback.AddRange(RecordNewlyUnlockedAreas());
        if (IsCurrentClass("WARRIOR") && HasUnlockedPassive(WarriorSpoilsId))
        {
            warriorSpoilsBuffTimer = Mathf.Max(warriorSpoilsBuffTimer, WarriorSpoilsDuration);
            logPlayerAction("Spoils of War empowered your blade.");
        }
        onEnemyDeath?.Invoke();
        rewardFeedback.AddRange(ProcessEnemyLootDrop());
        int expReward = CalcExp();
        rewardFeedback.Add($"<color=#143A5A>+{expReward} EXP</color>");
        int levelsGained = GainExp(expReward);
        if (levelsGained > 0)
        {
            rewardFeedback.Add(levelsGained == 1 ? "<color=#7A4A00>LEVEL UP!</color>" : $"<color=#7A4A00>LEVEL UP x{levelsGained}!</color>");
        }
        updateUi(BuildRewardFeedback(rewardFeedback));
        ClearEnemyTransientState();
        CurrentEnemyConfig = null;
        updateHudBars();
        if (firstClearedBossConfig != null) onFirstBossCleared?.Invoke(firstClearedBossConfig);
        return levelsGained;
    }

    private void TryTriggerRangerCounter()
    {
        if (!IsCurrentClass("RANGER") || !HasUnlockedPassive(RangerPassiveId) || CurrentEnemyConfig == null || UnityEngine.Random.value > RangerCounterChanceOnDodge) return;

        float critDamage = NormalizeDamage(Mathf.Max(0.1f, GetEffectivePlayerAttack() - EnemyArmor) * GetPlayerCritDamage());
        EnemyHP = ApplyWholeDamage(EnemyHP, critDamage);
        triggerEnemyHit?.Invoke(critDamage, true);
        logPlayerAction($"RANGER countered for {GameTextFormatter.FormatWholeNonZero(critDamage)} <color=#7A0000>(CRIT!)</color>");
        updateHudBars();
    }

    private void TryPrepareRangerEvasiveShot()
    {
        if (!IsCurrentClass("RANGER") || !HasUnlockedPassive(RangerEvasiveShotId) || rangerEvasiveShotReady) return;

        rangerEvasiveShotReady = true;
        logPlayerAction("Evasive Shot primed!");
    }

    private void TryTriggerTankerReflect(float damageTaken)
    {
        if (!IsCurrentClass("TANKER") || !HasUnlockedPassive(TankerPassiveId) || CurrentEnemyConfig == null || damageTaken <= 0f || UnityEngine.Random.value > TankerReflectChance) return;

        float reflectedDamage = NormalizeDamage(damageTaken * TankerReflectDamagePercent);
        EnemyHP = ApplyWholeDamage(EnemyHP, reflectedDamage);
        triggerEnemyHit?.Invoke(reflectedDamage, false);
        logPlayerAction($"TANKER reflected {GameTextFormatter.FormatWholeNonZero(reflectedDamage)} damage.");
        updateHudBars();
    }

    private void TryTriggerWarriorStun()
    {
        if (!IsCurrentClass("WARRIOR") || !HasUnlockedPassive(WarriorPassiveId) || CurrentEnemyConfig == null || UnityEngine.Random.value > GetStatusApplyChance(WarriorStunChance, enemyEffectResist)) return;

        AddOrRefreshEnemyWeaponEffect(WeaponEffect.Stun, WarriorStunDuration, 0f);
        logPlayerAction("WARRIOR stunned the enemy!");
    }

    private void TryTriggerAssassinCritHeal()
    {
        if (!IsCurrentClass("ASSASSIN") || !HasUnlockedPassive(AssassinPassiveId)) return;

        float maxHp = GetEffectivePlayerMaxHP();
        float missingHp = Mathf.Max(0f, maxHp - PlayerHP);
        if (missingHp <= 0f) return;

        float healAmount = missingHp * AssassinCritHealMissingHpPercent;
        PlayerHP = Mathf.Min(maxHp, PlayerHP + healAmount);
        logPlayerAction($"ASSASSIN recovered {GameTextFormatter.FormatWholeNonZero(healAmount)} HP from a critical strike.");
        updateHudBars();
    }

    private float ModifyPlayerHitDamage(float damage, bool isCritical)
    {
        float modifiedDamage = damage;

        ActiveWeaponEffect lowHpBoost = GetEnemyWeaponEffect(WeaponEffect.LowHpDamageBoost);
        if (lowHpBoost != null && PlayerHP < GetEffectivePlayerMaxHP() * 0.3f)
        {
            modifiedDamage *= lowHpBoost.magnitude > 0f ? lowHpBoost.magnitude : 1.5f;
        }

        if (bossRuntime.sourceConfig != null && bossRuntime.sourceConfig.bossArchetype == BossArchetype.GateCaptain && bossRuntime.guardCharges > 0)
        {
            modifiedDamage *= 1f - GateCaptainGuardReduction;
            bossRuntime.guardCharges = 0;
            bossRuntime.guardCooldownTimer = GateCaptainGuardCooldown * (IsCurrentEchoEncounter() ? 1.2f : 1f);
            logEnemyAction($"{GetCurrentEnemyDisplayName()} blocks part of the blow.");
        }

        if (bossRuntime.sourceConfig != null && bossRuntime.sourceConfig.bossArchetype == BossArchetype.DarkKnight && bossRuntime.guardCharges > 0)
        {
            modifiedDamage *= 1f - DarkKnightBarrierReduction;
            bossRuntime.guardCharges = 0;
            bossRuntime.guardCooldownTimer = DarkKnightBarrierCooldown * (IsCurrentEchoEncounter() ? 1.15f : 1f);
            logEnemyAction($"{GetCurrentEnemyDisplayName()} absorbs the strike with a shadow barrier.");
        }

        if (IsCurrentClass("WARRIOR") && HasUnlockedPassive(WarriorBreakerId) && EnemyArmor > 0.5f)
        {
            modifiedDamage *= WarriorBreakerDamageVsArmoredMultiplier;
        }

        if (IsCurrentClass("ASSASSIN") && HasUnlockedPassive(AssassinFatalPrecisionId) && isCritical && EnemyMaxHP > 0f && EnemyHP <= EnemyMaxHP * AssassinFatalPrecisionLowHpThreshold)
        {
            modifiedDamage *= AssassinFatalPrecisionCritDamageMultiplier;
        }

        return modifiedDamage;
    }

    private float ModifyEnemyHitDamage(float damage, bool isCritical)
    {
        if (HasPlayerStatus(StatusEffectType.Bleed)) damage *= 1.25f;
        return damage;
    }

    private static float NormalizeDamage(float damage)
    {
        if (damage <= 0f) return 0f;
        return Mathf.Max(1f, Mathf.RoundToInt(damage));
    }

    private static float ApplyWholeDamage(float currentHp, float damage)
    {
        return Mathf.Max(0f, Mathf.RoundToInt(Mathf.Max(0f, currentHp)) - NormalizeDamage(damage));
    }

    private float GetSpecialGoldRewardMultiplier()
    {
        float multiplier = 1f;

        if (IsCurrentClass("RANGER") && HasUnlockedPassive(RangerTreasureHunterId)) multiplier *= RangerTreasureHunterGoldMultiplier;
        if (IsCurrentClass("WARRIOR") && HasUnlockedPassive(WarriorSpoilsId)) multiplier *= WarriorSpoilsGoldMultiplier;
        if (IsCurrentClass("ASSASSIN") && HasUnlockedPassive(AssassinPassiveId)) multiplier *= AssassinGoldBonusMultiplier;
        if (IsCurrentClass("ASSASSIN") && HasUnlockedPassive(AssassinShadowLootId)) multiplier *= AssassinShadowLootGoldMultiplier;

        return multiplier;
    }

    private bool ShouldTriggerQuickTime()
    {
        return requestQuickTimeEvent != null &&
               CurrentEnemyConfig != null &&
               EnemyHP > 0f &&
               !HasEnemyWeaponEffect(WeaponEffect.Stun) &&
               UnityEngine.Random.value <= GetQuickTimeTriggerChance();
    }

    private float GetQuickTimeTriggerChance()
    {
        return PlayerLevel <= 1 ? QuickTimeTriggerChanceLevelOne : QuickTimeTriggerChance;
    }

    private void ApplyQuickTimeResult(QuickTimeResult result)
    {
        switch (result)
        {
            case QuickTimeResult.Perfect:
                AddOrRefreshEnemyWeaponEffect(WeaponEffect.Stun, QuickTimePerfectStunDuration, 0f);
                logPlayerAction("PERFECT!");
                updateUi("Enemy stunned for 5s");
                updateHudBars();
                break;
            case QuickTimeResult.Good:
                AddOrRefreshEnemyWeaponEffect(WeaponEffect.Stun, QuickTimeGoodStunDuration, 0f);
                logPlayerAction("GOOD TIMING!");
                updateUi("Enemy stunned for 3s");
                updateHudBars();
                break;
            case QuickTimeResult.Miss:
                logPlayerAction("Missed");
                break;
        }
    }

    private float ApplySoftCapChance(float rawChance, float linearCap, float midCap, float hardCap)
    {
        float raw = Mathf.Max(0f, rawChance);
        if (raw <= linearCap) return Mathf.Clamp(raw, 0f, hardCap);

        float value = linearCap;
        float remaining = raw - linearCap;
        float midRange = Mathf.Max(0f, midCap - linearCap);
        float midContribution = Mathf.Min(remaining, midRange);
        value += midContribution * 0.5f;
        remaining -= midContribution;

        if (remaining > 0f)
        {
            value += remaining * 0.2f;
        }

        return Mathf.Clamp(value, 0f, hardCap);
    }

    // Overflow is converted into secondary power so late-game chance scaling still feels rewarding.
    private float GetChanceOverflow(float rawChance, float effectiveChance) => Mathf.Max(0f, rawChance - effectiveChance);
    private float GetEffectiveEnemyCritChance()
    {
        float critChance = enemyCrit;

        if (bossRuntime.sourceConfig != null)
        {
            switch (bossRuntime.sourceConfig.bossArchetype)
            {
                case BossArchetype.SpiderQueen:
                    if (HasAnyPlayerStatus()) critChance += 0.15f;
                    break;
                case BossArchetype.DarkKing:
                    if (bossRuntime.phaseTwoTriggered) critChance += 0.05f;
                    if (bossRuntime.phaseThreeTriggered) critChance += 0.08f;
                    break;
            }
        }

        return ApplySoftCapChance(critChance, 0.2f, 0.4f, 0.65f);
    }

    private float GetEffectiveEnemyCritDamage()
    {
        float critDamage = enemyCritDmg;
        if (bossRuntime.sourceConfig != null && bossRuntime.sourceConfig.bossArchetype == BossArchetype.DarkKing && bossRuntime.phaseThreeTriggered)
        {
            critDamage += 0.35f;
        }

        return critDamage + GetChanceOverflow(enemyCrit, GetEffectiveEnemyCritChance()) * 1.25f;
    }
    private float GetEffectiveEnemyDoubleChance() => ApplySoftCapChance(enemyDouble, 0.12f, 0.25f, 0.45f);
    private float GetEffectiveEnemyComboBonus() => GetChanceOverflow(enemyDouble, GetEffectiveEnemyDoubleChance());
    private float GetStatusApplyChance(float baseChance, float targetEffectResistance) => Mathf.Clamp01(baseChance * (1f - Mathf.Clamp01(targetEffectResistance)));

    private StatusEffectType GetPrimaryPlayerStatusType()
    {
        ActiveEffect effect = GetPrimaryPlayerStatus();
        return effect != null ? effect.effectType : StatusEffectType.None;
    }

    private float GetPrimaryPlayerStatusTimer()
    {
        ActiveEffect effect = GetPrimaryPlayerStatus();
        return effect != null ? effect.duration : 0f;
    }

    private WeaponEffect GetPrimaryEnemyWeaponEffectType()
    {
        ActiveWeaponEffect effect = GetPrimaryEnemyWeaponEffect();
        return effect != null ? effect.effectType : WeaponEffect.None;
    }

    private float GetPrimaryEnemyWeaponEffectTimer()
    {
        ActiveWeaponEffect effect = GetPrimaryEnemyWeaponEffect();
        return effect != null ? effect.duration : 0f;
    }

    private float GetPrimaryEnemyWeaponEffectMagnitude()
    {
        ActiveWeaponEffect effect = GetPrimaryEnemyWeaponEffect();
        return effect != null ? effect.magnitude : 0f;
    }

    private ActiveEffect GetPrimaryPlayerStatus()
    {
        if (playerStatusEffects.Count == 0) return null;
        ActiveEffect best = playerStatusEffects[0];
        for (int i = 1; i < playerStatusEffects.Count; i++)
        {
            if (GetStatusPriority(playerStatusEffects[i].effectType) > GetStatusPriority(best.effectType))
            {
                best = playerStatusEffects[i];
            }
        }

        return best;
    }

    private ActiveWeaponEffect GetPrimaryEnemyWeaponEffect()
    {
        if (enemyWeaponEffects.Count == 0) return null;
        ActiveWeaponEffect best = enemyWeaponEffects[0];
        for (int i = 1; i < enemyWeaponEffects.Count; i++)
        {
            if (GetWeaponEffectPriority(enemyWeaponEffects[i].effectType) > GetWeaponEffectPriority(best.effectType))
            {
                best = enemyWeaponEffects[i];
            }
        }

        return best;
    }

    private int GetStatusPriority(StatusEffectType effect)
    {
        switch (effect)
        {
            case StatusEffectType.Stun: return 100;
            case StatusEffectType.Burn:
            case StatusEffectType.Poison:
            case StatusEffectType.Bleed: return 80;
            case StatusEffectType.Blind: return 70;
            case StatusEffectType.Invincible: return 60;
            case StatusEffectType.Regeneration: return 50;
            case StatusEffectType.AttackBuff:
            case StatusEffectType.DefenseBuff:
            case StatusEffectType.SpeedBuff: return 40;
            default: return 0;
        }
    }

    private int GetWeaponEffectPriority(WeaponEffect effect)
    {
        switch (effect)
        {
            case WeaponEffect.Stun: return 100;
            case WeaponEffect.Execute: return 95;
            case WeaponEffect.Burn:
            case WeaponEffect.Poison:
            case WeaponEffect.Bleed: return 80;
            case WeaponEffect.Blind: return 70;
            case WeaponEffect.LowHpDamageBoost: return 60;
            case WeaponEffect.HealOverTime: return 50;
            default: return 0;
        }
    }

    private bool HasPlayerStatus(StatusEffectType effect) => GetPlayerStatus(effect) != null;
    private bool HasAnyPlayerStatus() => playerStatusEffects.Count > 0;
    private bool HasEnemyWeaponEffect(WeaponEffect effect) => GetEnemyWeaponEffect(effect) != null;

    private ActiveEffect GetPlayerStatus(StatusEffectType effect)
    {
        if (effect == StatusEffectType.None) return null;
        for (int i = 0; i < playerStatusEffects.Count; i++)
        {
            if (playerStatusEffects[i].effectType == effect) return playerStatusEffects[i];
        }

        return null;
    }

    private ActiveWeaponEffect GetEnemyWeaponEffect(WeaponEffect effect)
    {
        if (effect == WeaponEffect.None) return null;
        for (int i = 0; i < enemyWeaponEffects.Count; i++)
        {
            if (enemyWeaponEffects[i].effectType == effect) return enemyWeaponEffects[i];
        }

        return null;
    }

    private void AddOrRefreshPlayerStatus(StatusEffectType effect, float duration, float magnitude = 0f)
    {
        if (effect == StatusEffectType.None || duration <= 0f) return;

        ActiveEffect active = GetPlayerStatus(effect);
        if (active == null)
        {
            playerStatusEffects.Add(new ActiveEffect(effect, duration, magnitude, 1));
            triggerStatusEffectPopup?.Invoke(effect, false);
            return;
        }

        active.duration = Mathf.Max(active.duration, duration);
        active.magnitude = Mathf.Max(active.magnitude, magnitude);
        active.stack = Mathf.Clamp(active.stack + 1, 1, 5);
        triggerStatusEffectPopup?.Invoke(effect, false);
    }

    private void AddOrRefreshEnemyWeaponEffect(WeaponEffect effect, float duration, float magnitude = 0f)
    {
        if (effect == WeaponEffect.None || duration <= 0f) return;

        ActiveWeaponEffect active = GetEnemyWeaponEffect(effect);
        if (active == null)
        {
            enemyWeaponEffects.Add(new ActiveWeaponEffect(effect, duration, magnitude, 1));
            triggerWeaponEffectPopup?.Invoke(effect, IsWeaponEffectTargetingEnemy(effect));
            return;
        }

        active.duration = Mathf.Max(active.duration, duration);
        active.magnitude = Mathf.Max(active.magnitude, magnitude);
        active.stack = Mathf.Clamp(active.stack + 1, 1, 5);
        triggerWeaponEffectPopup?.Invoke(effect, IsWeaponEffectTargetingEnemy(effect));
    }

    private void ClearPlayerStatuses()
    {
        playerStatusEffects.Clear();
    }

    private void ClearEnemyWeaponEffects()
    {
        enemyWeaponEffects.Clear();
    }

    private void ClearEnemyWeaponEffect(WeaponEffect effect)
    {
        for (int i = enemyWeaponEffects.Count - 1; i >= 0; i--)
        {
            if (enemyWeaponEffects[i].effectType == effect) enemyWeaponEffects.RemoveAt(i);
        }
    }

    private void TickActiveEffects(float deltaTime)
    {
        TickPlayerStatusEffects(deltaTime);
        TickEnemyWeaponEffects(deltaTime);
    }

    private void TickPlayerStatusEffects(float deltaTime)
    {
        if (deltaTime <= 0f) return;

        for (int i = playerStatusEffects.Count - 1; i >= 0; i--)
        {
            ActiveEffect effect = playerStatusEffects[i];
            effect.duration -= deltaTime;
            if (effect.duration <= 0f)
            {
                playerStatusEffects.RemoveAt(i);
                continue;
            }

            switch (effect.effectType)
            {
                case StatusEffectType.Burn:
                case StatusEffectType.Poison:
                case StatusEffectType.Bleed:
                    lastPlayerDeathCause = BuildStatusDeathCause(effect.effectType, CurrentEnemyConfig != null ? CurrentEnemyConfig.enemyName : "lingering effect");
                    float damagePerSecond = effect.magnitude > 0f ? effect.magnitude * Mathf.Max(1, effect.stack) : GetEffectivePlayerMaxHP() * 0.02f;
                    PlayerHP -= damagePerSecond * deltaTime;
                    updateHudBars();
                    break;
                case StatusEffectType.Regeneration:
                    float healPerSecond = effect.magnitude > 0f ? effect.magnitude * Mathf.Max(1, effect.stack) : GetEffectivePlayerMaxHP() * 0.03f;
                    PlayerHP = Mathf.Min(GetEffectivePlayerMaxHP(), PlayerHP + healPerSecond * deltaTime);
                    updateHudBars();
                    break;
            }
        }
    }

    private void TickEnemyWeaponEffects(float deltaTime)
    {
        if (deltaTime <= 0f) return;

        for (int i = enemyWeaponEffects.Count - 1; i >= 0; i--)
        {
            ActiveWeaponEffect effect = enemyWeaponEffects[i];
            effect.duration -= deltaTime;
            if (effect.duration <= 0f)
            {
                enemyWeaponEffects.RemoveAt(i);
                continue;
            }

            switch (effect.effectType)
            {
                case WeaponEffect.Burn:
                case WeaponEffect.Poison:
                case WeaponEffect.Bleed:
                    float damagePerSecond = effect.magnitude > 0f ? effect.magnitude * Mathf.Max(1, effect.stack) : EnemyMaxHP * 0.03f;
                    EnemyHP -= damagePerSecond * deltaTime;
                    updateHudBars();
                    break;
                case WeaponEffect.HealOverTime:
                    float healPerSecond = effect.magnitude > 0f ? effect.magnitude * Mathf.Max(1, effect.stack) : GetEffectivePlayerMaxHP() * 0.05f;
                    PlayerHP = Mathf.Min(GetEffectivePlayerMaxHP(), PlayerHP + healPerSecond * deltaTime);
                    updateHudBars();
                    break;
            }
        }
    }

    private float GetPlayerStatusMagnitude(StatusEffectType effect)
    {
        ActiveEffect active = GetPlayerStatus(effect);
        return active != null ? active.magnitude * Mathf.Max(1, active.stack) : 0f;
    }

    private float GetEffectiveEnemySpeed()
    {
        float speed = EnemySpeed;

        if (bossRuntime.sourceConfig != null)
        {
            switch (bossRuntime.sourceConfig.bossArchetype)
            {
                case BossArchetype.Bear:
                    if (EnemyMaxHP > 0f && EnemyHP <= EnemyMaxHP * BearEnrageHealthThreshold) speed *= BearEnrageSpeedMultiplier;
                    break;
                case BossArchetype.DarkKing:
                    if (bossRuntime.phaseTwoTriggered) speed += DarkKingPhaseSpeedBonus;
                    if (bossRuntime.phaseThreeTriggered) speed += DarkKingPhaseSpeedBonus;
                    break;
                case BossArchetype.DarkKnight:
                    if (EnemyMaxHP > 0f && EnemyHP <= EnemyMaxHP * DarkKnightLowHpThreshold) speed += DarkKnightLowHpSpeedBonus;
                    break;
            }
        }

        return Mathf.Max(0.1f, speed);
    }

    public IEnumerator CombatLoop(float baseActionDelay)
    {
        float playerCharge = 0f; float enemyCharge = 0f;
        while (true)
        {
            if (ConsumableCooldownTimer > 0) { ConsumableCooldownTimer -= Time.deltaTime; }
            if (BuffTimer > 0) { 
                BuffTimer -= Time.deltaTime; 
                if (BuffTimer <= 0) { 
                    ActivePlayerBuff = ConsumableEffect.None; 
                    activeBuffAtk = 0; activeBuffSpd = 0; activeBuffMaxHp = 0; 
                    updateUi("<color=#303030>Buff expired.</color>"); updateHudBars();
                } 
            }

            while (isCombatPaused()) yield return null;
            ApplyClassPassivesOverTime(Time.deltaTime);
            TickBossRuntime(Time.deltaTime);
            GameAreaDefinition area = GetCurrentAreaDefinition();
            if (area.area == GameArea.Base && PlayerHP > 0f && PlayerHP < GetEffectivePlayerMaxHP())
            {
                PlayerHP = Mathf.Min(GetEffectivePlayerMaxHP(), PlayerHP + BaseHealPerSecond * Time.deltaTime);
                updateHudBars();
            }
            if (!area.hasEnemies) { playerCharge = 0f; enemyCharge = 0f; yield return null; continue; }
            
            TickSkillCooldowns(Time.deltaTime);
            TickActiveEffects(Time.deltaTime);

            if (EnemyHP <= 0) { 
                int levelsGained = HandleEnemyDefeatRewards();
                for (int i = 0; i < levelsGained; i++)
                {
                    showUpgradeChoices();
                    yield return new WaitUntil(() => !isCombatPaused());
                }
                EnemySpawnTimer = 3f; 
                while (EnemySpawnTimer > 0f) { if (!isCombatPaused()) EnemySpawnTimer -= Time.deltaTime; yield return null; } 
                EnemySpawnTimer = 0f; SpawnEnemy(); playerCharge = 0f; enemyCharge = 0f; continue; 
            }
            
            if (PlayerHP <= 0) { FinalizeDeathSummary(); onPlayerDeath?.Invoke(); ReturnToBaseAfterDeath(); yield return null; continue; }

            float pDelay = Mathf.Max(0.1f, baseActionDelay * (5f / Mathf.Max(1f, GetEffectivePlayerSpeed())));
            float eDelay = Mathf.Max(0.1f, baseActionDelay * (5f / Mathf.Max(1f, GetEffectiveEnemySpeed())));
            
            if (!HasPlayerStatus(StatusEffectType.Stun)) playerCharge += Time.deltaTime; 
            if (!HasEnemyWeaponEffect(WeaponEffect.Stun)) enemyCharge += Time.deltaTime;

            PlayerCadenceNormalized = Mathf.Clamp01(playerCharge / pDelay); EnemyCadenceNormalized = Mathf.Clamp01(enemyCharge / eDelay);
            updateHudBars();

            if (playerCharge >= pDelay)
            {
                playerCharge = 0f; 
                triggerPlayerAttackAnim?.Invoke();
                yield return new WaitForSeconds(0.25f); 
                
                float pAcc = playerAcc + skAcc;
                if (HasPlayerStatus(StatusEffectType.Blind)) pAcc *= 0.5f;
                if (TrySelectPlayerActiveSkill(out CombatSkillDefinition playerSkill))
                {
                    yield return CastCombatSkill(playerSkill, true, pAcc);
                    if (EnemyHP <= 0) {
                        int levelsGained = HandleEnemyDefeatRewards();
                        for (int i = 0; i < levelsGained; i++)
                        {
                            showUpgradeChoices();
                            yield return new WaitUntil(() => !isCombatPaused());
                        }
                    }
                    continue;
                }

                bool consumeRangerEvasiveShot = rangerEvasiveShotReady;
                float playerCritChance = Mathf.Clamp01(GetEffectivePlayerCrit() + (consumeRangerEvasiveShot ? RangerEvasiveShotCritChanceBonus : 0f));
                float playerCritDamage = GetPlayerCritDamage() + (consumeRangerEvasiveShot ? RangerEvasiveShotCritDamageBonus : 0f);
                if (consumeRangerEvasiveShot)
                {
                    rangerEvasiveShotReady = false;
                    logPlayerAction("Evasive Shot empowered the next attack!");
                }

                yield return PerformHit(CurrentClass?.className ?? "Player", GetEffectivePlayerAttack(), GetEffectivePlayerArmorPenetration(), playerCritChance, playerCritDamage, GetEffectivePlayerDouble(), GetPlayerComboOverflowBonus(), pAcc, EnemyArmor, enemyDodge, 
                d => {
                    EnemyHP = ApplyWholeDamage(EnemyHP, d);
                }, triggerEnemyHit, true,
                () => {
                    EquipmentItem w = getEquippedWeapon();
                    if (w != null && w.weaponEffect != WeaponEffect.None && UnityEngine.Random.value <= GetStatusApplyChance(w.effectChance, enemyEffectResist)) {
                        AddOrRefreshEnemyWeaponEffect(w.weaponEffect, GetWeaponEffectDuration(w.weaponEffect, w.effectMagnitude), w.effectMagnitude);
                        logPlayerAction($"Inflicted {w.weaponEffect}!");
                        if (w.weaponEffect == WeaponEffect.Execute && EnemyHP < EnemyMaxHP * (w.effectMagnitude > 0f ? w.effectMagnitude : 0.1f)) { EnemyHP = 0; logPlayerAction("<color=#7A0000>EXECUTED!</color>"); }
                    }
                    TryApplySocketedSoulEffect();
                    TryTriggerWarriorStun();
                }, logPlayerAction, ModifyPlayerHitDamage, TryTriggerAssassinCritHeal, null, true);
                
                if (EnemyHP <= 0) { 
                    int levelsGained = HandleEnemyDefeatRewards(); 
                    for (int i = 0; i < levelsGained; i++) 
                    {
                        showUpgradeChoices(); 
                        yield return new WaitUntil(() => !isCombatPaused()); 
                    }
                    continue; 
                }
            }
            else if (enemyCharge >= eDelay)
            {
                enemyCharge = 0f; 
                triggerEnemyAttackAnim?.Invoke();
                yield return new WaitForSeconds(0.25f); 
                
                float eAcc = enemyAcc;
                if (HasEnemyWeaponEffect(WeaponEffect.Blind)) eAcc *= 0.5f;

                string eName = GetCurrentEnemyDisplayName();
                if (TrySelectBossSkill(out int bossSkillIndex))
                {
                    yield return ExecuteBossSkill(bossSkillIndex, eName, eAcc);
                }
                else if (TrySelectEnemyActiveSkill(out CombatSkillDefinition enemySkill))
                {
                    yield return CastCombatSkill(enemySkill, false, eAcc);
                }
                else
                {
                    yield return PerformHit(eName, GetEffectiveEnemyAttack(), GetEffectiveEnemyArmorPenetration(), GetEffectiveEnemyCritChance(), GetEffectiveEnemyCritDamage(), GetEffectiveEnemyDoubleChance(), GetEffectiveEnemyComboBonus(), eAcc, GetEffectivePlayerArmor(), playerDodge + skDodge, 
                    d => {
                        lastPlayerDeathCause = $"{eName} attack";
                        PlayerHP = ApplyWholeDamage(PlayerHP, d);
                        TryTriggerTankerReflect(d);
                    }, triggerPlayerHit, false,
                    () => {
                        ApplyDefaultEnemyOnHitEffect();
                    }, logEnemyAction, ModifyEnemyHitDamage, null, () => { TryTriggerRangerCounter(); TryPrepareRangerEvasiveShot(); });
                }
            }
            yield return null;
        }
    }

    private float GetWeaponEffectDuration(WeaponEffect effect, float magnitude)
    {
        switch (effect)
        {
            case WeaponEffect.Stun:
            case WeaponEffect.Blind:
                return magnitude > 0f ? magnitude : 3f;
            case WeaponEffect.Execute:
                return 0.1f;
            default:
                return 3f;
        }
    }

    private bool IsWeaponEffectTargetingEnemy(WeaponEffect effect)
    {
        return effect != WeaponEffect.HealOverTime && effect != WeaponEffect.LowHpDamageBoost;
    }

    // --- ĐÃ SỬA CÚ PHÁP TẠI ĐÂY ---
    private IEnumerator PerformHit(string name, float atk, float armorPen, float crit, float cDmg, float dbl, float comboOverflowBonus, float acc, float arm, float ddg, Action<float> apply, Action<float, bool> fx, bool targetIsEnemy, Action onHitSuccess, Action<string> logAction, Func<float, bool, float> modifyDamage = null, Action onCriticalHit = null, Action onTargetDodged = null, bool allowQuickTime = false)
    {
        int count = UnityEngine.Random.value < dbl ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            if (UnityEngine.Random.value > acc) { logAction($"{name} missed!"); triggerMissPopup?.Invoke(targetIsEnemy); onMiss?.Invoke(); }
            else if (UnityEngine.Random.value < ddg) { logAction($"{name}'s attack was dodged!"); triggerMissPopup?.Invoke(targetIsEnemy); onMiss?.Invoke(); onTargetDodged?.Invoke(); }
            else { 
                float effectiveArmor = Mathf.Max(0f, arm - Mathf.Max(0f, armorPen));
                float d = Mathf.Max(0.1f, atk - effectiveArmor); 
                if (i > 0 && comboOverflowBonus > 0f) d *= 1f + comboOverflowBonus;
                bool c = false; 
                if (UnityEngine.Random.value < crit) { d = d * cDmg; c = true; } 
                if (modifyDamage != null) d = Mathf.Max(0.1f, modifyDamage(d, c));
                d = NormalizeDamage(d);
                apply(d); fx(d, c); onHitSuccess?.Invoke(); if (c) onCriticalHit?.Invoke();
                logAction($"{name} dealt {GameTextFormatter.FormatWholeNonZero(d)} DMG" + (c ? " <color=#7A0000>(CRIT!)</color>" : ""));

                if (allowQuickTime && ShouldTriggerQuickTime())
                {
                    logAction("TIMING STRIKE!");

                    bool quickTimeResolved = false;
                    QuickTimeResult quickTimeResult = QuickTimeResult.Miss;
                    requestQuickTimeEvent?.Invoke(result =>
                    {
                        quickTimeResult = result;
                        quickTimeResolved = true;
                    });

                    yield return new WaitUntil(() => quickTimeResolved);
                    ApplyQuickTimeResult(quickTimeResult);
                }
            }
            if (i < count - 1) yield return new WaitForSeconds(0.25f);
        }
    }

    public void ApplyUpgrade(UpgradeOption o)
    {
        if (o == null) return;

        if (!string.IsNullOrWhiteSpace(o.specialId))
        {
            if (unlockedClassPassives.Add(o.specialId))
            {
                RecordRunUnlock(o.displayName);
                logPlayerAction($"Unlocked {o.displayName}!");
                updateUi($"Unlocked <color=#7A4A00>{o.displayName}</color>");
            }
            return;
        }

        float v = o.amount;
        switch (o.statType)
        {
            case StatUpgradeType.MaxHP: playerMaxHP += v; PlayerHP += v; break;
            case StatUpgradeType.Attack: playerATK += v; break;
            case StatUpgradeType.Armor: playerArmor += v; break;
            case StatUpgradeType.ArmorPenetration: playerArmorPen += v; break;
            case StatUpgradeType.Speed: playerSpeed += v; break;
            case StatUpgradeType.CritChance: playerCrit += o.amount; break;
            case StatUpgradeType.CritDamage: playerCritDmg += o.amount; break;
            case StatUpgradeType.DoubleAttackRate: playerDouble += o.amount; break;
            case StatUpgradeType.DodgeRate: playerDodge += o.amount; break;
            case StatUpgradeType.Accuracy: playerAcc += o.amount; break;
            case StatUpgradeType.EffectResistance: playerEffectResist += o.amount; break;
        }
    }
    public void ApplySkillUpgrade(UpgradeOption o) { switch (o.statType) { case StatUpgradeType.MaxHP: skMaxHp += o.amount; PlayerHP += o.amount; break; case StatUpgradeType.Attack: skAtk += o.amount; break; case StatUpgradeType.Armor: skArm += o.amount; break; case StatUpgradeType.ArmorPenetration: skArmorPen += o.amount; break; case StatUpgradeType.Speed: skSpd += o.amount; break; case StatUpgradeType.CritChance: skCrit += o.amount; break; case StatUpgradeType.CritDamage: skCritDmg += o.amount; break; case StatUpgradeType.DoubleAttackRate: skDouble += o.amount; break; case StatUpgradeType.DodgeRate: skDodge += o.amount; break; case StatUpgradeType.Accuracy: skAcc += o.amount; break; case StatUpgradeType.EffectResistance: skEffectResist += o.amount; break; } }

    public void ResetSkillUpgrades() { skMaxHp = 0; skAtk = 0; skArm = 0; skArmorPen = 0; skSpd = 0; skCrit = 0; skCritDmg = 0; skDouble = 0; skDodge = 0; skAcc = 0; skEffectResist = 0; PlayerHP = Mathf.Min(PlayerHP, GetEffectivePlayerMaxHP()); }
    public float GetEffectivePlayerAttack()
    {
        float specialAttackBonus = IsCurrentClass("WARRIOR") && HasUnlockedPassive(WarriorSpoilsId) && warriorSpoilsBuffTimer > 0f
            ? WarriorSpoilsAttackBonus
            : 0f;
        return playerATK + getEquippedAttackBonus() + getEquippedSoulAttackBonus() + activeBuffAtk + skAtk + specialAttackBonus + GetPlayerStatusMagnitude(StatusEffectType.AttackBuff);
    }

    public float GetEffectivePlayerArmor()
    {
        float specialArmorBonus = IsCurrentClass("TANKER") && HasUnlockedPassive(TankerLastStandId) && IsPlayerInLastStandRange()
            ? TankerLastStandArmorBonus
            : 0f;
        return playerArmor + getEquippedArmorBonus() + getEquippedSoulArmorBonus() + skArm + specialArmorBonus + GetPlayerStatusMagnitude(StatusEffectType.DefenseBuff);
    }

    public float GetEffectivePlayerArmorPenetration()
    {
        float specialPenBonus = 0f;
        if (IsCurrentClass("WARRIOR") && HasUnlockedPassive(WarriorBreakerId)) specialPenBonus += WarriorBreakerArmorPenBonus;
        if (IsCurrentClass("ASSASSIN") && HasUnlockedPassive(AssassinFatalPrecisionId)) specialPenBonus += AssassinFatalPrecisionArmorPenBonus;
        return Mathf.Max(0f, playerArmorPen + getEquippedArmorPenetrationBonus() + getEquippedSoulArmorPenetrationBonus() + skArmorPen + specialPenBonus);
    }

    public float GetEffectivePlayerSpeed()
    {
        float specialSpeedBonus = IsCurrentClass("TANKER") && HasUnlockedPassive(TankerLastStandId) && IsPlayerInLastStandRange()
            ? TankerLastStandSpeedBonus
            : 0f;
        float webPenalty = bossRuntime.sourceConfig != null &&
                           bossRuntime.sourceConfig.bossArchetype == BossArchetype.SpiderQueen &&
                           bossRuntime.webZoneTimer > 0f
            ? SpiderWebZoneSpeedPenalty
            : 0f;
        return Mathf.Max(0.5f, playerSpeed + getEquippedSpeedBonus() + getEquippedSoulSpeedBonus() + activeBuffSpd + skSpd + specialSpeedBonus + GetPlayerStatusMagnitude(StatusEffectType.SpeedBuff) - webPenalty);
    }
    public float GetEffectivePlayerMaxHP() => playerMaxHP + getEquippedHpBonus() + getEquippedSoulHpBonus() + activeBuffMaxHp + skMaxHp;
    public float GetEffectivePlayerCrit() => ApplySoftCapChance(playerCrit + skCrit, 0.2f, 0.4f, 0.65f);
    public float GetRawPlayerCrit() => playerCrit + skCrit;
    public float GetEffectivePlayerDouble() => ApplySoftCapChance(playerDouble + skDouble, 0.12f, 0.25f, 0.45f);
    public float GetRawPlayerDouble() => playerDouble + skDouble;
    public float GetPlayerCritOverflowBonus() => GetChanceOverflow(GetRawPlayerCrit(), GetEffectivePlayerCrit()) * 1.25f;
    public float GetPlayerComboOverflowBonus() => GetChanceOverflow(GetRawPlayerDouble(), GetEffectivePlayerDouble());
    public float GetEffectivePlayerDodge() => playerDodge + skDodge;
    public float GetEffectivePlayerAccuracy() => playerAcc + skAcc;
    public float GetEffectivePlayerEffectResistance()
    {
        float specialResistanceBonus = IsCurrentClass("TANKER") && HasUnlockedPassive(TankerFortressHeartId)
            ? TankerFortressHeartEffectResistanceBonus
            : 0f;
        return Mathf.Clamp01(playerEffectResist + getEquippedEffectResistanceBonus() + getEquippedSoulEffectResistanceBonus() + skEffectResist + specialResistanceBonus);
    }
    public float GetPlayerCritDamage() => playerCritDmg + skCritDmg + GetPlayerCritOverflowBonus();

    public void WriteBaseStatsToSave(SaveManager.SaveData data)
    {
        if (data == null) return;

        data.hasSavedBaseStats = true;
        data.baseMaxHP = playerMaxHP;
        data.baseAttack = playerATK;
        data.baseArmor = playerArmor;
        data.baseArmorPenetration = playerArmorPen;
        data.baseSpeed = playerSpeed;
        data.baseCritChance = playerCrit;
        data.baseCritDamage = playerCritDmg;
        data.baseDoubleAttackRate = playerDouble;
        data.baseDodgeRate = playerDodge;
        data.baseAccuracy = playerAcc;
        data.baseEffectResistance = playerEffectResist;
        data.clearedBossIds = new List<string>(clearedBossIds);
        data.unlockedClassPassives = new List<string>(unlockedClassPassives);
    }

    public SavedSkillLoadoutData GetSavedSkillLoadout()
    {
        return new SavedSkillLoadoutData
        {
            unlockedSkillIds = new List<string>(unlockedGachaSkillIds),
            equippedSkillIds = new List<string>(equippedGachaSkillIds),
            firstGachaRollUsed = firstGachaRollUsed,
            secondGachaRollUsed = secondGachaRollUsed
        };
    }

    public void LoadSkillLoadout(SavedSkillLoadoutData data)
    {
        unlockedGachaSkillIds.Clear();
        equippedGachaSkillIds.Clear();
        ResetSkillCooldowns();

        if (data != null && data.unlockedSkillIds != null)
        {
            for (int i = 0; i < data.unlockedSkillIds.Count; i++)
            {
                string skillId = CombatSkillUtility.NormalizeSkillId(data.unlockedSkillIds[i]);
                if (!string.IsNullOrWhiteSpace(skillId) && CombatSkillUtility.FindGeneralSkill(skillId) != null)
                {
                    unlockedGachaSkillIds.Add(skillId);
                }
            }
        }

        if (data != null && data.equippedSkillIds != null)
        {
            for (int i = 0; i < data.equippedSkillIds.Count && equippedGachaSkillIds.Count < CombatSkillUtility.CustomSkillSlotCount; i++)
            {
                string skillId = CombatSkillUtility.NormalizeSkillId(data.equippedSkillIds[i]);
                if (string.IsNullOrWhiteSpace(skillId))
                {
                    continue;
                }

                if (unlockedGachaSkillIds.Contains(skillId) && CombatSkillUtility.FindGeneralSkill(skillId) != null && !equippedGachaSkillIds.Contains(skillId))
                {
                    equippedGachaSkillIds.Add(skillId);
                    break;
                }
            }
        }

        firstGachaRollUsed = data != null && data.firstGachaRollUsed;
        if (!firstGachaRollUsed && unlockedGachaSkillIds.Count > 0)
        {
            firstGachaRollUsed = true;
        }
        secondGachaRollUsed = data != null && data.secondGachaRollUsed;
        if (!secondGachaRollUsed && unlockedGachaSkillIds.Count > 1)
        {
            secondGachaRollUsed = true;
        }

        EnsureCustomSkillSlotListSize();
    }

    public bool IsFirstGachaRollAvailable()
    {
        return !firstGachaRollUsed;
    }

    private bool IsSecondGachaRollGuaranteed()
    {
        return firstGachaRollUsed && !secondGachaRollUsed;
    }

    public int GetCurrentGachaRollCost()
    {
        return IsFirstGachaRollAvailable() ? 0 : CombatSkillUtility.ActiveGachaRollCost;
    }

    public bool TryRollSkillGacha(out CombatSkillDefinition rolledSkill, out bool isNewSkill, out string message)
    {
        rolledSkill = null;
        isNewSkill = false;
        message = string.Empty;

        bool isFirstRoll = IsFirstGachaRollAvailable();
        bool isSecondGuaranteedRoll = IsSecondGachaRollGuaranteed();
        int rollCost = GetCurrentGachaRollCost();
        if (rollCost > 0 && Coins < rollCost)
        {
            message = $"Need {rollCost} gold to roll.";
            return false;
        }

        rolledSkill = isFirstRoll
            ? CombatSkillUtility.RollGachaSkill(SkillRarity.D)
            : isSecondGuaranteedRoll
                ? CombatSkillUtility.RollGachaSkill(SkillRarity.B)
            : CombatSkillUtility.RollGachaSkill();
        if (rolledSkill == null)
        {
            message = "No skill was rolled.";
            return false;
        }

        if (rollCost > 0 && !TrySpendCoins(rollCost))
        {
            message = $"Need {rollCost} gold to roll.";
            return false;
        }

        if (isFirstRoll) firstGachaRollUsed = true;
        else if (isSecondGuaranteedRoll) secondGachaRollUsed = true;

        string skillId = CombatSkillUtility.NormalizeSkillId(rolledSkill.skillId);
        isNewSkill = unlockedGachaSkillIds.Add(skillId);
        if (isNewSkill)
        {
            RecordRunUnlock($"Skill unlocked: {CombatSkillUtility.ResolveName(rolledSkill)}");
        }

        string rarity = CombatSkillUtility.GetRarityLabel(rolledSkill.rarity);
        string firstRollPrefix = isFirstRoll ? "Free first roll: " : string.Empty;
        message = isNewSkill
            ? $"{firstRollPrefix}Rolled [{rarity}] {CombatSkillUtility.ResolveName(rolledSkill)}."
            : $"{firstRollPrefix}Duplicate [{rarity}] {CombatSkillUtility.ResolveName(rolledSkill)}. Collection already has it.";
        updateUi(message);
        return true;
    }

    public bool EquipGachaSkill(string skillId, int customSlotIndex, out string message)
    {
        message = string.Empty;
        string normalizedId = CombatSkillUtility.NormalizeSkillId(skillId);
        if (customSlotIndex < 0 || customSlotIndex >= CombatSkillUtility.CustomSkillSlotCount)
        {
            message = "Invalid skill slot.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(normalizedId) || !unlockedGachaSkillIds.Contains(normalizedId))
        {
            message = "Skill is not unlocked.";
            return false;
        }

        CombatSkillDefinition skill = CombatSkillUtility.FindGeneralSkill(normalizedId);
        if (skill == null)
        {
            message = "Skill data is missing.";
            return false;
        }

        EnsureCustomSkillSlotListSize();
        CombatSkillDefinition previous = CombatSkillUtility.FindGeneralSkill(equippedGachaSkillIds[customSlotIndex]);

        equippedGachaSkillIds[customSlotIndex] = normalizedId;
        message = previous != null && !string.Equals(CombatSkillUtility.NormalizeSkillId(previous.skillId), normalizedId, StringComparison.OrdinalIgnoreCase)
            ? $"Replaced {CombatSkillUtility.ResolveName(previous)} with {CombatSkillUtility.ResolveName(skill)}."
            : $"Equipped {CombatSkillUtility.ResolveName(skill)}.";
        updateUi(message);
        return true;
    }

    public bool UnequipGachaSkill(int customSlotIndex, out string message)
    {
        message = string.Empty;
        if (customSlotIndex < 0 || customSlotIndex >= CombatSkillUtility.CustomSkillSlotCount)
        {
            message = "Invalid skill slot.";
            return false;
        }

        EnsureCustomSkillSlotListSize();
        string previousId = equippedGachaSkillIds[customSlotIndex];
        equippedGachaSkillIds[customSlotIndex] = string.Empty;
        CombatSkillDefinition previous = CombatSkillUtility.FindGeneralSkill(previousId);
        message = previous != null ? $"Removed {CombatSkillUtility.ResolveName(previous)}." : "Skill slot cleared.";
        updateUi(message);
        return true;
    }

    public List<CombatSkillDefinition> GetUnlockedGachaSkills()
    {
        List<CombatSkillDefinition> skills = new List<CombatSkillDefinition>();
        foreach (string skillId in unlockedGachaSkillIds)
        {
            CombatSkillDefinition skill = CombatSkillUtility.FindGeneralSkill(skillId);
            if (skill != null) skills.Add(skill);
        }

        skills.Sort((left, right) =>
        {
            int rarityCompare = right.rarity.CompareTo(left.rarity);
            if (rarityCompare != 0) return rarityCompare;
            return string.Compare(CombatSkillUtility.ResolveName(left), CombatSkillUtility.ResolveName(right), StringComparison.OrdinalIgnoreCase);
        });
        return skills;
    }

    public List<string> GetEquippedGachaSkillIds()
    {
        EnsureCustomSkillSlotListSize();
        return new List<string>(equippedGachaSkillIds);
    }

    public CombatSkillDefinition GetEquippedGachaSkill()
    {
        EnsureCustomSkillSlotListSize();
        return equippedGachaSkillIds.Count > 0 ? CombatSkillUtility.FindGeneralSkill(equippedGachaSkillIds[0]) : null;
    }

    public bool IsGachaSkillSlotEmpty()
    {
        return GetEquippedGachaSkill() == null;
    }

    public bool HasUnlockedGachaSkill(string skillId)
    {
        string normalizedId = CombatSkillUtility.NormalizeSkillId(skillId);
        return !string.IsNullOrWhiteSpace(normalizedId) && unlockedGachaSkillIds.Contains(normalizedId);
    }

    public CombatSkillDefinition GetClassExclusiveSkill()
    {
        return CombatSkillUtility.ResolveClassExclusive(CurrentClass);
    }

    public CombatSkillDefinition GetSoulExclusiveSkill()
    {
        EnemyConfig soulEnemy = getEquippedSoulConfig != null ? getEquippedSoulConfig() : null;
        return soulEnemy != null ? CombatSkillUtility.ResolveEnemyExclusive(soulEnemy) : null;
    }

    public List<CombatSkillDefinition> GetResolvedActiveSkillSlots()
    {
        List<CombatSkillDefinition> slots = new List<CombatSkillDefinition>();
        slots.Add(GetClassExclusiveSkill());
        slots.Add(GetEquippedGachaSkill());
        slots.Add(GetSoulExclusiveSkill());
        return slots;
    }

    private void ResetActiveSkillState()
    {
        unlockedGachaSkillIds.Clear();
        equippedGachaSkillIds.Clear();
        firstGachaRollUsed = false;
        secondGachaRollUsed = false;
        EnsureCustomSkillSlotListSize();
        ResetSkillCooldowns();
    }

    private void ResetSkillCooldowns()
    {
        playerSkillCooldowns.Clear();
        enemySkillCooldowns.Clear();
    }

    private void EnsureCustomSkillSlotListSize()
    {
        while (equippedGachaSkillIds.Count < CombatSkillUtility.CustomSkillSlotCount)
        {
            equippedGachaSkillIds.Add(string.Empty);
        }

        while (equippedGachaSkillIds.Count > CombatSkillUtility.CustomSkillSlotCount)
        {
            equippedGachaSkillIds.RemoveAt(equippedGachaSkillIds.Count - 1);
        }
    }

    private void TickSkillCooldowns(float deltaTime)
    {
        if (deltaTime <= 0f) return;
        TickSkillCooldownDictionary(playerSkillCooldowns, deltaTime);
        TickSkillCooldownDictionary(enemySkillCooldowns, deltaTime);
    }

    private void TickSkillCooldownDictionary(Dictionary<string, float> cooldowns, float deltaTime)
    {
        if (cooldowns == null || cooldowns.Count == 0) return;

        List<string> keys = new List<string>(cooldowns.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            string key = keys[i];
            cooldowns[key] = Mathf.Max(0f, cooldowns[key] - deltaTime);
        }
    }

    private bool TrySelectPlayerActiveSkill(out CombatSkillDefinition selectedSkill)
    {
        return TrySelectActiveSkill(GetResolvedActiveSkillSlots(), playerSkillCooldowns, out selectedSkill);
    }

    private bool TrySelectEnemyActiveSkill(out CombatSkillDefinition selectedSkill)
    {
        selectedSkill = CurrentEnemyConfig != null ? CombatSkillUtility.ResolveEnemyExclusive(CurrentEnemyConfig) : null;
        if (selectedSkill == null) return false;
        if (GetSkillCooldown(selectedSkill, enemySkillCooldowns) > 0f) return false;
        if (UnityEngine.Random.value > Mathf.Clamp01(selectedSkill.triggerChance * ActiveSkillTriggerMultiplier)) return false;
        return true;
    }

    private bool TrySelectActiveSkill(List<CombatSkillDefinition> skills, Dictionary<string, float> cooldowns, out CombatSkillDefinition selectedSkill)
    {
        selectedSkill = null;
        if (skills == null || skills.Count == 0) return false;

        List<CombatSkillDefinition> candidates = new List<CombatSkillDefinition>();
        for (int i = 0; i < skills.Count; i++)
        {
            CombatSkillDefinition skill = skills[i];
            if (skill == null) continue;
            if (GetSkillCooldown(skill, cooldowns) > 0f) continue;
            if (UnityEngine.Random.value <= Mathf.Clamp01(skill.triggerChance * ActiveSkillTriggerMultiplier))
            {
                candidates.Add(skill);
            }
        }

        if (candidates.Count == 0) return false;
        selectedSkill = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        return selectedSkill != null;
    }

    private float GetSkillCooldown(CombatSkillDefinition skill, Dictionary<string, float> cooldowns)
    {
        if (skill == null || cooldowns == null) return 0f;
        string skillId = CombatSkillUtility.NormalizeSkillId(skill.skillId);
        if (string.IsNullOrWhiteSpace(skillId)) return 0f;
        return cooldowns.TryGetValue(skillId, out float cooldown) ? cooldown : 0f;
    }

    private void PutSkillOnCooldown(CombatSkillDefinition skill, Dictionary<string, float> cooldowns)
    {
        if (skill == null || cooldowns == null) return;
        string skillId = CombatSkillUtility.NormalizeSkillId(skill.skillId);
        if (string.IsNullOrWhiteSpace(skillId)) return;
        cooldowns[skillId] = Mathf.Max(0.5f, skill.cooldown);
    }

    private IEnumerator CastCombatSkill(CombatSkillDefinition skill, bool casterIsPlayer, float accuracy)
    {
        if (skill == null) yield break;

        PutSkillOnCooldown(skill, casterIsPlayer ? playerSkillCooldowns : enemySkillCooldowns);
        string skillName = CombatSkillUtility.ResolveName(skill);
        string casterName = casterIsPlayer ? (CurrentClass?.className ?? "Player") : GetCurrentEnemyDisplayName();
        Action<string> actionLog = casterIsPlayer ? logPlayerAction : logEnemyAction;
        actionLog?.Invoke($"{casterName} uses {skillName}!");

        if (playSkillCinematic != null)
        {
            IEnumerator cinematic = playSkillCinematic(new SkillCinematicRequest
            {
                skillName = skillName,
                casterIsPlayer = casterIsPlayer,
                duration = Mathf.Max(0.1f, skill.castDuration)
            });

            if (cinematic != null) yield return cinematic;
        }
        else
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, skill.castDuration));
        }

        switch (skill.effectType)
        {
            case CombatSkillEffectType.Heal:
                ApplySkillHeal(skill, casterIsPlayer);
                break;
            case CombatSkillEffectType.CleanseSelf:
                ApplySkillCleanse(casterIsPlayer);
                break;
            case CombatSkillEffectType.BuffSelf:
                ApplySkillBuff(skill, casterIsPlayer);
                break;
            default:
                yield return ApplySkillAttack(skill, casterIsPlayer, accuracy, skillName);
                break;
        }

        updateHudBars();
    }

    private IEnumerator ApplySkillAttack(CombatSkillDefinition skill, bool casterIsPlayer, float accuracy, string skillName)
    {
        int hitCount = Mathf.Max(1, skill.effectType == CombatSkillEffectType.MultiHit ? skill.hitCount : Mathf.Max(1, skill.hitCount));
        for (int i = 0; i < hitCount; i++)
        {
            if (casterIsPlayer)
            {
                yield return PerformHit(skillName, GetEffectivePlayerAttack() * Mathf.Max(0.1f, skill.powerMultiplier) + skill.flatPower, GetEffectivePlayerArmorPenetration(), GetEffectivePlayerCrit(), GetPlayerCritDamage(), 0f, 0f, accuracy, EnemyArmor, enemyDodge,
                d => {
                    EnemyHP = ApplyWholeDamage(EnemyHP, d);
                }, triggerEnemyHit, true,
                () => ApplySkillStatusOnHit(skill, true), logPlayerAction, ModifyPlayerHitDamage, TryTriggerAssassinCritHeal, null, false);
            }
            else
            {
                yield return PerformHit(skillName, GetEffectiveEnemyAttack() * Mathf.Max(0.1f, skill.powerMultiplier) + skill.flatPower, GetEffectiveEnemyArmorPenetration(), GetEffectiveEnemyCritChance(), GetEffectiveEnemyCritDamage(), 0f, 0f, accuracy, GetEffectivePlayerArmor(), playerDodge + skDodge,
                d => {
                    lastPlayerDeathCause = $"{GetCurrentEnemyDisplayName()} - {skillName}";
                    PlayerHP = ApplyWholeDamage(PlayerHP, d);
                    TryTriggerTankerReflect(d);
                }, triggerPlayerHit, false,
                () => ApplySkillStatusOnHit(skill, false), logEnemyAction, ModifyEnemyHitDamage, null, () => { TryTriggerRangerCounter(); TryPrepareRangerEvasiveShot(); }, false);
            }

            if (i < hitCount - 1) yield return new WaitForSeconds(0.12f);
        }
    }

    private void ApplySkillStatusOnHit(CombatSkillDefinition skill, bool casterIsPlayer)
    {
        if (skill == null || skill.effectType != CombatSkillEffectType.ApplyStatus || skill.statusEffect == StatusEffectType.None) return;

        float duration = skill.statusDuration > 0f ? skill.statusDuration : 3f;
        if (casterIsPlayer)
        {
            WeaponEffect weaponEffect = EnemySoulUtility.ConvertStatusToWeaponEffect(skill.statusEffect);
            if (weaponEffect == WeaponEffect.None) return;
            if (UnityEngine.Random.value > GetStatusApplyChance(1f, enemyEffectResist)) return;
            AddOrRefreshEnemyWeaponEffect(weaponEffect, duration, skill.statusMagnitude);
            logPlayerAction($"{CombatSkillUtility.ResolveName(skill)} inflicted {skill.statusEffect}.");
        }
        else
        {
            if (UnityEngine.Random.value > GetStatusApplyChance(1f, GetEffectivePlayerEffectResistance())) return;
            AddOrRefreshPlayerStatus(skill.statusEffect, duration, skill.statusMagnitude);
            logEnemyAction($"{CombatSkillUtility.ResolveName(skill)} inflicted {skill.statusEffect}.");
        }
    }

    private void ApplySkillHeal(CombatSkillDefinition skill, bool casterIsPlayer)
    {
        if (skill == null) return;

        if (casterIsPlayer)
        {
            float maxHp = GetEffectivePlayerMaxHP();
            float healAmount = Mathf.Max(1f, maxHp * Mathf.Max(0.01f, skill.powerMultiplier) + skill.flatPower);
            PlayerHP = Mathf.Min(maxHp, PlayerHP + healAmount);
            logPlayerAction($"{CombatSkillUtility.ResolveName(skill)} restored {GameTextFormatter.FormatWholeNonZero(healAmount)} HP.");
        }
        else
        {
            float healAmount = Mathf.Max(1f, EnemyMaxHP * Mathf.Max(0.01f, skill.powerMultiplier) + skill.flatPower);
            EnemyHP = Mathf.Min(EnemyMaxHP, EnemyHP + healAmount);
            logEnemyAction($"{CombatSkillUtility.ResolveName(skill)} restored {GameTextFormatter.FormatWholeNonZero(healAmount)} HP.");
        }
    }

    private void ApplySkillCleanse(bool casterIsPlayer)
    {
        if (casterIsPlayer)
        {
            ClearPlayerStatuses();
            logPlayerAction("Cleansed status effects.");
        }
        else
        {
            ClearEnemyWeaponEffects();
            logEnemyAction($"{GetCurrentEnemyDisplayName()} cleansed status effects.");
        }
    }

    private void ApplySkillBuff(CombatSkillDefinition skill, bool casterIsPlayer)
    {
        if (skill == null) return;

        if (casterIsPlayer)
        {
            if (skill.powerMultiplier > 0f && skill.statusEffect == StatusEffectType.Regeneration)
            {
                float healAmount = GetEffectivePlayerMaxHP() * skill.powerMultiplier;
                PlayerHP = Mathf.Min(GetEffectivePlayerMaxHP(), PlayerHP + healAmount);
            }

            AddOrRefreshPlayerStatus(skill.statusEffect, skill.statusDuration > 0f ? skill.statusDuration : 4f, skill.statusMagnitude);
            logPlayerAction($"{CombatSkillUtility.ResolveName(skill)} is active.");
        }
        else
        {
            if (skill.statusEffect == StatusEffectType.Regeneration || skill.powerMultiplier > 0f)
            {
                float healAmount = EnemyMaxHP * Mathf.Max(0.04f, skill.powerMultiplier);
                EnemyHP = Mathf.Min(EnemyMaxHP, EnemyHP + healAmount);
            }

            logEnemyAction($"{CombatSkillUtility.ResolveName(skill)} is active.");
        }
    }

    public UpgradeOption GetRareClassPassiveUpgrade()
    {
        if (CurrentClass == null) return null;

        switch (GetNormalizedClassName())
        {
            case "RANGER":
                return HasUnlockedPassive(RangerPassiveId) ? null : SpecialUpgrade(RangerPassiveId, "Ranger's Ambush", "Legend passive: Dodges have a 15% chance to trigger a critical countershot.");
            case "TANKER":
                return HasUnlockedPassive(TankerPassiveId) ? null : SpecialUpgrade(TankerPassiveId, "Tanker's Bulwark", "Legend passive: Regenerate 1% max HP/s and gain 8% reflect for 10% returned damage.");
            case "WARRIOR":
                return HasUnlockedPassive(WarriorPassiveId) ? null : SpecialUpgrade(WarriorPassiveId, "Warrior's Slam", "Legend passive: Attacks have a 6% chance to stun for 1.5s.");
            case "ASSASSIN":
                return HasUnlockedPassive(AssassinPassiveId) ? null : SpecialUpgrade(AssassinPassiveId, "Assassin's Tribute", "Legend passive: Critical hits heal 5% missing HP and enemy gold rewards increase by 25%.");
            default:
                return null;
        }
    }

    private UpgradeOption SpecialUpgrade(string passiveId, string displayName, string description)
    {
        return new UpgradeOption
        {
            specialId = passiveId,
            displayName = displayName,
            description = description,
            rarity = UpgradeRarity.Legend,
            weight = ClassPassiveUpgradeWeight
        };
    }

    private EnemyConfig SelectEnemyForArea(GameAreaDefinition areaDef, out EnemyEncounterKind encounterKind)
    {
        encounterKind = EnemyEncounterKind.Normal;
        if (areaDef == null || !areaDef.hasEnemies) return null;

        EnemyConfig areaBoss = areaDef.bossEnemy;
        if (areaBoss != null && !HasBossBeenCleared(areaBoss))
        {
            encounterKind = EnemyEncounterKind.Boss;
            return areaBoss;
        }

        List<EnemyConfig> regularPool = new List<EnemyConfig>();
        if (areaDef.possibleEnemies != null)
        {
            foreach (EnemyConfig enemy in areaDef.possibleEnemies)
            {
                if (enemy == null) continue;
                if (areaBoss != null && ReferenceEquals(enemy, areaBoss)) continue;
                regularPool.Add(enemy);
            }
        }

        bool canSpawnEcho = areaBoss != null && HasBossBeenCleared(areaBoss) && UnityEngine.Random.value <= Mathf.Clamp01(areaBoss.echoSpawnChance);
        if (canSpawnEcho && (regularPool.Count == 0 || UnityEngine.Random.value <= 0.4f))
        {
            encounterKind = EnemyEncounterKind.Echo;
            return areaBoss;
        }

        if (regularPool.Count > 0)
        {
            return regularPool[UnityEngine.Random.Range(0, regularPool.Count)];
        }

        if (areaBoss != null && HasBossBeenCleared(areaBoss))
        {
            encounterKind = EnemyEncounterKind.Echo;
            return areaBoss;
        }

        return areaBoss;
    }

    private void ApplyEnemyConfig(EnemyConfig config, EnemyEncounterKind encounterKind)
    {
        float hpMultiplier = 1f;
        float atkMultiplier = 1f;
        float armorMultiplier = 1f;
        float penMultiplier = 1f;
        float speedMultiplier = 1f;
        float expMultiplier = 1f;
        float goldMultiplier = 1f;
        float lootMultiplier = 1f;

        if (encounterKind == EnemyEncounterKind.Echo)
        {
            hpMultiplier = Mathf.Clamp(config.echoHpMultiplier, 0.1f, 1f);
            atkMultiplier = Mathf.Clamp(config.echoAttackMultiplier, 0.1f, 1f);
            armorMultiplier = Mathf.Clamp(config.echoArmorMultiplier, 0.1f, 1f);
            penMultiplier = Mathf.Clamp(config.echoPenMultiplier, 0.1f, 1f);
            speedMultiplier = Mathf.Clamp(config.echoSpeedMultiplier, 0.1f, 1f);
            expMultiplier = Mathf.Clamp(config.echoExpMultiplier, 0.1f, 1f);
            goldMultiplier = Mathf.Clamp(config.echoGoldMultiplier, 0.1f, 1f);
            lootMultiplier = Mathf.Clamp(config.echoLootMultiplier, 0.05f, 1f);
        }

        EnemyLevel = config.level;
        EnemyMaxHP = Mathf.Max(1f, config.hp * hpMultiplier);
        EnemyATK = Mathf.Max(0.1f, config.atk * atkMultiplier);
        EnemyArmor = Mathf.Max(0f, config.armor * armorMultiplier);
        enemyArmorPen = Mathf.Max(0f, config.armorPenetration * penMultiplier);
        EnemySpeed = Mathf.Max(encounterKind == EnemyEncounterKind.Echo ? EchoDefaultSpeedFloor : 0.1f, config.speed * speedMultiplier);
        enemyCrit = config.critChance;
        enemyCritDmg = config.critDamage;
        enemyDouble = config.doubleAttackRate;
        enemyDodge = config.dodgeRate;
        enemyAcc = config.accuracy;
        enemyEffectResist = Mathf.Clamp01(config.effectResistance);
        enemyExpReward = Mathf.Max(1, Mathf.RoundToInt(config.expReward * expMultiplier));
        enemyMinGoldReward = Mathf.Max(1, Mathf.RoundToInt(config.minGoldReward * goldMultiplier));
        enemyMaxGoldReward = Mathf.Max(enemyMinGoldReward, Mathf.RoundToInt(config.maxGoldReward * goldMultiplier));

        ConfigureBossRuntime(config, encounterKind, expMultiplier, goldMultiplier, lootMultiplier);
    }

    private void ConfigureBossRuntime(EnemyConfig config, EnemyEncounterKind encounterKind, float expMultiplier, float goldMultiplier, float lootMultiplier)
    {
        bossRuntime.Reset();
        if (config == null || encounterKind == EnemyEncounterKind.Normal || !IsBoss(config)) return;

        bossRuntime.sourceConfig = config;
        bossRuntime.bossId = GetBossId(config);
        bossRuntime.encounterKind = encounterKind;
        bossRuntime.displayName = encounterKind == EnemyEncounterKind.Echo && !string.IsNullOrWhiteSpace(config.echoName)
            ? config.echoName.Trim()
            : config.enemyName;
        bossRuntime.rewardExpMultiplier = expMultiplier;
        bossRuntime.rewardGoldMultiplier = goldMultiplier;
        bossRuntime.rewardLootMultiplier = lootMultiplier;
        bossRuntime.guardCooldownTimer = GateCaptainGuardCooldown;
        bossRuntime.passiveTimer = 0f;
        bossRuntime.secondaryPassiveTimer = 0f;
        bossRuntime.phaseTimer = 0f;
        bossRuntime.guardCharges = encounterKind == EnemyEncounterKind.Echo ? 0 : 1;
    }

    private string GetBossId(EnemyConfig config)
    {
        if (config == null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(config.bossId)) return config.bossId.Trim();
        return string.IsNullOrWhiteSpace(config.enemyName) ? string.Empty : config.enemyName.Trim();
    }

    private bool HasBossBeenCleared(EnemyConfig config)
    {
        string bossId = GetBossId(config);
        return !string.IsNullOrWhiteSpace(bossId) && clearedBossIds.Contains(bossId);
    }

    private void MarkBossCleared(EnemyConfig config)
    {
        string bossId = GetBossId(config);
        if (string.IsNullOrWhiteSpace(bossId)) return;
        clearedBossIds.Add(bossId);
    }

    public bool IsBossCleared(EnemyConfig config) => HasBossBeenCleared(config);

    public List<string> GetSavedClearedBossIds()
    {
        return new List<string>(clearedBossIds);
    }

    public bool IsCurrentBossEncounter() => bossRuntime.encounterKind == EnemyEncounterKind.Boss && bossRuntime.sourceConfig != null;
    public bool IsCurrentEchoEncounter() => bossRuntime.encounterKind == EnemyEncounterKind.Echo && bossRuntime.sourceConfig != null;

    public string GetCurrentEnemyDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(bossRuntime.displayName)) return bossRuntime.displayName;
        if (CurrentEnemyConfig != null && !string.IsNullOrWhiteSpace(CurrentEnemyConfig.enemyName)) return CurrentEnemyConfig.enemyName.Trim();
        return "Enemy";
    }

    public string GetCurrentEnemyTheme()
    {
        if (bossRuntime.sourceConfig == null || string.IsNullOrWhiteSpace(bossRuntime.sourceConfig.bossTheme)) return string.Empty;
        return bossRuntime.sourceConfig.bossTheme.Trim();
    }

    public string GetCurrentEnemyPassiveName()
    {
        if (bossRuntime.sourceConfig == null || string.IsNullOrWhiteSpace(bossRuntime.sourceConfig.bossPassiveName)) return string.Empty;
        return bossRuntime.sourceConfig.bossPassiveName.Trim();
    }

    public string GetCurrentEnemyPassiveDescription()
    {
        if (bossRuntime.sourceConfig == null || string.IsNullOrWhiteSpace(bossRuntime.sourceConfig.bossPassiveDescription)) return string.Empty;
        return bossRuntime.sourceConfig.bossPassiveDescription.Trim();
    }

    public BossSkillDefinition[] GetCurrentEnemyBossSkills()
    {
        return bossRuntime.sourceConfig != null ? bossRuntime.sourceConfig.bossSkills : null;
    }

    public string GetBossFirstClearRewardSummary(EnemyConfig config)
    {
        if (config == null || !IsBoss(config)) return string.Empty;

        List<string> parts = new List<string>();
        if (config.firstClearGoldBonus > 0) parts.Add($"+{config.firstClearGoldBonus} Gold");
        if (config.firstClearRewardItems != null)
        {
            foreach (ItemConfig item in config.firstClearRewardItems)
            {
                if (item != null && !string.IsNullOrWhiteSpace(item.itemName)) parts.Add(item.itemName.Trim());
            }
        }

        return string.Join(" | ", parts);
    }

    private float GetCurrentRewardGoldMultiplier() => bossRuntime.rewardGoldMultiplier;
    private float GetCurrentRewardExpMultiplier() => bossRuntime.rewardExpMultiplier;
    private float GetCurrentRewardLootMultiplier() => bossRuntime.rewardLootMultiplier;

    private float GetEffectiveEnemyAttack()
    {
        float attack = EnemyATK;
        if (bossRuntime.sourceConfig == null) return attack;

        switch (bossRuntime.sourceConfig.bossArchetype)
        {
            case BossArchetype.Bear:
                if (EnemyMaxHP > 0f && EnemyHP <= EnemyMaxHP * BearEnrageHealthThreshold) attack *= BearEnrageAttackMultiplier;
                break;
            case BossArchetype.DarkKing:
                if (bossRuntime.phaseTwoTriggered) attack *= 1.12f;
                if (bossRuntime.phaseThreeTriggered) attack *= 1.18f;
                break;
        }

        return attack;
    }

    private float GetEffectiveEnemyArmorPenetration()
    {
        float pen = enemyArmorPen;
        if (bossRuntime.sourceConfig == null) return pen;

        switch (bossRuntime.sourceConfig.bossArchetype)
        {
            case BossArchetype.GateCaptain:
                if (bossRuntime.onHitBonusActive) pen += 0.6f;
                break;
            case BossArchetype.TideSovereign:
                if (bossRuntime.onHitBonusActive) pen += 1.25f;
                break;
            case BossArchetype.GraveMatron:
                if (bossRuntime.onHitBonusActive) pen += 1.75f;
                break;
            case BossArchetype.DarkKing:
                if (bossRuntime.onHitBonusActive) pen += 2f;
                break;
            case BossArchetype.DarkKnight:
                if (bossRuntime.onHitBonusActive) pen += 1.5f;
                break;
        }

        return pen;
    }

    private void ApplyDefaultEnemyOnHitEffect()
    {
        if (CurrentEnemyConfig != null &&
            CurrentEnemyConfig.onHitEffect != StatusEffectType.None &&
            UnityEngine.Random.value <= GetStatusApplyChance(CurrentEnemyConfig.effectChance, GetEffectivePlayerEffectResistance()))
        {
            StatusEffectType effect = CurrentEnemyConfig.onHitEffect;
            AddOrRefreshPlayerStatus(effect, CurrentEnemyConfig.effectDuration > 0 ? CurrentEnemyConfig.effectDuration : 3f);
            logEnemyAction($"Inflicted {effect}!");
        }
    }

    private List<string> ApplyFirstClearBossRewards(EnemyConfig config, out bool firstClearApplied)
    {
        firstClearApplied = false;
        List<string> feedback = new List<string>();
        if (config == null || !IsBoss(config)) return feedback;

        string bossId = GetBossId(config);
        if (string.IsNullOrWhiteSpace(bossId) || clearedBossIds.Contains(bossId)) return feedback;

        MarkBossCleared(config);
        firstClearApplied = true;
        feedback.Add($"<color=#7A4A00>First clear: {GetCurrentEnemyDisplayName()}</color>");

        if (config.firstClearGoldBonus > 0)
        {
            AddCoins(config.firstClearGoldBonus);
            logPlayerAction($"First clear reward: +{config.firstClearGoldBonus} Gold");
            feedback.Add($"First clear gold: <color=#7A4A00>+{config.firstClearGoldBonus}</color>");
        }

        if (config.firstClearRewardItems != null)
        {
            foreach (ItemConfig rewardItem in config.firstClearRewardItems)
            {
                if (rewardItem == null) continue;
                EquipmentItem reward = EquipmentItem.FromConfig(rewardItem);
                onLootDrop?.Invoke(reward);
                RecordRareDrop(reward.config);
                logPlayerAction($"First clear reward: {GameSceneUIStyler.ColorizeItemName(reward)}");
                feedback.Add($"First clear item: {GameSceneUIStyler.ColorizeItemName(reward)}");
            }
        }

        string unlockText = string.IsNullOrWhiteSpace(config.firstClearUnlockText)
            ? $"Boss cleared: {config.enemyName}"
            : config.firstClearUnlockText.Trim();
        RecordRunUnlock(unlockText);
        return feedback;
    }

    private void TickBossRuntime(float deltaTime)
    {
        if (deltaTime <= 0f || bossRuntime.sourceConfig == null || EnemyHP <= 0f) return;

        for (int i = 0; i < bossRuntime.skillCooldowns.Length; i++)
        {
            if (bossRuntime.skillCooldowns[i] > 0f) bossRuntime.skillCooldowns[i] = Mathf.Max(0f, bossRuntime.skillCooldowns[i] - deltaTime);
        }

        if (bossRuntime.guardCooldownTimer > 0f) bossRuntime.guardCooldownTimer = Mathf.Max(0f, bossRuntime.guardCooldownTimer - deltaTime);
        if (bossRuntime.webZoneTimer > 0f) bossRuntime.webZoneTimer = Mathf.Max(0f, bossRuntime.webZoneTimer - deltaTime);
        if (bossRuntime.passiveTimer > 0f) bossRuntime.passiveTimer = Mathf.Max(0f, bossRuntime.passiveTimer - deltaTime);
        if (bossRuntime.secondaryPassiveTimer > 0f) bossRuntime.secondaryPassiveTimer = Mathf.Max(0f, bossRuntime.secondaryPassiveTimer - deltaTime);
        if (bossRuntime.phaseTimer > 0f) bossRuntime.phaseTimer = Mathf.Max(0f, bossRuntime.phaseTimer - deltaTime);

        switch (bossRuntime.sourceConfig.bossArchetype)
        {
            case BossArchetype.GateCaptain:
                if (bossRuntime.guardCharges <= 0 && bossRuntime.guardCooldownTimer <= 0f)
                {
                    bossRuntime.guardCharges = 1;
                    bossRuntime.guardCooldownTimer = GateCaptainGuardCooldown * (IsCurrentEchoEncounter() ? 1.2f : 1f);
                    logEnemyAction($"{GetCurrentEnemyDisplayName()} raises a bulwark.");
                }
                break;

            case BossArchetype.TideSovereign:
                if (enemyWeaponEffects.Count > 0 && bossRuntime.passiveTimer <= 0f)
                {
                    ClearEnemyWeaponEffects();
                    bossRuntime.passiveTimer = TideVeilCleanseCooldown * (IsCurrentEchoEncounter() ? 1.2f : 1f);
                    logEnemyAction($"{GetCurrentEnemyDisplayName()} washes away the debuff.");
                }
                break;

            case BossArchetype.FireDragon:
                if (bossRuntime.passiveTimer <= 0f)
                {
                    float burnDamage = NormalizeDamage(GetEffectivePlayerMaxHP() * DragonBurnFieldDamagePercent);
                    lastPlayerDeathCause = $"{GetCurrentEnemyDisplayName()} burn field";
                    PlayerHP = ApplyWholeDamage(PlayerHP, burnDamage);
                    bossRuntime.passiveTimer = DragonBurnFieldTickInterval * (IsCurrentEchoEncounter() ? 1.35f : 1f);
                    logEnemyAction("Burning ground scorches you.");
                    updateHudBars();
                }
                break;

            case BossArchetype.GraveMatron:
                if (HasAnyPlayerStatus() && bossRuntime.passiveTimer <= 0f)
                {
                    float healAmount = Mathf.Max(8f, EnemyMaxHP * GraveMatronHealPercent);
                    EnemyHP = Mathf.Min(EnemyMaxHP, EnemyHP + healAmount);
                    bossRuntime.passiveTimer = 7.5f * (IsCurrentEchoEncounter() ? 1.2f : 1f);
                    logEnemyAction($"{GetCurrentEnemyDisplayName()} drinks from the death mist.");
                    updateHudBars();
                }
                break;

            case BossArchetype.DarkKing:
                if (!bossRuntime.phaseTwoTriggered && EnemyMaxHP > 0f && EnemyHP <= EnemyMaxHP * DarkKingPhaseOneThreshold)
                {
                    TriggerDarkKingPhaseShift(2);
                }
                else if (!bossRuntime.phaseThreeTriggered && EnemyMaxHP > 0f && EnemyHP <= EnemyMaxHP * DarkKingPhaseTwoThreshold)
                {
                    TriggerDarkKingPhaseShift(3);
                }
                break;

            case BossArchetype.DarkKnight:
                if (bossRuntime.guardCharges <= 0 && bossRuntime.guardCooldownTimer <= 0f)
                {
                    bossRuntime.guardCharges = 1;
                    bossRuntime.guardCooldownTimer = DarkKnightBarrierCooldown * (IsCurrentEchoEncounter() ? 1.15f : 1f);
                    logEnemyAction($"{GetCurrentEnemyDisplayName()} forms a shadow barrier.");
                }
                break;
        }
    }

    private void TriggerDarkKingPhaseShift(int phase)
    {
        if (phase <= 1 || bossRuntime.sourceConfig == null) return;

        if (phase == 2) bossRuntime.phaseTwoTriggered = true;
        if (phase == 3)
        {
            bossRuntime.phaseTwoTriggered = true;
            bossRuntime.phaseThreeTriggered = true;
        }

        ClearEnemyWeaponEffects();
        float healAmount = EnemyMaxHP * DarkKingPhaseHealPercent;
        EnemyHP = Mathf.Min(EnemyMaxHP, EnemyHP + healAmount);
        bossRuntime.phaseTimer = 4f;
        logEnemyAction($"{GetCurrentEnemyDisplayName()} enters Phase {phase}!");
        updateHudBars();
    }

    private BossSkillDefinition GetBossSkill(int index)
    {
        BossSkillDefinition[] skills = bossRuntime.sourceConfig != null ? bossRuntime.sourceConfig.bossSkills : null;
        if (skills == null || index < 0 || index >= skills.Length) return null;
        return skills[index];
    }

    private bool TryArmBossSkill(int index, float chanceMultiplier = 1f)
    {
        BossSkillDefinition skill = GetBossSkill(index);
        if (skill == null) return false;
        if (index < 0 || index >= bossRuntime.skillCooldowns.Length) return false;
        if (bossRuntime.skillCooldowns[index] > 0f) return false;

        float triggerChance = Mathf.Clamp01(skill.triggerChance * chanceMultiplier * (IsCurrentEchoEncounter() ? 0.85f : 1f));
        if (UnityEngine.Random.value > triggerChance) return false;

        bossRuntime.skillCooldowns[index] = Mathf.Max(0.5f, skill.cooldown * (IsCurrentEchoEncounter() ? 1.15f : 1f));
        return true;
    }

    private bool TrySelectBossSkill(out int bossSkillIndex)
    {
        bossSkillIndex = -1;
        if (bossRuntime.sourceConfig == null) return false;

        switch (bossRuntime.sourceConfig.bossArchetype)
        {
            case BossArchetype.GateCaptain:
                if (TryArmBossSkill(0, 1f)) { bossSkillIndex = 0; return true; }
                if (TryArmBossSkill(1, 0.85f)) { bossSkillIndex = 1; return true; }
                break;

            case BossArchetype.Bear:
                if (TryArmBossSkill(0, EnemyHP <= EnemyMaxHP * 0.65f ? 1.1f : 0.8f)) { bossSkillIndex = 0; return true; }
                if (TryArmBossSkill(1, 0.9f)) { bossSkillIndex = 1; return true; }
                break;

            case BossArchetype.SpiderQueen:
                if (bossRuntime.webZoneTimer <= 0f && TryArmBossSkill(0, 0.9f)) { bossSkillIndex = 0; return true; }
                if (TryArmBossSkill(1, 1f)) { bossSkillIndex = 1; return true; }
                if (TryArmBossSkill(2, 0.8f)) { bossSkillIndex = 2; return true; }
                break;

            case BossArchetype.TideSovereign:
                if (!HasAnyPlayerStatus() && TryArmBossSkill(0, 0.9f)) { bossSkillIndex = 0; return true; }
                if (TryArmBossSkill(1, 1f)) { bossSkillIndex = 1; return true; }
                if (TryArmBossSkill(2, 0.7f)) { bossSkillIndex = 2; return true; }
                break;

            case BossArchetype.FireDragon:
                if (TryArmBossSkill(0, 1f)) { bossSkillIndex = 0; return true; }
                if (TryArmBossSkill(1, 0.75f)) { bossSkillIndex = 1; return true; }
                break;

            case BossArchetype.GraveMatron:
                if (TryArmBossSkill(0, 0.9f)) { bossSkillIndex = 0; return true; }
                if (TryArmBossSkill(1, 0.85f)) { bossSkillIndex = 1; return true; }
                if (TryArmBossSkill(2, 0.7f)) { bossSkillIndex = 2; return true; }
                break;

            case BossArchetype.DarkKing:
                if (bossRuntime.phaseThreeTriggered && TryArmBossSkill(2, 1.15f)) { bossSkillIndex = 2; return true; }
                if (TryArmBossSkill(1, bossRuntime.phaseTwoTriggered ? 1.05f : 0.8f)) { bossSkillIndex = 1; return true; }
                if (TryArmBossSkill(0, 0.95f)) { bossSkillIndex = 0; return true; }
                break;

            case BossArchetype.DarkKnight:
                if (TryArmBossSkill(1, EnemyMaxHP > 0f && EnemyHP <= EnemyMaxHP * DarkKnightLowHpThreshold ? 1.15f : 0.85f)) { bossSkillIndex = 1; return true; }
                if (TryArmBossSkill(0, 0.95f)) { bossSkillIndex = 0; return true; }
                if (TryArmBossSkill(2, 0.65f)) { bossSkillIndex = 2; return true; }
                break;
        }

        return false;
    }

    private IEnumerator ExecuteBossSkill(int bossSkillIndex, string enemyName, float accuracy)
    {
        BossSkillDefinition skill = GetBossSkill(bossSkillIndex);
        if (skill == null)
        {
            yield return PerformDefaultEnemyAttack(enemyName, accuracy);
            yield break;
        }

        switch (bossRuntime.sourceConfig.bossArchetype)
        {
            case BossArchetype.GateCaptain:
                if (bossSkillIndex == 0) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.45f, 0.8f, 1, () => ApplyPlayerStatus(StatusEffectType.Stun, GateCaptainShieldRushStunDuration, "Shield Rush"));
                else yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.05f, 0.4f, 2, () => ApplyPlayerStatus(StatusEffectType.Bleed, 3.5f, "Commanding Slash"));
                break;

            case BossArchetype.Bear:
                if (bossSkillIndex == 0) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.5f, 0.6f, 1, () => ApplyPlayerStatus(StatusEffectType.Bleed, 4f, "Charge"));
                else yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 0.92f, 0.3f, 2, () => ApplyPlayerStatus(StatusEffectType.Bleed, 2.5f, "Maul"));
                break;

            case BossArchetype.SpiderQueen:
                if (bossSkillIndex == 0)
                {
                    logEnemyAction($"{enemyName} uses {skill.skillName}!");
                    bossRuntime.webZoneTimer = SpiderWebZoneDuration * (IsCurrentEchoEncounter() ? 0.75f : 1f);
                    updateUi("The arena is covered in webs.");
                    yield return new WaitForSeconds(0.2f);
                }
                else if (bossSkillIndex == 1) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.15f, 0.5f, 1, () => ApplyPlayerStatus(StatusEffectType.Poison, SpiderQueenPoisonDuration, "Poison Burst"));
                else yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 0.9f, 0.4f, 1, () => ApplyPlayerStatus(StatusEffectType.Stun, 2.2f, "Cocoon Snare"));
                break;

            case BossArchetype.TideSovereign:
                if (bossSkillIndex == 0)
                {
                    logEnemyAction($"{enemyName} uses {skill.skillName}!");
                    ApplyPlayerStatus(StatusEffectType.Blind, 3f, skill.skillName);
                    yield return new WaitForSeconds(0.2f);
                }
                else if (bossSkillIndex == 1) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.55f, 1.4f, 1, null);
                else yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 0.85f, 0.6f, 2, () => ApplyPlayerStatus(StatusEffectType.Bleed, 3f, skill.skillName));
                break;

            case BossArchetype.FireDragon:
                if (bossSkillIndex == 0) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.3f, 1.1f, 1, () => ApplyPlayerStatus(StatusEffectType.Burn, 6f, "Fire Breath"));
                else yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.5f, 0.8f, 1, () => ApplyPlayerStatus(StatusEffectType.Stun, 1.6f, "Wing Slam"));
                break;

            case BossArchetype.GraveMatron:
                if (bossSkillIndex == 0) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.35f, 1.9f, 1, null);
                else if (bossSkillIndex == 1) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 0.95f, 0.7f, 1, () => { ApplyPlayerStatus(StatusEffectType.Blind, 3f, skill.skillName); ApplyPlayerStatus(StatusEffectType.Bleed, 3f, skill.skillName); });
                else
                {
                    logEnemyAction($"{enemyName} uses {skill.skillName}!");
                    ApplyPlayerStatus(UnityEngine.Random.value < 0.5f ? StatusEffectType.Poison : StatusEffectType.Stun, 2.5f, skill.skillName);
                    yield return new WaitForSeconds(0.2f);
                }
                break;

            case BossArchetype.DarkKing:
                if (bossSkillIndex == 0) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 0.82f, 0.8f, 3, null);
                else if (bossSkillIndex == 1)
                {
                    logEnemyAction($"{enemyName} uses {skill.skillName}!");
                    ApplyPlayerStatus(StatusEffectType.Blind, 2.5f, skill.skillName);
                    ApplyPlayerStatus(UnityEngine.Random.value < 0.5f ? StatusEffectType.Burn : StatusEffectType.Poison, 4f, skill.skillName);
                    yield return new WaitForSeconds(0.25f);
                }
                else yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.7f, 2.2f, 1, () => ApplyPlayerStatus(StatusEffectType.Bleed, 4f, skill.skillName));
                break;

            case BossArchetype.DarkKnight:
                if (bossSkillIndex == 0) yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.18f, 1.1f, 2, () => ApplyPlayerStatus(StatusEffectType.Bleed, 3.5f, skill.skillName));
                else if (bossSkillIndex == 1)
                {
                    logEnemyAction($"{enemyName} uses {skill.skillName}!");
                    ApplyPlayerStatus(StatusEffectType.Blind, 2.8f, skill.skillName);
                    ApplyPlayerStatus(StatusEffectType.Stun, 1.2f, skill.skillName);
                    bossRuntime.onHitBonusActive = true;
                    yield return new WaitForSeconds(0.25f);
                }
                else yield return ExecuteBossAttackSequence(enemyName, skill.skillName, accuracy, 1.45f, 1.6f, 1, () => ApplyPlayerStatus(StatusEffectType.Bleed, 4f, skill.skillName));
                break;

            default:
                yield return PerformDefaultEnemyAttack(enemyName, accuracy);
                break;
        }
    }

    private IEnumerator ExecuteBossAttackSequence(string enemyName, string skillName, float accuracy, float attackMultiplier, float bonusArmorPen, int hitCount, Action extraOnHit)
    {
        string resolvedSkillName = string.IsNullOrWhiteSpace(skillName) ? "Boss Skill" : skillName.Trim();
        logEnemyAction($"{enemyName} uses {resolvedSkillName}!");

        for (int hitIndex = 0; hitIndex < Mathf.Max(1, hitCount); hitIndex++)
        {
            yield return PerformHit(enemyName, GetEffectiveEnemyAttack() * attackMultiplier, GetEffectiveEnemyArmorPenetration() + bonusArmorPen, GetEffectiveEnemyCritChance(), GetEffectiveEnemyCritDamage(), 0f, 0f, accuracy, GetEffectivePlayerArmor(), playerDodge + skDodge,
            d => {
                lastPlayerDeathCause = $"{enemyName} - {resolvedSkillName}";
                PlayerHP = ApplyWholeDamage(PlayerHP, d);
                TryTriggerTankerReflect(d);
            }, triggerPlayerHit, false,
            () => {
                ApplyDefaultEnemyOnHitEffect();
                extraOnHit?.Invoke();
            }, logEnemyAction, ModifyEnemyHitDamage, null, () => { TryTriggerRangerCounter(); TryPrepareRangerEvasiveShot(); });

            if (hitIndex < hitCount - 1) yield return new WaitForSeconds(0.12f);
        }
    }

    private IEnumerator PerformDefaultEnemyAttack(string enemyName, float accuracy)
    {
        yield return PerformHit(enemyName, GetEffectiveEnemyAttack(), GetEffectiveEnemyArmorPenetration(), GetEffectiveEnemyCritChance(), GetEffectiveEnemyCritDamage(), GetEffectiveEnemyDoubleChance(), GetEffectiveEnemyComboBonus(), accuracy, GetEffectivePlayerArmor(), playerDodge + skDodge,
        d => {
            lastPlayerDeathCause = $"{enemyName} attack";
            PlayerHP = ApplyWholeDamage(PlayerHP, d);
            TryTriggerTankerReflect(d);
        }, triggerPlayerHit, false,
        () => {
            ApplyDefaultEnemyOnHitEffect();
        }, logEnemyAction, ModifyEnemyHitDamage, null, () => { TryTriggerRangerCounter(); TryPrepareRangerEvasiveShot(); });
    }

    private void ApplyPlayerStatus(StatusEffectType effect, float duration, string source)
    {
        if (effect == StatusEffectType.None) return;

        AddOrRefreshPlayerStatus(effect, duration);
        string sourceLabel = string.IsNullOrWhiteSpace(source) ? effect.ToString() : source.Trim();
        logEnemyAction($"{sourceLabel} inflicted {effect}.");
    }

    private void SpawnEnemy() 
    { 
        GameAreaDefinition def = GetCurrentAreaDefinition(); 
        bossRuntime.Reset();

        if (!def.hasEnemies)
        {
            CurrentEnemyConfig = null;
            EnemyLevel = 0;
            EnemyMaxHP = 0f;
            EnemyHP = 0f;
            EnemyATK = 0f;
            EnemyArmor = 0f;
            EnemySpeed = 0f;
            enemyArmorPen = 0f;
            enemyEffectResist = 0f;
            return;
        }

        EnemyConfig selectedEnemy = SelectEnemyForArea(def, out EnemyEncounterKind encounterKind);
        CurrentEnemyConfig = selectedEnemy;
        if (CurrentEnemyConfig == null)
        {
            ClearEnemyTransientState();
            EnemyLevel = 0;
            EnemyMaxHP = 0f;
            EnemyHP = 0f;
            return;
        }

        ApplyEnemyConfig(CurrentEnemyConfig, encounterKind);
        EnemyHP = EnemyMaxHP; 
    }
    
    public bool UseConsumable(EquipmentItem i) { 
        if (i?.config == null) return false; 
        if (i.config.category != ItemCategory.Consumable) {
            updateUi($"{GameSceneUIStyler.ColorizeItemName(i)} cannot be used.");
            return false;
        }

        if (ConsumableCooldownTimer > 0) {
            updateUi($"<color=#7A0000>Item on cooldown! ({GameTextFormatter.FormatSeconds(ConsumableCooldownTimer)})</color>"); // --- SỬA Ở ĐÂY ---
            return false; 
        }

        if (i.config.effectType == ConsumableEffect.None) {
            updateUi($"{GameSceneUIStyler.ColorizeItemName(i)} has no usable effect.");
            return false;
        }

        if (i.config.effectType == ConsumableEffect.HealHP) { 
            if (i.config.effectAmount <= 0f) {
                updateUi($"{GameSceneUIStyler.ColorizeItemName(i)} has no healing value.");
                return false;
            }

            float maxHp = GetEffectivePlayerMaxHP();
            if (PlayerHP >= maxHp) {
                updateUi("HP is already full.");
                return false;
            }

            float previousHp = PlayerHP;
            PlayerHP = Mathf.Min(maxHp, PlayerHP + i.config.effectAmount); 
            logPlayerAction($"Healed {GameTextFormatter.FormatWholeNonZero(PlayerHP - previousHp)} HP!");
        } 
        else { 
            if (i.config.effectAmount <= 0f || i.config.effectDuration <= 0f) {
                updateUi($"{GameSceneUIStyler.ColorizeItemName(i)} has invalid buff values.");
                return false;
            }

            ActivePlayerBuff = i.config.effectType; 
            BuffTimer = i.config.effectDuration; 
            activeBuffAtk = i.config.effectType == ConsumableEffect.BuffAttack ? i.config.effectAmount : 0; 
            activeBuffSpd = i.config.effectType == ConsumableEffect.BuffSpeed ? i.config.effectAmount : 0; 
            activeBuffMaxHp = i.config.effectType == ConsumableEffect.BuffMaxHP ? i.config.effectAmount : 0; 
            if (activeBuffMaxHp > 0) PlayerHP += activeBuffMaxHp; 
            logPlayerAction($"Buff {i.config.effectType} active!"); 
        } 
        
        ConsumableCooldownTimer = ConsumableCooldownDuration; 
        updateHudBars(); 
        return true; 
    }
    
    public void TravelToArea(int index, string m, bool restoreHpAtBase = true) { 
        CurrentAreaIndex = index; 
        UpdateDeepestAreaReached(index);
        setAreaButtonStates(CurrentAreaIndex); 
        GameAreaDefinition def = GetCurrentAreaDefinition();
        if (def.area == GameArea.Base) PlayerHP = Mathf.Clamp(PlayerHP, 0f, GetEffectivePlayerMaxHP()); 
        
        ClearPlayerStatuses();
        ClearEnemyWeaponEffects();
        enemyArmorPen = 0f; enemyEffectResist = 0f;
        ActivePlayerBuff = ConsumableEffect.None; BuffTimer = 0f; 
        ConsumableCooldownTimer = 0f; 
        rangerEvasiveShotReady = false;
        warriorSpoilsBuffTimer = 0f;
        bossRuntime.Reset();

        EnemySpawnTimer = 0f; SpawnEnemy(); PlayerCadenceNormalized = 0f; EnemyCadenceNormalized = 0f; updateUi(m); 
    }
    
    private void ReturnToBaseAfterDeath() { TravelToArea(0, "Died. Recovering at BASE.", false); }

    public void RevivePlayerAtBase(string message)
    {
        PlayerHP = Mathf.Min(GetEffectivePlayerMaxHP(), Mathf.Max(PlayerHP, 1f));
        PlayerCadenceNormalized = 0f;
        EnemyCadenceNormalized = 0f;
        ResetRunSummaryTracking();
        UpdateDeepestAreaReached(CurrentAreaIndex);
        updateUi(message);
        updateHudBars();
    }
    
    public bool IsAreaUnlocked(GameAreaDefinition def) {
        if (def.requiredPreviousAreaIndex < 0 || def.requiredPreviousAreaIndex >= areaDefinitions.Length) return true;
        var prevArea = areaDefinitions[def.requiredPreviousAreaIndex];
        int requiredKills = Mathf.Max(0, def.requiredKillsPerEnemyToUnlock);
        if (requiredKills > 0)
        {
            if (prevArea.possibleEnemies == null || prevArea.possibleEnemies.Length == 0) return true;

            HashSet<string> processedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var enemy in prevArea.possibleEnemies)
            {
                if (enemy == null || string.IsNullOrWhiteSpace(enemy.enemyName)) continue;
                string enemyName = enemy.enemyName.Trim();
                if (!processedNames.Add(enemyName)) continue;
                if (GetEnemyKillCount(enemyName) < requiredKills) return false;
            }
        }
        else if (def.requireAllUniqueEnemiesDefeated) {
            if (prevArea.possibleEnemies == null || prevArea.possibleEnemies.Length == 0) return true;
            foreach (var enemy in prevArea.possibleEnemies) {
                if (enemy == null || string.IsNullOrWhiteSpace(enemy.enemyName)) continue;
                if (!KilledUniqueEnemies.Contains(enemy.enemyName.Trim())) return false;
            }
        }
        return true;
    }

    public int GetUniqueKillsInArea(int areaIndex) {
        if (areaIndex < 0 || areaIndex >= areaDefinitions.Length) return 0;
        var area = areaDefinitions[areaIndex];
        if (area.possibleEnemies == null) return 0;
        int count = 0;
        foreach(var e in area.possibleEnemies) { if (e != null && !string.IsNullOrWhiteSpace(e.enemyName) && KilledUniqueEnemies.Contains(e.enemyName.Trim())) count++; }
        return count;
    }

    public int GetEnemyKillCount(string enemyName)
    {
        if (string.IsNullOrWhiteSpace(enemyName)) return 0;
        return enemyKillCounts.TryGetValue(enemyName.Trim(), out int killCount) ? killCount : 0;
    }

    public List<SaveManager.SavedEnemyKillCount> GetSavedEnemyKillCounts()
    {
        List<SaveManager.SavedEnemyKillCount> savedCounts = new List<SaveManager.SavedEnemyKillCount>();
        foreach (KeyValuePair<string, int> pair in enemyKillCounts)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value <= 0) continue;
            savedCounts.Add(new SaveManager.SavedEnemyKillCount { enemyName = pair.Key, killCount = pair.Value });
        }
        return savedCounts;
    }

    public List<SavedUnlockedSoulData> GetSavedUnlockedSoulIds()
    {
        List<SavedUnlockedSoulData> savedSoulIds = new List<SavedUnlockedSoulData>();
        foreach (string soulId in unlockedSoulIds)
        {
            if (string.IsNullOrWhiteSpace(soulId)) continue;
            savedSoulIds.Add(new SavedUnlockedSoulData { soulId = soulId });
        }

        return savedSoulIds;
    }

    public GameAreaDefinition GetCurrentAreaDefinition() { if (CurrentAreaIndex >= 0 && CurrentAreaIndex < areaDefinitions.Length) return areaDefinitions[CurrentAreaIndex]; return areaDefinitions[0]; }
    public GameAreaDefinition GetAreaDefinitionByIndex(int i) => (i >= 0 && i < areaDefinitions.Length) ? areaDefinitions[i] : null;
    public int GetAreaCount() => areaDefinitions.Length; 
    public string GetAreaDisplayNameByIndex(int i) => (i >= 0 && i < areaDefinitions.Length && areaDefinitions[i] != null) ? areaDefinitions[i].displayName : string.Empty;
    public bool HasUnlockedSoul(EnemyConfig enemy) => enemy != null && unlockedSoulIds.Contains(EnemySoulUtility.GetSoulId(enemy));

    public void AdjustPlayerHpAfterEquipmentChange(float p) { float r = Mathf.Clamp01(PlayerHP / Mathf.Max(1f, p)); PlayerHP = Mathf.Clamp(GetEffectivePlayerMaxHP() * r, 0.1f, GetEffectivePlayerMaxHP()); updateHudBars(); }
    public RunSummaryData GetCurrentRunSummarySnapshot()
    {
        RunSummaryData snapshot = new RunSummaryData
        {
            className = currentRunSummary.className,
            deepestAreaIndex = currentRunSummary.deepestAreaIndex,
            deepestAreaName = currentRunSummary.deepestAreaName,
            enemiesKilled = currentRunSummary.enemiesKilled,
            bossesDefeated = currentRunSummary.bossesDefeated,
            goldEarned = currentRunSummary.goldEarned,
            deathCause = currentRunSummary.deathCause
        };

        snapshot.bossNames = new List<string>(currentRunSummary.bossNames);
        snapshot.unlocks = new List<string>(currentRunSummary.unlocks);
        snapshot.rareDrops = new List<NamedCountEntry>();
        foreach (NamedCountEntry entry in currentRunSummary.rareDrops)
        {
            if (entry == null) continue;
            snapshot.rareDrops.Add(new NamedCountEntry { name = entry.name, count = entry.count });
        }

        return snapshot;
    }

    public void AddCoins(int a)
    {
        Coins += a;
        if (a > 0) currentRunSummary.goldEarned += a;
    }

    public bool TrySpendCoins(int a) { if (Coins < a) return false; Coins -= a; return true; }
    
    public List<string> ProcessEnemyLootDrop() { 
        List<string> feedback = new List<string>();
        int c = UnityEngine.Random.Range(enemyMinGoldReward, enemyMaxGoldReward + 1); 
        c = Mathf.Max(1, Mathf.RoundToInt(c * GetCurrentRewardGoldMultiplier()));
        c = Mathf.Max(1, Mathf.RoundToInt(c * GetSpecialGoldRewardMultiplier()));
        AddCoins(c); 
        feedback.Add($"<color=#7A4A00>+{c} Gold</color>");
        List<string> droppedItems = new List<string>();
        if (CurrentEnemyConfig?.lootTable != null) {
            foreach (var l in CurrentEnemyConfig.lootTable) {
                if (l == null || l.item == null) continue;
                float adjustedDropChance = Mathf.Clamp01(l.dropChance * ItemDropChanceMultiplier * GetCurrentRewardLootMultiplier());
                if (UnityEngine.Random.value <= adjustedDropChance) { 
                    var d = EquipmentItem.FromConfig(l.item); 
                    onLootDrop?.Invoke(d);
                    RecordRareDrop(d.config);
                    droppedItems.Add(GameSceneUIStyler.ColorizeItemName(d)); 
                } 
            }
        }
        feedback.Add(droppedItems.Count > 0 ? $"Loot: {string.Join(", ", droppedItems)}" : "Loot: no item");
        return feedback;
    }

    private void TryApplySocketedSoulEffect()
    {
        WeaponEffect soulEffect = getEquippedSoulWeaponEffect != null ? getEquippedSoulWeaponEffect() : WeaponEffect.None;
        float soulEffectChance = getEquippedSoulEffectChance != null ? getEquippedSoulEffectChance() : 0f;
        float soulEffectMagnitude = getEquippedSoulEffectMagnitude != null ? getEquippedSoulEffectMagnitude() : 0f;
        if (soulEffect == WeaponEffect.None || soulEffectChance <= 0f) return;
        if (UnityEngine.Random.value > GetStatusApplyChance(soulEffectChance, enemyEffectResist)) return;

        AddOrRefreshEnemyWeaponEffect(soulEffect, GetWeaponEffectDuration(soulEffect, soulEffectMagnitude), soulEffectMagnitude);
        logPlayerAction($"Soul inflicted {soulEffect}!");
        if (soulEffect == WeaponEffect.Execute && EnemyHP < EnemyMaxHP * (soulEffectMagnitude > 0f ? soulEffectMagnitude : 0.1f))
        {
            EnemyHP = 0f;
            logPlayerAction("<color=#7A0000>EXECUTED!</color>");
        }
    }
    
    private int CalcExp() => Mathf.Max(1, Mathf.RoundToInt(enemyExpReward * GetCurrentRewardExpMultiplier())); 

    private void ResetRunSummaryTracking()
    {
        currentRunSummary = new RunSummaryData
        {
            className = CurrentClass != null ? CurrentClass.className : string.Empty,
            deepestAreaIndex = Mathf.Clamp(CurrentAreaIndex, 0, Mathf.Max(0, areaDefinitions.Length - 1)),
            deepestAreaName = GetAreaDisplayNameByIndex(CurrentAreaIndex),
            deathCause = string.Empty
        };

        knownUnlockedAreasThisRun.Clear();
        recordedRunUnlocks.Clear();
        for (int i = 0; i < areaDefinitions.Length; i++)
        {
            GameAreaDefinition area = areaDefinitions[i];
            if (area != null && IsAreaUnlocked(area)) knownUnlockedAreasThisRun.Add(i);
        }

        lastPlayerDeathCause = "Fell in battle";
    }

    private void UpdateDeepestAreaReached(int areaIndex)
    {
        if (areaIndex < 0 || areaIndex >= areaDefinitions.Length) return;
        if (areaIndex >= currentRunSummary.deepestAreaIndex)
        {
            currentRunSummary.deepestAreaIndex = areaIndex;
            currentRunSummary.deepestAreaName = GetAreaDisplayNameByIndex(areaIndex);
        }
    }

    private List<string> RecordNewlyUnlockedAreas()
    {
        List<string> feedback = new List<string>();
        for (int i = 0; i < areaDefinitions.Length; i++)
        {
            if (knownUnlockedAreasThisRun.Contains(i)) continue;

            GameAreaDefinition area = areaDefinitions[i];
            if (area == null || !IsAreaUnlocked(area)) continue;

            knownUnlockedAreasThisRun.Add(i);
            string areaName = string.IsNullOrWhiteSpace(area.displayName) ? $"Area {i}" : area.displayName;
            RecordRunUnlock($"Area unlocked: {areaName}");
            logPlayerAction($"Unlocked area: {areaName}");
            feedback.Add($"<color=#0B5D1E>Area unlocked: {areaName}</color>");
        }

        return feedback;
    }

    private void RecordRunUnlock(string unlockText)
    {
        if (string.IsNullOrWhiteSpace(unlockText) || !recordedRunUnlocks.Add(unlockText)) return;
        currentRunSummary.unlocks.Add(unlockText);
    }

    private string BuildRewardFeedback(List<string> lines)
    {
        if (lines == null || lines.Count == 0) return string.Empty;

        List<string> cleanLines = new List<string>();
        for (int i = 0; i < lines.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(lines[i])) cleanLines.Add(lines[i].Trim());
        }

        return string.Join("\n", cleanLines);
    }

    private void RecordRareDrop(ItemConfig config)
    {
        if (config == null || config.rarity == ItemRarity.Common) return;

        NamedCountEntry existing = currentRunSummary.rareDrops.Find(entry => entry != null && string.Equals(entry.name, config.itemName, StringComparison.OrdinalIgnoreCase));
        if (existing != null) existing.count++;
        else currentRunSummary.rareDrops.Add(new NamedCountEntry { name = config.itemName, count = 1 });
    }

    private void FinalizeDeathSummary()
    {
        if (!string.IsNullOrWhiteSpace(currentRunSummary.deathCause)) return;
        currentRunSummary.deathCause = string.IsNullOrWhiteSpace(lastPlayerDeathCause) ? "Fell in battle" : lastPlayerDeathCause;
    }

    private string BuildStatusDeathCause(StatusEffectType effect, string sourceName)
    {
        string effectLabel = effect == StatusEffectType.None ? "Lingering damage" : effect.ToString();
        return string.IsNullOrWhiteSpace(sourceName) ? effectLabel : $"{effectLabel} from {sourceName}";
    }

    private string TryUnlockSoulReward(EnemyConfig config, int currentKillCount)
    {
        if (config == null) return string.Empty;

        string soulId = EnemySoulUtility.GetSoulId(config);
        if (string.IsNullOrWhiteSpace(soulId) || unlockedSoulIds.Contains(soulId)) return string.Empty;

        float unlockChance = EnemySoulUtility.GetUnlockChance(config, currentKillCount);
        if (unlockChance <= 0f || UnityEngine.Random.value > unlockChance) return string.Empty;

        unlockedSoulIds.Add(soulId);
        string soulName = EnemySoulUtility.Resolve(config).DisplayName;
        string unlockText = $"Soul awakened: {soulName}";
        RecordRunUnlock(unlockText);
        logPlayerAction(unlockText);
        return $"<color=#7A4A00>Soul awakened: {soulName}</color>";
    }

    private void MigrateLegacyGuaranteedSoulUnlocks()
    {
        foreach (EnemyConfig enemy in CollectKnownEnemyConfigs())
        {
            if (enemy == null || string.IsNullOrWhiteSpace(enemy.enemyName)) continue;
            if (GetEnemyKillCount(enemy.enemyName) < EnemySoulUtility.SoulUnlockKillRequirement) continue;
            unlockedSoulIds.Add(EnemySoulUtility.GetSoulId(enemy));
        }
    }

    private List<EnemyConfig> CollectKnownEnemyConfigs()
    {
        List<EnemyConfig> knownEnemies = new List<EnemyConfig>();
        HashSet<string> seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (areaDefinitions == null) return knownEnemies;

        for (int areaIndex = 0; areaIndex < areaDefinitions.Length; areaIndex++)
        {
            GameAreaDefinition area = areaDefinitions[areaIndex];
            if (area == null) continue;

            TryAddKnownEnemy(area.bossEnemy, knownEnemies, seenIds);
            if (area.possibleEnemies == null) continue;

            for (int i = 0; i < area.possibleEnemies.Length; i++)
            {
                TryAddKnownEnemy(area.possibleEnemies[i], knownEnemies, seenIds);
            }
        }

        return knownEnemies;
    }

    private void TryAddKnownEnemy(EnemyConfig enemy, List<EnemyConfig> knownEnemies, HashSet<string> seenIds)
    {
        if (enemy == null || knownEnemies == null || seenIds == null) return;
        string soulId = EnemySoulUtility.GetSoulId(enemy);
        if (string.IsNullOrWhiteSpace(soulId) || !seenIds.Add(soulId)) return;
        knownEnemies.Add(enemy);
    }

    private void ClearEnemyTransientState()
    {
        ClearEnemyWeaponEffects();
        enemyArmorPen = 0f;
        enemyEffectResist = 0f;
        bossRuntime.Reset();
    }

    private bool IsBoss(EnemyConfig config)
    {
        return config != null &&
               (config.isBoss || (!string.IsNullOrWhiteSpace(config.enemyName) && LegacyBossNames.Contains(config.enemyName.Trim())));
    }

    private void AddUniqueString(List<string> target, string value)
    {
        if (target == null || string.IsNullOrWhiteSpace(value)) return;
        if (!target.Exists(entry => string.Equals(entry, value.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            target.Add(value.Trim());
        }
    }

    private int GetExpToNextForLevel(int currentLevel)
    {
        int safeLevel = Mathf.Max(1, currentLevel);

        if (safeLevel <= 1) return 10;
        if (safeLevel <= 4) return 24 + (safeLevel - 1) * 10;
        if (safeLevel <= 9) return 54 + (safeLevel - 4) * 14;
        if (safeLevel <= 14) return 124 + (safeLevel - 9) * 18;

        int lateLevel = safeLevel - 14;
        return 214 + lateLevel * 34 + Mathf.RoundToInt(lateLevel * lateLevel * 2.5f);
    }

    private int GainExp(int e) 
    { 
        PlayerExp += e; 
        int levelUps = 0; 
        while (PlayerExp >= PlayerExpToNext) 
        { 
            PlayerExp -= PlayerExpToNext; 
            PlayerLevel++; 
            PlayerExpToNext = GetExpToNextForLevel(PlayerLevel);
            levelUps++; 
            if (PlayerLevel % 5 == 0) grantSkillTreePoints(1); 
        } 
        return levelUps; 
    }
}
