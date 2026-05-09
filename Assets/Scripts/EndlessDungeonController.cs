using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class EndlessDungeonController
{
    private const int Rows = 3;
    private const float BaseActionSeconds = 3.25f;
    private const float QuickTimeTriggerChance = 0.03f;
    private const float QuickTimeTriggerChanceFloorOne = 0.5f;
    private const float QuickTimeGoodStunDuration = 3f;
    private const float QuickTimePerfectStunDuration = 5f;
    private const int GroupedNodeIndexOffset = 10000;
    private const int GroupedBossRefIndex = 9999;

    private readonly GameSceneUIStyler.EndlessDungeonPanelRefs refs;
    private readonly Func<CharacterClassConfig[]> getClasses;
    private readonly Func<ItemConfig[]> getItems;
    private readonly Func<EnemyConfig[]> getEnemies;
    private readonly Func<EnemyConfig[]> getBosses;
    private readonly Func<EndlessBuffDefinition[]> getConfiguredBuffs;
    private readonly Func<CombatSkillCatalog> getSkillCatalog;
    private readonly Action<string, string, IReadOnlyList<ChoicePanelOption>, Action<int>> showChoicePanel;
    private readonly Action showRunPanel;
    private readonly Action showSavePanel;
    private readonly Action refreshSavePanel;
    private readonly BattleEffectHooks battleEffects;

    private readonly List<EndlessBuffDefinition> buffCatalog = new List<EndlessBuffDefinition>();
    private readonly List<EndlessRuntimeNode> nodes = new List<EndlessRuntimeNode>();
    private readonly List<EndlessRuntimeShopOffer> shopOffers = new List<EndlessRuntimeShopOffer>();
    private readonly List<EndlessBuffDefinition> pendingBuffChoices = new List<EndlessBuffDefinition>();
    private readonly List<CombatSkillDefinition> pendingSkillChoices = new List<CombatSkillDefinition>();
    private readonly List<EnemyConfig> pendingSoulChoices = new List<EnemyConfig>();
    private readonly Dictionary<string, int> buffStacks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<EquipmentSlot, ItemConfig> equippedItems = new Dictionary<EquipmentSlot, ItemConfig>();
    private readonly Dictionary<string, float> skillCooldowns = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
    private readonly List<ActiveEffect> playerStatusEffects = new List<ActiveEffect>();
    private readonly List<ActiveWeaponEffect> enemyWeaponEffects = new List<ActiveWeaponEffect>();
    private int routeColumnCount = 1;

    private EndlessDungeonSaveManager.SaveData saveData;
    private CharacterClassConfig currentClass;
    private CombatSkillDefinition gachaSkill;
    private EnemyConfig soulEnemy;
    private EnemyConfig currentEnemySource;
    private EndlessNodeType currentNodeType = EndlessNodeType.None;
    private BattleActionDrawerController functionDrawer;
    private int currentSlot = -1;
    private int activeNodeIndex = -1;
    private float playerHp;
    private float enemyHp;
    private float enemyMaxHp;
    private float enemyAttack;
    private float enemyArmor;
    private float playerActionTimer;
    private float enemyActionTimer;
    private float enemyStunTimer;
    private bool combatActive;
    private bool shopActive;

    public EndlessDungeonController(
        GameSceneUIStyler.EndlessDungeonPanelRefs refs,
        Func<CharacterClassConfig[]> getClasses,
        Func<ItemConfig[]> getItems,
        Func<EnemyConfig[]> getEnemies,
        Func<EnemyConfig[]> getBosses,
        Func<EndlessBuffDefinition[]> getConfiguredBuffs,
        Func<CombatSkillCatalog> getSkillCatalog,
        Action<string, string, IReadOnlyList<ChoicePanelOption>, Action<int>> showChoicePanel,
        Action showRunPanel,
        Action showSavePanel,
        Action refreshSavePanel,
        BattleEffectHooks battleEffects)
    {
        this.refs = refs;
        this.getClasses = getClasses;
        this.getItems = getItems;
        this.getEnemies = getEnemies;
        this.getBosses = getBosses;
        this.getConfiguredBuffs = getConfiguredBuffs;
        this.getSkillCatalog = getSkillCatalog;
        this.showChoicePanel = showChoicePanel;
        this.showRunPanel = showRunPanel;
        this.showSavePanel = showSavePanel;
        this.refreshSavePanel = refreshSavePanel;
        this.battleEffects = battleEffects ?? new BattleEffectHooks();
        RefreshBuffCatalog();
        ConfigureStaticUI();
    }

    public bool IsInRun => saveData != null && saveData.hasRun;

    public void BindRunButtons()
    {
        if (refs == null) return;

        EnsureNodeGroupRefs();
        BindButton(refs.exitButton, ExitToSavePanel);
        BindButton(refs.infoButton, RefreshBuildPanel);
        BindButton(refs.abandonButton, AbandonRun);

        functionDrawer = new BattleActionDrawerController(null, refs.functionDrawer, -1);
        functionDrawer.Initialize();
        if (refs.functionDrawer != null) BindButton(refs.functionDrawer.toggleButton, () => functionDrawer?.Toggle());

        if (refs.startNodeRef != null && refs.startNodeRef.button != null) refs.startNodeRef.button.interactable = false;
        BindGroupedNodeButtons();

        if (refs.shopRefs != null)
        {
            BindButton(refs.shopRefs.closeButton, CloseShopAndCompleteNode);
            if (refs.shopRefs.slots != null)
            {
                for (int i = 0; i < refs.shopRefs.slots.Length; i++)
                {
                    int index = i;
                    GameSceneUIStyler.EndlessShopSlotRefs slot = refs.shopRefs.slots[i];
                    if (slot != null && slot.buyButton != null) BindButton(slot.buyButton, () => BuyShopOffer(index));
                }
            }
        }
    }

    public void RefreshSavePanel(GameSceneUIStyler.SaveLoadRefs saveRefs)
    {
        if (saveRefs == null) return;

        int bestFloor = 0;
        for (int i = 0; i < 3; i++)
        {
            EndlessDungeonSaveManager.SaveData data = EndlessDungeonSaveManager.Load(i);
            bestFloor = Mathf.Max(bestFloor, data.highestFloor);
        }

        if (saveRefs.headerText != null) saveRefs.headerText.text = $"ENDLESS DUNGEON\nhighest floor reached: {bestFloor}";

        for (int i = 0; i < 3; i++)
        {
            EndlessDungeonSaveManager.SaveData data = EndlessDungeonSaveManager.Load(i);
            bool hasSave = data != null && data.hasRun;

            if (saveRefs.slotTexts != null && i < saveRefs.slotTexts.Length && saveRefs.slotTexts[i] != null)
            {
                saveRefs.slotTexts[i].text = hasSave
                    ? BuildSaveSlotText(i, data)
                    : $"Slot {i + 1}\n[ Empty ]\nHighest Floor: {Mathf.Max(0, data != null ? data.highestFloor : 0)}";
            }

            if (saveRefs.deleteButtons != null && i < saveRefs.deleteButtons.Length && saveRefs.deleteButtons[i] != null)
            {
                saveRefs.deleteButtons[i].gameObject.SetActive(EndlessDungeonSaveManager.Exists(i));
            }
        }
    }

    public void StartNewRun(int slot, CharacterClassConfig selectedClass, string playerName)
    {
        if (selectedClass == null) return;

        currentSlot = slot;
        currentClass = selectedClass;
        saveData = EndlessDungeonSaveManager.Load(slot);
        int previousBest = saveData != null ? Mathf.Max(0, saveData.highestFloor) : 0;
        saveData = new EndlessDungeonSaveManager.SaveData
        {
            slotIndex = slot,
            hasRun = true,
            activeRun = true,
            className = selectedClass.className,
            playerName = string.IsNullOrWhiteSpace(playerName) ? selectedClass.className : playerName.Trim(),
            currentFloor = 1,
            highestFloor = previousBest,
            gold = 0,
            currentHp = selectedClass.initialMaxHP,
            routeColumn = -1,
            routeRow = 1,
            routeSeed = UnityEngine.Random.Range(1, int.MaxValue)
        };

        ResetRuntimeLoadout();
        playerHp = GetPlayerMaxHp();
        saveData.currentHp = playerHp;
        GenerateRoute();
        Save();
        ShowRun();
        SetNotice("Choose a route.");
    }

    public void LoadRun(int slot)
    {
        currentSlot = slot;
        saveData = EndlessDungeonSaveManager.Load(slot);
        if (saveData == null || !saveData.hasRun) return;
        if (!saveData.activeRun)
        {
            refreshSavePanel?.Invoke();
            showSavePanel?.Invoke();
            return;
        }

        currentClass = FindClass(saveData.className);
        if (currentClass == null) currentClass = FirstClass();
        if (currentClass == null) return;

        RestoreRuntimeLoadout();
        playerHp = saveData.currentHp > 0f ? saveData.currentHp : GetPlayerMaxHp();
        GenerateRoute();
        ShowRun();
        SetNotice(saveData.activeRun ? "Continue the route." : "Run ended. Start a new run from the slot page.");
    }

    public void DeleteSlot(int slot)
    {
        EndlessDungeonSaveManager.Delete(slot);
        refreshSavePanel?.Invoke();
    }

    public void Update(float deltaTime)
    {
        if (!combatActive || saveData == null || !saveData.activeRun) return;

        TickSkillCooldowns(deltaTime);
        TickStatusEffects(deltaTime);
        if (playerHp <= 0f)
        {
            CompleteRunDefeat();
            return;
        }

        if (enemyHp <= 0f)
        {
            CompleteCombatVictory();
            return;
        }

        enemyStunTimer = Mathf.Max(0f, enemyStunTimer - deltaTime);

        float playerInterval = Mathf.Max(0.35f, BaseActionSeconds / Mathf.Max(0.25f, GetPlayerSpeed()));
        float enemyInterval = Mathf.Max(0.45f, BaseActionSeconds / Mathf.Max(0.25f, GetEnemySpeed()));
        if (!HasPlayerStatus(StatusEffectType.Stun)) playerActionTimer += deltaTime;
        if (!IsEnemyStunned()) enemyActionTimer += deltaTime;

        if (playerActionTimer >= playerInterval)
        {
            playerActionTimer = 0f;
            PerformPlayerAttack();
        }

        if (combatActive && enemyActionTimer >= enemyInterval)
        {
            enemyActionTimer = 0f;
            PerformEnemyAttack();
        }

        if (combatActive) RefreshCombatUI();

        RefreshCombatUI();
    }

    private void ShowRun()
    {
        showRunPanel?.Invoke();
        if (refs != null && refs.panelObject != null) SetPanelActive(refs.panelObject, true);
        if (refs != null && refs.battlePanelObject != null) SetPanelActive(refs.battlePanelObject, false);
        if (refs != null && refs.shopRefs != null && refs.shopRefs.panelObject != null) SetPanelActive(refs.shopRefs.panelObject, false);
        RefreshAllUI();
    }

    private void ExitToSavePanel()
    {
        Save();
        combatActive = false;
        shopActive = false;
        if (refs != null && refs.battlePanelObject != null) SetPanelActive(refs.battlePanelObject, false);
        showSavePanel?.Invoke();
        refreshSavePanel?.Invoke();
    }

    private void AbandonRun()
    {
        if (saveData == null) return;
        saveData.activeRun = false;
        saveData.hasRun = true;
        saveData.highestFloor = Mathf.Max(saveData.highestFloor, Mathf.Max(0, saveData.currentFloor - 1));
        Save();
        combatActive = false;
        shopActive = false;
        SetNotice("Run abandoned.");
        ExitToSavePanel();
    }

    private void SelectNode(int refIndex)
    {
        if (saveData == null || !saveData.activeRun || combatActive || shopActive) return;
        EndlessRuntimeNode node = FindNodeByRefIndex(refIndex);
        if (node == null || !IsNodeSelectable(node)) return;

        activeNodeIndex = refIndex;
        currentNodeType = node.type;
        switch (node.type)
        {
            case EndlessNodeType.Combat:
            case EndlessNodeType.Elite:
            case EndlessNodeType.Boss:
                StartCombatNode(node);
                break;
            case EndlessNodeType.Shop:
                OpenShopNode(node);
                break;
            case EndlessNodeType.Buff:
                ShowBuffChoices(() => CompleteNode(node));
                break;
            case EndlessNodeType.Skill:
                ShowSkillChoices(() => CompleteNode(node));
                break;
            case EndlessNodeType.Soul:
                ShowSoulChoices(() => CompleteNode(node));
                break;
            case EndlessNodeType.Heal:
                HealPlayer(GetPlayerMaxHp() * 0.28f);
                SetNotice("Recovered HP.");
                CompleteNode(node);
                break;
            case EndlessNodeType.Treasure:
                AddGold(Mathf.RoundToInt(18 + saveData.currentFloor * 5.5f));
                SetNotice("Treasure claimed.");
                CompleteNode(node);
                break;
        }
    }

    private void StartCombatNode(EndlessRuntimeNode node)
    {
        EnemyConfig enemy = PickEnemy(node.type);
        if (enemy == null)
        {
            SetNotice("No enemy pool assigned.");
            return;
        }

        currentEnemySource = enemy;
        float floor = Mathf.Max(1, saveData.currentFloor);
        float eliteMultiplier = node.type == EndlessNodeType.Elite ? 1.35f : 1f;
        float bossMultiplier = node.type == EndlessNodeType.Boss ? 2.15f : 1f;
        float hpScale = (1f + floor * 0.14f) * eliteMultiplier * bossMultiplier;
        float attackScale = (1f + floor * 0.10f) * (node.type == EndlessNodeType.Elite ? 1.22f : 1f) * (node.type == EndlessNodeType.Boss ? 1.42f : 1f);
        float armorScale = 1f + floor * 0.055f;

        enemyMaxHp = Mathf.Max(1f, Mathf.Round(enemy.hp * hpScale));
        enemyHp = enemyMaxHp;
        enemyAttack = Mathf.Max(1f, Mathf.Round(enemy.atk * attackScale));
        enemyArmor = Mathf.Max(0f, enemy.armor * armorScale);
        playerActionTimer = 0f;
        enemyActionTimer = 0f;
        enemyStunTimer = 0f;
        skillCooldowns.Clear();
        ClearCombatStatuses();
        combatActive = true;

        if (refs.panelObject != null) SetPanelActive(refs.panelObject, false);
        if (refs.battlePanelObject != null) SetPanelActive(refs.battlePanelObject, true);
        ApplyCombatStaticVisibility();
        RefreshCombatUI();
        SetNotice($"{GetEnemyName(enemy)} appears.");
    }

    private void PerformPlayerAttack()
    {
        if (currentEnemySource == null || enemyHp <= 0f) return;

        string actorName = SafeName(currentClass != null ? currentClass.className : null, "player");
        battleEffects.triggerPlayerAttack?.Invoke($"{actorName.ToUpperInvariant()} ATTACKS!");

        if (TryCastSkill()) return;

        if (!TryResolveHitConnection(GetPlayerAccuracy(), currentEnemySource.dodgeRate, true, actorName, SetPlayerAction))
        {
            RefreshCombatUI();
            return;
        }

        float damage = CalculateDamage(GetPlayerAttack(), enemyArmor, GetPlayerCritChance(), GetPlayerCritDamage(), out bool crit);
        enemyHp = Mathf.Max(0f, enemyHp - damage);
        battleEffects.triggerEnemyHit?.Invoke(damage, crit);
        TryTriggerPlayerWeaponEffectVisual();
        TryRequestQuickTimeEvent();
        SetPlayerAction($"Attack {GameTextFormatter.FormatWholeNonZero(damage)}{(crit ? " CRIT" : "")}");
        RefreshCombatUI();
        if (enemyHp <= 0f) CompleteCombatVictory();
    }

    private bool TryCastSkill()
    {
        List<CombatSkillDefinition> skills = GetActiveSkills();
        for (int i = 0; i < skills.Count; i++)
        {
            CombatSkillDefinition skill = skills[i];
            if (skill == null) continue;

            string id = CombatSkillUtility.NormalizeSkillId(skill.skillId);
            if (skillCooldowns.TryGetValue(id, out float cooldown) && cooldown > 0f) continue;
            if (UnityEngine.Random.value > Mathf.Clamp(skill.triggerChance * 1.4f, 0.02f, 0.32f)) continue;

            skillCooldowns[id] = Mathf.Max(0.5f, skill.cooldown);
            ResolveSkillCast(skill);
            return true;
        }

        return false;
    }

    private void ResolveSkillCast(CombatSkillDefinition skill)
    {
        string skillName = CombatSkillUtility.ResolveName(skill);
        battleEffects.playSkillCinematic?.Invoke(new SkillCinematicRequest
        {
            skillName = skillName,
            casterIsPlayer = true,
            duration = Mathf.Max(0.1f, skill.castDuration)
        });

        switch (skill.effectType)
        {
            case CombatSkillEffectType.Heal:
                HealPlayer(Mathf.Max(4f, GetPlayerMaxHp() * Mathf.Max(0.05f, skill.powerMultiplier)));
                SetPlayerAction($"{skillName}: heal");
                break;
            case CombatSkillEffectType.BuffSelf:
                HealPlayer(Mathf.Max(0f, skill.flatPower));
                float pressureDamage = Mathf.Max(1f, GetPlayerAttack() * 0.35f);
                enemyHp = Mathf.Max(0f, enemyHp - pressureDamage);
                battleEffects.triggerEnemyHit?.Invoke(pressureDamage, false);
                SetPlayerAction($"{skillName}: pressure");
                break;
            case CombatSkillEffectType.MultiHit:
                ApplySkillDamage(skill, Mathf.Max(1, skill.hitCount));
                SetPlayerAction($"{skillName} x{Mathf.Max(1, skill.hitCount)}");
                break;
            default:
                ApplySkillDamage(skill, 1);
                SetPlayerAction(skillName);
                break;
        }

        RefreshCombatUI();
        if (enemyHp <= 0f) CompleteCombatVictory();
    }

    private void ApplySkillDamage(CombatSkillDefinition skill, int hitCount)
    {
        float total = 0f;
        for (int i = 0; i < hitCount; i++)
        {
            total += Mathf.Max(1f, Mathf.Round(GetPlayerAttack() * Mathf.Max(0.2f, skill.powerMultiplier) / hitCount - enemyArmor * 0.35f));
        }

        enemyHp = Mathf.Max(0f, enemyHp - total);
        battleEffects.triggerEnemyHit?.Invoke(total, UnityEngine.Random.value < GetPlayerCritChance());
        if (skill != null && skill.effectType == CombatSkillEffectType.ApplyStatus && skill.statusEffect != StatusEffectType.None)
        {
            WeaponEffect weaponEffect = EnemySoulUtility.ConvertStatusToWeaponEffect(skill.statusEffect);
            if (weaponEffect != WeaponEffect.None)
            {
                AddOrRefreshEnemyWeaponEffect(weaponEffect, skill.statusDuration > 0f ? skill.statusDuration : GetWeaponEffectDuration(weaponEffect, skill.statusMagnitude), skill.statusMagnitude);
            }
            else
            {
                battleEffects.triggerStatusEffectPopup?.Invoke(skill.statusEffect, true);
            }
        }
    }

    private void PerformEnemyAttack()
    {
        if (currentEnemySource == null || playerHp <= 0f) return;

        string enemyName = GetEnemyName(currentEnemySource);
        battleEffects.triggerEnemyAttack?.Invoke($"{enemyName.ToUpperInvariant()} ATTACKS!");

        if (!TryResolveHitConnection(GetEnemyAccuracy(), GetPlayerDodge(), false, enemyName, SetEnemyAction))
        {
            RefreshCombatUI();
            return;
        }

        float damage = CalculateDamage(enemyAttack, GetPlayerArmor(), currentEnemySource.critChance, currentEnemySource.critDamage, out bool crit);
        playerHp = Mathf.Max(0f, playerHp - damage);
        battleEffects.triggerPlayerHit?.Invoke(damage, crit);
        TryTriggerEnemyStatusEffectVisual();
        SetEnemyAction($"{enemyName} {GameTextFormatter.FormatWholeNonZero(damage)}{(crit ? " CRIT" : "")}");
        saveData.currentHp = playerHp;
        RefreshCombatUI();

        if (playerHp <= 0f) CompleteRunDefeat();
    }

    private float CalculateDamage(float attack, float armor, float critChance, float critDamage, out bool crit)
    {
        crit = UnityEngine.Random.value < Mathf.Clamp01(critChance);
        float value = Mathf.Max(1f, attack - armor * 0.55f);
        if (crit) value *= Mathf.Max(1f, critDamage);
        return Mathf.Max(1f, Mathf.Round(value));
    }

    private bool TryResolveHitConnection(float accuracy, float dodge, bool targetIsEnemy, string actorName, Action<string> logAction)
    {
        string safeActorName = SafeName(actorName, "actor");
        if (UnityEngine.Random.value > Mathf.Clamp01(accuracy))
        {
            logAction?.Invoke($"{safeActorName} missed!");
            battleEffects.triggerMissPopup?.Invoke(targetIsEnemy);
            battleEffects.onMiss?.Invoke();
            return false;
        }

        if (UnityEngine.Random.value < Mathf.Clamp01(dodge))
        {
            logAction?.Invoke($"{safeActorName}'s attack was dodged!");
            battleEffects.triggerMissPopup?.Invoke(targetIsEnemy);
            battleEffects.onMiss?.Invoke();
            return false;
        }

        return true;
    }

    private void TickStatusEffects(float deltaTime)
    {
        if (deltaTime <= 0f) return;

        for (int i = playerStatusEffects.Count - 1; i >= 0; i--)
        {
            ActiveEffect effect = playerStatusEffects[i];
            if (effect == null)
            {
                playerStatusEffects.RemoveAt(i);
                continue;
            }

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
                    playerHp = Mathf.Max(0f, playerHp - GetStatusDamagePerSecond(effect) * deltaTime);
                    if (saveData != null) saveData.currentHp = playerHp;
                    break;
                case StatusEffectType.Regeneration:
                    playerHp = Mathf.Min(GetPlayerMaxHp(), playerHp + GetStatusHealPerSecond(effect) * deltaTime);
                    if (saveData != null) saveData.currentHp = playerHp;
                    break;
            }
        }

        for (int i = enemyWeaponEffects.Count - 1; i >= 0; i--)
        {
            ActiveWeaponEffect effect = enemyWeaponEffects[i];
            if (effect == null)
            {
                enemyWeaponEffects.RemoveAt(i);
                continue;
            }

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
                    enemyHp = Mathf.Max(0f, enemyHp - GetWeaponDamagePerSecond(effect) * deltaTime);
                    break;
                case WeaponEffect.HealOverTime:
                    playerHp = Mathf.Min(GetPlayerMaxHp(), playerHp + GetWeaponHealPerSecond(effect) * deltaTime);
                    if (saveData != null) saveData.currentHp = playerHp;
                    break;
            }
        }

        RefreshEndlessStatusIcons();
    }

    private void AddOrRefreshPlayerStatus(StatusEffectType effect, float duration, float magnitude = 0f)
    {
        if (effect == StatusEffectType.None || duration <= 0f) return;

        ActiveEffect active = GetPlayerStatus(effect);
        if (active == null)
        {
            playerStatusEffects.Add(new ActiveEffect(effect, duration, magnitude, 1));
        }
        else
        {
            active.duration = Mathf.Max(active.duration, duration);
            active.magnitude = Mathf.Max(active.magnitude, magnitude);
            active.stack = Mathf.Clamp(active.stack + 1, 1, 5);
        }

        battleEffects.triggerStatusEffectPopup?.Invoke(effect, false);
        RefreshEndlessStatusIcons();
    }

    private void AddOrRefreshEnemyWeaponEffect(WeaponEffect effect, float duration, float magnitude = 0f)
    {
        if (effect == WeaponEffect.None || duration <= 0f) return;

        ActiveWeaponEffect active = GetEnemyWeaponEffect(effect);
        if (active == null)
        {
            enemyWeaponEffects.Add(new ActiveWeaponEffect(effect, duration, magnitude, 1));
        }
        else
        {
            active.duration = Mathf.Max(active.duration, duration);
            active.magnitude = Mathf.Max(active.magnitude, magnitude);
            active.stack = Mathf.Clamp(active.stack + 1, 1, 5);
        }

        battleEffects.triggerWeaponEffectPopup?.Invoke(effect, effect != WeaponEffect.HealOverTime && effect != WeaponEffect.LowHpDamageBoost);
        if (effect == WeaponEffect.Execute)
        {
            float threshold = magnitude > 0f ? magnitude : 0.1f;
            if (enemyHp < enemyMaxHp * threshold) enemyHp = 0f;
        }
        RefreshEndlessStatusIcons();
    }

    private void ClearCombatStatuses()
    {
        playerStatusEffects.Clear();
        enemyWeaponEffects.Clear();
        RefreshEndlessStatusIcons();
    }

    private void RefreshEndlessStatusIcons()
    {
        battleEffects.refreshStatusIcons?.Invoke(playerStatusEffects, enemyWeaponEffects);
    }

    private ActiveEffect GetPlayerStatus(StatusEffectType effect)
    {
        if (effect == StatusEffectType.None) return null;
        for (int i = 0; i < playerStatusEffects.Count; i++)
        {
            if (playerStatusEffects[i] != null && playerStatusEffects[i].effectType == effect) return playerStatusEffects[i];
        }

        return null;
    }

    private ActiveWeaponEffect GetEnemyWeaponEffect(WeaponEffect effect)
    {
        if (effect == WeaponEffect.None) return null;
        for (int i = 0; i < enemyWeaponEffects.Count; i++)
        {
            if (enemyWeaponEffects[i] != null && enemyWeaponEffects[i].effectType == effect) return enemyWeaponEffects[i];
        }

        return null;
    }

    private bool HasPlayerStatus(StatusEffectType effect) => GetPlayerStatus(effect) != null;
    private bool HasEnemyWeaponEffect(WeaponEffect effect) => GetEnemyWeaponEffect(effect) != null;
    private bool IsEnemyStunned() => enemyStunTimer > 0f || HasEnemyWeaponEffect(WeaponEffect.Stun);

    private float GetPlayerStatusMagnitude(StatusEffectType effect)
    {
        ActiveEffect active = GetPlayerStatus(effect);
        return active != null ? active.magnitude * Mathf.Max(1, active.stack) : 0f;
    }

    private float GetStatusDamagePerSecond(ActiveEffect effect)
    {
        if (effect == null) return 0f;
        float fallback = GetPlayerMaxHp() * 0.02f;
        return (effect.magnitude > 0f ? effect.magnitude : fallback) * Mathf.Max(1, effect.stack);
    }

    private float GetStatusHealPerSecond(ActiveEffect effect)
    {
        if (effect == null) return 0f;
        float fallback = GetPlayerMaxHp() * 0.03f;
        return (effect.magnitude > 0f ? effect.magnitude : fallback) * Mathf.Max(1, effect.stack);
    }

    private float GetWeaponDamagePerSecond(ActiveWeaponEffect effect)
    {
        if (effect == null) return 0f;
        float fallback = enemyMaxHp * 0.03f;
        return (effect.magnitude > 0f ? effect.magnitude : fallback) * Mathf.Max(1, effect.stack);
    }

    private float GetWeaponHealPerSecond(ActiveWeaponEffect effect)
    {
        if (effect == null) return 0f;
        float fallback = GetPlayerMaxHp() * 0.05f;
        return (effect.magnitude > 0f ? effect.magnitude : fallback) * Mathf.Max(1, effect.stack);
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

    private void TryTriggerPlayerWeaponEffectVisual()
    {
        ItemConfig weapon = null;
        equippedItems.TryGetValue(EquipmentSlot.Weapon, out weapon);
        if (weapon == null || weapon.weaponEffect == WeaponEffect.None) return;
        if (UnityEngine.Random.value > Mathf.Clamp01(weapon.effectChance)) return;

        if (weapon.weaponEffect == WeaponEffect.Execute)
        {
            battleEffects.triggerWeaponEffectPopup?.Invoke(weapon.weaponEffect, true);
            float threshold = weapon.effectMagnitude > 0f ? weapon.effectMagnitude : 0.1f;
            if (enemyHp < enemyMaxHp * threshold) enemyHp = 0f;
            return;
        }

        AddOrRefreshEnemyWeaponEffect(weapon.weaponEffect, GetWeaponEffectDuration(weapon.weaponEffect, weapon.effectMagnitude), weapon.effectMagnitude);
    }

    private void TryTriggerEnemyStatusEffectVisual()
    {
        if (currentEnemySource == null || currentEnemySource.onHitEffect == StatusEffectType.None) return;
        if (UnityEngine.Random.value > Mathf.Clamp01(currentEnemySource.effectChance)) return;

        AddOrRefreshPlayerStatus(currentEnemySource.onHitEffect, currentEnemySource.effectDuration > 0f ? currentEnemySource.effectDuration : 3f, 0f);
    }

    private void TryRequestQuickTimeEvent()
    {
        if (battleEffects.requestQuickTimeEvent == null || currentEnemySource == null || enemyHp <= 0f || enemyStunTimer > 0f) return;
        float chance = saveData != null && saveData.currentFloor <= 1 ? QuickTimeTriggerChanceFloorOne : QuickTimeTriggerChance;
        if (UnityEngine.Random.value > chance) return;

        SetPlayerAction("TIMING STRIKE!");
        battleEffects.requestQuickTimeEvent(result => ApplyQuickTimeResult(result));
    }

    private void ApplyQuickTimeResult(QuickTimeResult result)
    {
        switch (result)
        {
            case QuickTimeResult.Perfect:
                enemyStunTimer = Mathf.Max(enemyStunTimer, QuickTimePerfectStunDuration);
                enemyActionTimer = 0f;
                AddOrRefreshEnemyWeaponEffect(WeaponEffect.Stun, QuickTimePerfectStunDuration, 0f);
                SetPlayerAction("PERFECT!");
                SetNotice("Enemy stunned for 5s.");
                break;
            case QuickTimeResult.Good:
                enemyStunTimer = Mathf.Max(enemyStunTimer, QuickTimeGoodStunDuration);
                enemyActionTimer = 0f;
                AddOrRefreshEnemyWeaponEffect(WeaponEffect.Stun, QuickTimeGoodStunDuration, 0f);
                SetPlayerAction("GOOD TIMING!");
                SetNotice("Enemy stunned for 3s.");
                break;
            case QuickTimeResult.Miss:
                SetPlayerAction("Missed");
                break;
        }
    }

    private void CompleteCombatVictory()
    {
        combatActive = false;
        int gold = GetCombatGoldReward();
        AddGold(gold);
        SetEnemyAction($"{GetEnemyName(currentEnemySource)} defeated. +{gold} gold");
        battleEffects.onEnemyDeath?.Invoke();
        currentEnemySource = null;
        ClearCombatStatuses();
        if (refs.battlePanelObject != null) SetPanelActive(refs.battlePanelObject, false);
        if (refs.panelObject != null) SetPanelActive(refs.panelObject, true);
        RefreshHeaderUI();
        RefreshBuildPanel();

        ShowBuffChoices(() =>
        {
            EndlessRuntimeNode node = FindNodeByRefIndex(activeNodeIndex);
            if (node != null) CompleteNode(node);
        });
    }

    private void CompleteRunDefeat()
    {
        combatActive = false;
        saveData.activeRun = false;
        saveData.highestFloor = Mathf.Max(saveData.highestFloor, Mathf.Max(0, saveData.currentFloor - 1));
        saveData.currentHp = 0f;
        Save();
        battleEffects.onPlayerDeath?.Invoke();
        ClearCombatStatuses();
        SetNotice($"Run ended. Highest floor: {saveData.highestFloor}");
        if (refs.battlePanelObject != null) SetPanelActive(refs.battlePanelObject, false);
        refreshSavePanel?.Invoke();
        showSavePanel?.Invoke();
    }

    private void CompleteNode(EndlessRuntimeNode node)
    {
        if (node == null || saveData == null) return;

        bool completesGroupedFloor = IsGroupedMapMode() &&
                                     !HasBossNode() &&
                                     node.column >= GetRouteColumnCount() - 1;
        if (node.type == EndlessNodeType.Boss || completesGroupedFloor)
        {
            AdvanceFloor();
        }
        else
        {
            saveData.routeColumn = Mathf.Max(saveData.routeColumn, node.column);
            saveData.routeRow = Mathf.Clamp(node.row, 0, Rows - 1);
            SetNotice("Choose the next node.");
        }

        saveData.currentHp = playerHp;
        Save();
        RefreshAllUI();
    }

    private void AdvanceFloor()
    {
        if (saveData == null) return;

        saveData.highestFloor = Mathf.Max(saveData.highestFloor, saveData.currentFloor);
        saveData.currentFloor++;
        saveData.routeColumn = -1;
        saveData.routeRow = 1;
        saveData.routeSeed = UnityEngine.Random.Range(1, int.MaxValue);
        SetNotice($"Floor {saveData.currentFloor} begins.");
        GenerateRoute();
    }

    private void OpenShopNode(EndlessRuntimeNode node)
    {
        shopActive = true;
        GenerateShopOffers();
        if (refs.shopRefs != null && refs.shopRefs.panelObject != null) SetPanelActive(refs.shopRefs.panelObject, true);
        RefreshShopUI();
        SetNotice("Shop opened.");
    }

    private void CloseShopAndCompleteNode()
    {
        if (!shopActive) return;
        shopActive = false;
        if (refs.shopRefs != null && refs.shopRefs.panelObject != null) SetPanelActive(refs.shopRefs.panelObject, false);
        EndlessRuntimeNode node = FindNodeByRefIndex(activeNodeIndex);
        if (node != null) CompleteNode(node);
    }

    private void BuyShopOffer(int index)
    {
        if (index < 0 || index >= shopOffers.Count) return;
        EndlessRuntimeShopOffer offer = shopOffers[index];
        if (offer == null || offer.sold) return;

        if (saveData.gold < offer.price)
        {
            SetShopNotice("Not enough gold.");
            return;
        }

        saveData.gold -= offer.price;
        offer.sold = true;
        ApplyShopOffer(offer);
        Save();
        RefreshAllUI();
        RefreshShopUI();
    }

    private void ApplyShopOffer(EndlessRuntimeShopOffer offer)
    {
        switch (offer.type)
        {
            case EndlessShopOfferType.Equipment:
                if (offer.item != null) EquipItem(offer.item);
                SetShopNotice("Equipment bought.");
                break;
            case EndlessShopOfferType.Skill:
                gachaSkill = CombatSkillUtility.Clone(offer.skill);
                saveData.gachaSkillId = gachaSkill != null ? gachaSkill.skillId : string.Empty;
                SetShopNotice("Skill equipped.");
                break;
            case EndlessShopOfferType.Soul:
                soulEnemy = offer.soulEnemy;
                saveData.soulEnemyName = soulEnemy != null ? soulEnemy.enemyName : string.Empty;
                SetShopNotice("Soul socketed.");
                break;
            case EndlessShopOfferType.Buff:
                ApplyBuff(offer.buff);
                SetShopNotice("Buff gained.");
                break;
        }
    }

    private void GenerateShopOffers()
    {
        shopOffers.Clear();
        for (int i = 0; i < 4; i++)
        {
            shopOffers.Add(RollShopOffer());
        }
    }

    private EndlessRuntimeShopOffer RollShopOffer()
    {
        List<EndlessShopOfferType> pool = new List<EndlessShopOfferType>();
        if (GetEquipmentPool().Count > 0) pool.Add(EndlessShopOfferType.Equipment);
        if (GetSkillPool().Count > 0) pool.Add(EndlessShopOfferType.Skill);
        if (GetSoulEnemyPool().Count > 0) pool.Add(EndlessShopOfferType.Soul);
        if (buffCatalog.Count > 0) pool.Add(EndlessShopOfferType.Buff);
        if (pool.Count == 0) pool.Add(EndlessShopOfferType.Buff);

        EndlessShopOfferType type = pool[UnityEngine.Random.Range(0, pool.Count)];
        EndlessRuntimeShopOffer offer = new EndlessRuntimeShopOffer { type = type };
        switch (type)
        {
            case EndlessShopOfferType.Equipment:
                List<ItemConfig> equipmentPool = GetEquipmentPool();
                offer.item = equipmentPool[UnityEngine.Random.Range(0, equipmentPool.Count)];
                offer.price = Mathf.Max(8, Mathf.RoundToInt((offer.item.buyPrice > 0 ? offer.item.buyPrice : 28) * (1f + saveData.currentFloor * 0.05f)));
                break;
            case EndlessShopOfferType.Skill:
                offer.skill = RollSkillForFloor();
                offer.price = 32 + saveData.currentFloor * 5 + GetSkillPriceBonus(offer.skill);
                break;
            case EndlessShopOfferType.Soul:
                List<EnemyConfig> souls = GetSoulEnemyPool();
                offer.soulEnemy = souls[UnityEngine.Random.Range(0, souls.Count)];
                offer.price = 30 + saveData.currentFloor * 4;
                break;
            case EndlessShopOfferType.Buff:
                offer.buff = RollBuff();
                offer.price = 22 + saveData.currentFloor * 3 + GetRarityPriceBonus(offer.buff != null ? offer.buff.rarity : UpgradeRarity.Common);
                break;
        }

        return offer;
    }

    private void ShowBuffChoices(Action onComplete)
    {
        pendingBuffChoices.Clear();
        for (int i = 0; i < 3; i++) pendingBuffChoices.Add(RollBuff());

        List<ChoicePanelOption> choices = new List<ChoicePanelOption>();
        for (int i = 0; i < pendingBuffChoices.Count; i++)
        {
            EndlessBuffDefinition buff = pendingBuffChoices[i];
            choices.Add(new ChoicePanelOption
            {
                title = buff != null ? SafeName(buff.displayName, "Buff") : "Buff",
                description = buff != null ? BuildBuffDescription(buff) : "Gain a small advantage.",
                rarity = buff != null ? buff.rarity : UpgradeRarity.Common
            });
        }

        showChoicePanel?.Invoke("CHOOSE BUFF", "Victory reward: choose one buff.", choices, index =>
        {
            if (index >= 0 && index < pendingBuffChoices.Count) ApplyBuff(pendingBuffChoices[index]);
            onComplete?.Invoke();
        });
    }

    private void ShowSkillChoices(Action onComplete)
    {
        pendingSkillChoices.Clear();
        HashSet<string> usedSkillIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < 3; i++)
        {
            CombatSkillDefinition rolledSkill = RollSkillForFloor(usedSkillIds);
            if (rolledSkill != null) pendingSkillChoices.Add(rolledSkill);
        }

        if (pendingSkillChoices.Count == 0)
        {
            SetNotice("No gacha skill pool assigned.");
            onComplete?.Invoke();
            return;
        }

        List<ChoicePanelOption> choices = new List<ChoicePanelOption>();
        for (int i = 0; i < pendingSkillChoices.Count; i++)
        {
            CombatSkillDefinition skill = pendingSkillChoices[i];
            choices.Add(new ChoicePanelOption
            {
                title = CombatSkillUtility.ResolveName(skill),
                description = BuildEndlessSkillChoiceDescription(skill),
                rarity = ConvertSkillRarity(skill != null ? skill.rarity : SkillRarity.D),
                rarityLabelOverride = skill != null ? CombatSkillUtility.GetRarityLabel(skill.rarity) : "D",
                rarityHexOverride = skill != null ? ColorUtility.ToHtmlStringRGB(CombatSkillUtility.GetRarityColor(skill.rarity)) : "5E5E5E"
            });
        }

        showChoicePanel?.Invoke("CHOOSE SKILL", "Equip one gacha skill for this run.", choices, index =>
        {
            if (index >= 0 && index < pendingSkillChoices.Count)
            {
                gachaSkill = CombatSkillUtility.Clone(pendingSkillChoices[index]);
                saveData.gachaSkillId = gachaSkill != null ? gachaSkill.skillId : string.Empty;
            }
            onComplete?.Invoke();
        });
    }

    private void ShowSoulChoices(Action onComplete)
    {
        pendingSoulChoices.Clear();
        List<EnemyConfig> souls = GetSoulEnemyPool();
        for (int i = 0; i < 3 && souls.Count > 0; i++)
        {
            pendingSoulChoices.Add(souls[UnityEngine.Random.Range(0, souls.Count)]);
        }

        if (pendingSoulChoices.Count == 0)
        {
            SetNotice("No soul enemy pool assigned.");
            onComplete?.Invoke();
            return;
        }

        List<ChoicePanelOption> choices = new List<ChoicePanelOption>();
        for (int i = 0; i < pendingSoulChoices.Count; i++)
        {
            EnemyConfig enemy = pendingSoulChoices[i];
            ResolvedSoulData soul = EnemySoulUtility.Resolve(enemy);
            choices.Add(new ChoicePanelOption
            {
                title = soul.DisplayName,
                description = $"{soul.Description}\nSkill: {CombatSkillUtility.ResolveName(CombatSkillUtility.ResolveEnemyExclusive(enemy))}",
                rarity = soul.Rarity
            });
        }

        showChoicePanel?.Invoke("CHOOSE SOUL", "Socket one soul for this run.", choices, index =>
        {
            if (index >= 0 && index < pendingSoulChoices.Count)
            {
                soulEnemy = pendingSoulChoices[index];
                saveData.soulEnemyName = soulEnemy != null ? soulEnemy.enemyName : string.Empty;
            }
            onComplete?.Invoke();
        });
    }

    private void ApplyBuff(EndlessBuffDefinition buff)
    {
        if (buff == null) return;

        string id = NormalizeBuffId(buff);
        buffStacks.TryGetValue(id, out int currentStack);
        buffStacks[id] = currentStack + 1;

        EndlessDungeonSaveManager.BuffStackData saved = null;
        for (int i = 0; i < saveData.buffs.Count; i++)
        {
            if (saveData.buffs[i] != null && string.Equals(saveData.buffs[i].buffId, id, StringComparison.OrdinalIgnoreCase))
            {
                saved = saveData.buffs[i];
                break;
            }
        }

        if (saved == null)
        {
            saved = new EndlessDungeonSaveManager.BuffStackData { buffId = id, stack = 0 };
            saveData.buffs.Add(saved);
        }

        saved.stack = buffStacks[id];
        playerHp = Mathf.Min(GetPlayerMaxHp(), playerHp + Mathf.Max(0f, buff.maxHpBonus));
    }

    private void EquipItem(ItemConfig item)
    {
        if (item == null || item.category != ItemCategory.Equipment) return;

        equippedItems[item.slot] = item;
        saveData.equipment.RemoveAll(entry => entry != null && entry.slot == item.slot);
        saveData.equipment.Add(new EndlessDungeonSaveManager.SavedEquipmentData
        {
            slot = item.slot,
            itemName = item.itemName
        });
    }

    private void GenerateRoute()
    {
        EnsureNodeGroupRefs();
        GenerateGroupedRoute();
    }

    private void GenerateGroupedRoute()
    {
        nodes.Clear();
        int groupCount = GetConfiguredNodeGroupCount();
        routeColumnCount = Mathf.Max(1, groupCount);
        nodes.Add(new EndlessRuntimeNode { refIndex = -1, type = EndlessNodeType.Start, column = -1, row = 1 });
        if (saveData != null)
        {
            saveData.routeColumn = Mathf.Clamp(saveData.routeColumn, -1, routeColumnCount);
            saveData.routeRow = Mathf.Clamp(saveData.routeRow, 0, Rows - 1);
        }

        if (groupCount <= 0)
        {
            RefreshRouteUI();
            return;
        }

        UnityEngine.Random.State oldState = UnityEngine.Random.state;
        int seed = saveData != null ? saveData.routeSeed + saveData.currentFloor * 9973 : UnityEngine.Random.Range(1, int.MaxValue);
        UnityEngine.Random.InitState(seed);

        for (int groupIndex = 0; groupIndex < groupCount; groupIndex++)
        {
            GameSceneUIStyler.EndlessNodeGroupRefs group = refs.nodeGroups[groupIndex];
            int slotCount = GetNodeGroupSlotCount(group);
            for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                nodes.Add(new EndlessRuntimeNode
                {
                    refIndex = BuildGroupedRefIndex(groupIndex, slotIndex),
                    column = groupIndex,
                    row = Mathf.Clamp(slotIndex, 0, Rows - 1),
                    type = RollNodeType(groupIndex)
                });
            }
        }

        if (HasBossNode())
        {
            nodes.Add(new EndlessRuntimeNode
            {
                refIndex = GroupedBossRefIndex,
                column = routeColumnCount,
                row = 1,
                type = EndlessNodeType.Boss
            });
        }

        UnityEngine.Random.state = oldState;
        RefreshRouteUI();
    }

    private EndlessNodeType RollNodeType(int column)
    {
        float roll = UnityEngine.Random.value;
        if (column <= 0)
        {
            if (roll < 0.62f) return EndlessNodeType.Combat;
            if (roll < 0.78f) return EndlessNodeType.Buff;
            if (roll < 0.9f) return EndlessNodeType.Treasure;
            return EndlessNodeType.Heal;
        }

        if (roll < 0.38f) return EndlessNodeType.Combat;
        if (roll < 0.52f) return EndlessNodeType.Elite;
        if (roll < 0.64f) return EndlessNodeType.Shop;
        if (roll < 0.74f) return EndlessNodeType.Buff;
        if (roll < 0.83f) return EndlessNodeType.Skill;
        if (roll < 0.91f) return EndlessNodeType.Soul;
        if (roll < 0.97f) return EndlessNodeType.Heal;
        return EndlessNodeType.Treasure;
    }

    private void RefreshAllUI()
    {
        RefreshRouteUI();
        RefreshHeaderUI();
        RefreshBuildPanel();
        RefreshCombatUI();
    }

    private void RefreshHeaderUI()
    {
        if (refs == null || saveData == null) return;
        if (refs.floorText != null) refs.floorText.text = $"floor {saveData.currentFloor}";
        if (refs.goldText != null) refs.goldText.text = $"gold {saveData.gold}";
    }

    private void RefreshRouteUI()
    {
        EnsureNodeGroupRefs();
        RefreshGroupedRouteUI();
    }

    private void RefreshGroupedRouteUI()
    {
        if (refs == null) return;

        bool bossSelectable = HasBossNode() && saveData != null && saveData.routeColumn >= GetRouteColumnCount() - 1;

        RefreshStartNodeUI();

        if (refs.nodeGroups == null)
        {
            RefreshBossNodeUI(bossSelectable);
            return;
        }

        for (int groupIndex = 0; groupIndex < refs.nodeGroups.Length; groupIndex++)
        {
            GameSceneUIStyler.EndlessNodeGroupRefs group = refs.nodeGroups[groupIndex];
            if (group == null) continue;

            SetNodeGroupActive(group, true);

            int slotCount = GetNodeGroupSlotCount(group);
            for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                GameSceneUIStyler.EndlessNodeRefs nodeRefs = GetNodeRefsFromGroup(group, slotIndex);
                if (nodeRefs == null) continue;

                EndlessRuntimeNode node = FindNodeByRefIndex(BuildGroupedRefIndex(groupIndex, slotIndex));
                bool hasNode = node != null;
                SetNodeRefVisible(nodeRefs, hasNode);
                if (!hasNode) continue;

                bool selectable = IsNodeSelectable(node);
                SetNodeRefInteractable(nodeRefs, selectable);
                SetIcon(nodeRefs.iconImage, GetNodeIcon(node.type));
            }
        }

        RefreshBossNodeUI(bossSelectable);
    }

    private void RefreshStartNodeUI()
    {
        GameSceneUIStyler.EndlessNodeRefs startRefs = refs != null ? refs.startNodeRef : null;
        if (startRefs == null) return;

        bool visible = saveData != null && saveData.activeRun;
        SetNodeRefVisible(startRefs, visible);
        if (!visible) return;

        SetNodeRefInteractable(startRefs, false);
        SetIcon(startRefs.iconImage, GetNodeIcon(EndlessNodeType.Start));
    }

    private void RefreshBossNodeUI(bool selectable)
    {
        GameSceneUIStyler.EndlessNodeRefs bossRefs = refs != null ? refs.bossNodeRef : null;
        if (bossRefs == null) return;

        EndlessRuntimeNode node = FindNodeByRefIndex(GroupedBossRefIndex);
        bool hasNode = node != null;
        SetNodeRefVisible(bossRefs, hasNode);
        if (!hasNode) return;

        SetNodeRefInteractable(bossRefs, selectable);
        SetIcon(bossRefs.iconImage, GetNodeIcon(node.type));
    }

    private void RefreshBuildPanel()
    {
        if (refs == null || refs.buildRefs == null || currentClass == null) return;

        GameSceneUIStyler.EndlessBuildRefs build = refs.buildRefs;
        if (build.classText != null) build.classText.text = $"{SafeName(currentClass.className, "class")}\nhp {GameTextFormatter.FormatWholeNonZero(playerHp)}/{GameTextFormatter.FormatWholeNonZero(GetPlayerMaxHp())}";
        SetIcon(build.classImage, currentClass.classIcon);
        if (build.skillsText != null)
        {
            CombatSkillDefinition classSkill = CombatSkillUtility.ResolveClassExclusive(currentClass);
            CombatSkillDefinition soulSkill = soulEnemy != null ? CombatSkillUtility.ResolveEnemyExclusive(soulEnemy) : null;
            build.skillsText.text =
                $"class: {CombatSkillUtility.ResolveName(classSkill)}\n" +
                $"gacha: {(gachaSkill != null ? CombatSkillUtility.ResolveName(gachaSkill) : "empty")}\n" +
                $"soul: {(soulSkill != null ? CombatSkillUtility.ResolveName(soulSkill) : "empty")}";
        }

        if (build.soulText != null) build.soulText.text = soulEnemy != null ? EnemySoulUtility.Resolve(soulEnemy).DisplayName : "soul: empty";
        SetIcon(build.soulImage, soulEnemy != null ? EnemySoulUtility.Resolve(soulEnemy).Icon : null);
        if (build.equipmentText != null) build.equipmentText.text = BuildEquipmentText();
        if (build.buffsText != null) build.buffsText.text = BuildBuffText();
        if (build.itemsText != null) build.itemsText.text = "equipment only\nno healing items\nno selling";
    }

    private void RefreshCombatUI()
    {
        if (refs == null || refs.combatRefs == null || currentClass == null) return;

        GameSceneUIStyler.CombatPanelRefs combatRefs = refs.combatRefs;
        RestoreStoryBattlePanelVisibility(combatRefs);
        GameSceneUIStyler.UpdateBattleBackground(combatRefs, GetEndlessBattleBackgroundIndex());

        if (combatRefs.playerImage != null)
        {
            GameSceneUIStyler.SetItemIcon(combatRefs.playerImage, currentClass.classIcon);
            combatRefs.playerImage.preserveAspect = combatRefs.playerImagePreserveAspect;
        }

        if (combatRefs.enemyImage != null)
        {
            GameSceneUIStyler.SetItemIcon(combatRefs.enemyImage, currentEnemySource != null ? currentEnemySource.enemyImage : null);
        }

        int visualLevel = Mathf.Max(1, saveData != null ? saveData.currentFloor : 1);
        GameSceneUIStyler.UpdateCombatPanel(
            combatRefs,
            SafeName(saveData != null ? saveData.playerName : currentClass.className, "player"),
            visualLevel,
            playerHp,
            GetPlayerMaxHp(),
            GetPlayerAttack(),
            0,
            1,
            GetPlayerCadenceNormalized(),
            currentEnemySource != null ? GetEnemyName(currentEnemySource) : "",
            visualLevel,
            enemyHp,
            enemyMaxHp,
            enemyAttack,
            GetEnemyCadenceNormalized(),
            combatActive && currentEnemySource != null,
            saveData != null ? $"FLOOR {saveData.currentFloor}" : "ENDLESS");

        RefreshEndlessStatusIcons();
        RefreshEndlessQuickUsePlaceholder(combatRefs);
    }

    private void RefreshShopUI()
    {
        if (refs == null || refs.shopRefs == null) return;
        if (refs.shopRefs.titleText != null) refs.shopRefs.titleText.text = $"floor {saveData.currentFloor} shop";
        if (refs.shopRefs.walletText != null) refs.shopRefs.walletText.text = $"gold {saveData.gold}";

        GameSceneUIStyler.EndlessShopSlotRefs[] slots = refs.shopRefs.slots;
        if (slots == null) return;

        for (int i = 0; i < slots.Length; i++)
        {
            GameSceneUIStyler.EndlessShopSlotRefs slot = slots[i];
            if (slot == null) continue;

            bool hasOffer = i < shopOffers.Count && shopOffers[i] != null;
            if (slot.rootObject != null) slot.rootObject.SetActive(hasOffer);
            if (!hasOffer) continue;

            EndlessRuntimeShopOffer offer = shopOffers[i];
            if (slot.buyButton != null) slot.buyButton.interactable = !offer.sold && saveData.gold >= offer.price;
            if (slot.nameText != null) slot.nameText.text = offer.DisplayName;
            if (slot.detailText != null) slot.detailText.text = offer.Detail;
            if (slot.priceText != null) slot.priceText.text = offer.sold ? "sold" : $"{offer.price}g";
            SetSafeActive(slot.soldObject, offer.sold);
            SetIcon(slot.iconImage, offer.Icon);
        }
    }

    private void ApplyCombatStaticVisibility()
    {
        if (refs == null || refs.combatRefs == null) return;
        GameSceneUIStyler.CombatPanelRefs combatRefs = refs.combatRefs;
        RestoreStoryBattlePanelVisibility(combatRefs);
        if (combatRefs.playerDeadOverlay != null) combatRefs.playerDeadOverlay.SetActive(false);
        if (combatRefs.enemyDeadOverlay != null) combatRefs.enemyDeadOverlay.SetActive(false);
        if (combatRefs.quickTimeGroup != null) combatRefs.quickTimeGroup.SetActive(false);
        ClearChildren(combatRefs.playerStatusGrid);
        ClearChildren(combatRefs.enemyStatusGrid);
        SetBar(combatRefs.playerBars, playerHp, GetPlayerMaxHp(), true);
        SetBar(combatRefs.enemyBars, enemyHp, enemyMaxHp, true);
    }

    private void RestoreRuntimeLoadout()
    {
        ResetRuntimeLoadout();
        if (saveData == null) return;

        playerHp = saveData.currentHp;

        if (!string.IsNullOrWhiteSpace(saveData.gachaSkillId)) gachaSkill = CombatSkillUtility.FindGeneralSkill(saveData.gachaSkillId);
        if (!string.IsNullOrWhiteSpace(saveData.soulEnemyName)) soulEnemy = FindEnemyByName(saveData.soulEnemyName);

        if (saveData.buffs != null)
        {
            for (int i = 0; i < saveData.buffs.Count; i++)
            {
                EndlessDungeonSaveManager.BuffStackData buff = saveData.buffs[i];
                if (buff == null || string.IsNullOrWhiteSpace(buff.buffId)) continue;
                buffStacks[buff.buffId] = Mathf.Max(1, buff.stack);
            }
        }

        if (saveData.equipment != null)
        {
            for (int i = 0; i < saveData.equipment.Count; i++)
            {
                EndlessDungeonSaveManager.SavedEquipmentData itemData = saveData.equipment[i];
                if (itemData == null || string.IsNullOrWhiteSpace(itemData.itemName)) continue;
                ItemConfig item = FindItemByName(itemData.itemName);
                if (item != null && item.category == ItemCategory.Equipment) equippedItems[itemData.slot] = item;
            }
        }
    }

    private void ResetRuntimeLoadout()
    {
        gachaSkill = null;
        soulEnemy = null;
        currentEnemySource = null;
        combatActive = false;
        shopActive = false;
        buffStacks.Clear();
        equippedItems.Clear();
        skillCooldowns.Clear();
    }

    private void RefreshBuffCatalog()
    {
        buffCatalog.Clear();
        EndlessBuffDefinition[] configured = getConfiguredBuffs?.Invoke();
        if (configured != null)
        {
            for (int i = 0; i < configured.Length; i++)
            {
                if (configured[i] != null) buffCatalog.Add(configured[i]);
            }
        }

        if (buffCatalog.Count == 0) AddDefaultBuffs();
    }

    private void AddDefaultBuffs()
    {
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "sharp_edge", displayName = "sharp edge", description = "+3 attack.", attackBonus = 3f, weight = 12f });
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "thick_skin", displayName = "thick skin", description = "+12 max HP.", maxHpBonus = 12f, weight = 12f });
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "iron_blood", displayName = "iron blood", description = "+2 armor.", armorBonus = 2f, weight = 10f });
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "quick_step", displayName = "quick step", description = "+0.35 speed.", speedBonus = 0.35f, weight = 10f });
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "piercing_mind", displayName = "piercing mind", description = "+1.5 armor penetration.", armorPenetrationBonus = 1.5f, rarity = UpgradeRarity.Rare, weight = 6f });
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "critical_oath", displayName = "critical oath", description = "+5% crit chance.", critChanceBonus = 0.05f, rarity = UpgradeRarity.Rare, weight = 5f });
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "phantom_body", displayName = "phantom body", description = "+4% dodge.", dodgeBonus = 0.04f, rarity = UpgradeRarity.Epic, weight = 2.5f });
        buffCatalog.Add(new EndlessBuffDefinition { buffId = "giant_heart", displayName = "giant heart", description = "+28 max HP.", maxHpBonus = 28f, rarity = UpgradeRarity.Epic, weight = 2f });
    }

    private EndlessBuffDefinition RollBuff()
    {
        RefreshBuffCatalog();
        if (buffCatalog.Count == 0) return null;

        float total = 0f;
        for (int i = 0; i < buffCatalog.Count; i++) total += Mathf.Max(0.001f, buffCatalog[i].weight);
        float roll = UnityEngine.Random.Range(0f, total);
        for (int i = 0; i < buffCatalog.Count; i++)
        {
            roll -= Mathf.Max(0.001f, buffCatalog[i].weight);
            if (roll <= 0f) return buffCatalog[i];
        }

        return buffCatalog[buffCatalog.Count - 1];
    }

    private CombatSkillDefinition RollSkillForFloor()
    {
        return RollSkillForFloor(null);
    }

    private CombatSkillDefinition RollSkillForFloor(HashSet<string> excludedSkillIds)
    {
        SkillRarity rarity = RollSkillRarityForFloor();
        List<CombatSkillDefinition> pool = GetSkillPool();
        if (pool.Count == 0) return null;

        List<CombatSkillDefinition> candidates = BuildSkillCandidatePool(pool, rarity, excludedSkillIds);
        if (candidates.Count == 0 && excludedSkillIds != null) candidates = BuildSkillCandidatePool(pool, rarity, null);
        if (candidates.Count == 0) return null;

        CombatSkillDefinition skill = CombatSkillUtility.Clone(candidates[UnityEngine.Random.Range(0, candidates.Count)]);
        if (excludedSkillIds != null && skill != null)
        {
            string skillId = CombatSkillUtility.NormalizeSkillId(skill.skillId);
            if (!string.IsNullOrWhiteSpace(skillId)) excludedSkillIds.Add(skillId);
        }
        return skill;
    }

    private SkillRarity RollSkillRarityForFloor()
    {
        SkillRarity rarity;
        int floor = saveData != null ? saveData.currentFloor : 1;
        float roll = UnityEngine.Random.value;
        if (floor >= 50 && roll < 0.04f) rarity = SkillRarity.SS;
        else if (floor >= 30 && roll < 0.12f) rarity = SkillRarity.S;
        else if (floor >= 18 && roll < 0.24f) rarity = SkillRarity.A;
        else if (floor >= 8 && roll < 0.38f) rarity = SkillRarity.B;
        else if (floor >= 3 && roll < 0.52f) rarity = SkillRarity.C;
        else rarity = SkillRarity.D;

        return rarity;
    }

    private List<CombatSkillDefinition> BuildSkillCandidatePool(List<CombatSkillDefinition> pool, SkillRarity rarity, HashSet<string> excludedSkillIds)
    {
        List<CombatSkillDefinition> candidates = new List<CombatSkillDefinition>();
        for (int i = 0; i < pool.Count; i++)
        {
            CombatSkillDefinition skill = pool[i];
            if (skill == null || skill.rarity != rarity) continue;

            string skillId = CombatSkillUtility.NormalizeSkillId(skill.skillId);
            if (excludedSkillIds != null && !string.IsNullOrWhiteSpace(skillId) && excludedSkillIds.Contains(skillId)) continue;
            candidates.Add(skill);
        }

        if (candidates.Count > 0) return candidates;

        for (int i = 0; i < pool.Count; i++)
        {
            CombatSkillDefinition skill = pool[i];
            if (skill == null) continue;

            string skillId = CombatSkillUtility.NormalizeSkillId(skill.skillId);
            if (excludedSkillIds != null && !string.IsNullOrWhiteSpace(skillId) && excludedSkillIds.Contains(skillId)) continue;
            candidates.Add(skill);
        }

        return candidates;
    }

    private EnemyConfig PickEnemy(EndlessNodeType nodeType)
    {
        List<EnemyConfig> pool = nodeType == EndlessNodeType.Boss ? GetBossPool() : GetEnemyPool();
        if (pool.Count == 0 && nodeType == EndlessNodeType.Boss) pool = GetEnemyPool();
        return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
    }

    private List<EnemyConfig> GetEnemyPool()
    {
        return FilterEnemies(getEnemies?.Invoke(), false);
    }

    private List<EnemyConfig> GetBossPool()
    {
        List<EnemyConfig> bosses = FilterEnemies(getBosses?.Invoke(), true);
        if (bosses.Count == 0) bosses = FilterEnemies(getEnemies?.Invoke(), true);
        return bosses;
    }

    private List<EnemyConfig> GetSoulEnemyPool()
    {
        List<EnemyConfig> pool = FilterEnemies(getEnemies?.Invoke(), false);
        List<EnemyConfig> bosses = GetBossPool();
        for (int i = 0; i < bosses.Count; i++)
        {
            if (bosses[i] != null && !pool.Contains(bosses[i])) pool.Add(bosses[i]);
        }
        return pool;
    }

    private List<EnemyConfig> FilterEnemies(EnemyConfig[] source, bool bossesOnly)
    {
        List<EnemyConfig> result = new List<EnemyConfig>();
        if (source == null) return result;

        for (int i = 0; i < source.Length; i++)
        {
            EnemyConfig enemy = source[i];
            if (enemy == null) continue;
            if (bossesOnly && !enemy.isBoss && enemy.bossArchetype == BossArchetype.None) continue;
            if (!bossesOnly && enemy.isBoss) continue;
            result.Add(enemy);
        }

        return result;
    }

    private List<ItemConfig> GetEquipmentPool()
    {
        List<ItemConfig> result = new List<ItemConfig>();
        ItemConfig[] source = getItems?.Invoke();
        if (source == null) return result;

        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] != null && source[i].category == ItemCategory.Equipment) result.Add(source[i]);
        }

        return result;
    }

    private List<CombatSkillDefinition> GetSkillPool()
    {
        CombatSkillCatalog catalog = getSkillCatalog?.Invoke();
        List<CombatSkillDefinition> source = catalog != null && catalog.HasGachaSkills
            ? catalog.GetGachaPool()
            : CombatSkillUtility.GetGeneralPool();

        return FilterGachaSkillPool(source);
    }

    private List<CombatSkillDefinition> FilterGachaSkillPool(List<CombatSkillDefinition> source)
    {
        List<CombatSkillDefinition> result = new List<CombatSkillDefinition>();
        if (source == null) return result;

        for (int i = 0; i < source.Count; i++)
        {
            CombatSkillDefinition skill = source[i];
            if (skill != null && IsSupportedGachaSkillRarity(skill.rarity)) result.Add(skill);
        }

        return result;
    }

    private bool IsSupportedGachaSkillRarity(SkillRarity rarity)
    {
        switch (rarity)
        {
            case SkillRarity.D:
            case SkillRarity.C:
            case SkillRarity.B:
            case SkillRarity.A:
            case SkillRarity.S:
            case SkillRarity.SS:
                return true;
            default:
                return false;
        }
    }

    private List<CombatSkillDefinition> GetActiveSkills()
    {
        List<CombatSkillDefinition> skills = new List<CombatSkillDefinition>();
        if (currentClass != null) skills.Add(CombatSkillUtility.ResolveClassExclusive(currentClass));
        if (gachaSkill != null) skills.Add(gachaSkill);
        if (soulEnemy != null) skills.Add(CombatSkillUtility.ResolveEnemyExclusive(soulEnemy));
        return skills;
    }

    private float GetPlayerMaxHp()
    {
        float value = currentClass != null ? currentClass.initialMaxHP : 100f;
        value += SumEquipment(item => item.hpBonus);
        value += SumBuff(buff => buff.maxHpBonus);
        if (soulEnemy != null) value += EnemySoulUtility.Resolve(soulEnemy).HpBonus;
        return Mathf.Max(1f, value);
    }

    private float GetPlayerAttack()
    {
        float value = currentClass != null ? currentClass.initialAttack : 10f;
        value += SumEquipment(item => item.attackBonus);
        value += SumBuff(buff => buff.attackBonus);
        value += GetPlayerStatusMagnitude(StatusEffectType.AttackBuff);
        if (soulEnemy != null) value += EnemySoulUtility.Resolve(soulEnemy).AttackBonus;
        return Mathf.Max(1f, value);
    }

    private float GetPlayerArmor()
    {
        float value = currentClass != null ? currentClass.initialArmor : 0f;
        value += SumEquipment(item => item.armorBonus);
        value += SumBuff(buff => buff.armorBonus);
        value += GetPlayerStatusMagnitude(StatusEffectType.DefenseBuff);
        if (soulEnemy != null) value += EnemySoulUtility.Resolve(soulEnemy).ArmorBonus;
        return Mathf.Max(0f, value);
    }

    private float GetPlayerSpeed()
    {
        float value = currentClass != null ? currentClass.initialSpeed : 5f;
        value += SumEquipment(item => item.speedBonus);
        value += SumBuff(buff => buff.speedBonus);
        value += GetPlayerStatusMagnitude(StatusEffectType.SpeedBuff);
        if (soulEnemy != null) value += EnemySoulUtility.Resolve(soulEnemy).SpeedBonus;
        return Mathf.Max(0.25f, value);
    }

    private float GetPlayerCritChance()
    {
        float value = currentClass != null ? currentClass.initialCritChance : 0.05f;
        value += SumBuff(buff => buff.critChanceBonus);
        return Mathf.Clamp01(value);
    }

    private float GetPlayerCritDamage()
    {
        float value = currentClass != null ? currentClass.initialCritDamage : 1.5f;
        value += SumBuff(buff => buff.critDamageBonus);
        return Mathf.Max(1f, value);
    }

    private float GetPlayerDodge()
    {
        float value = currentClass != null ? currentClass.initialDodgeRate : 0.05f;
        value += SumBuff(buff => buff.dodgeBonus);
        return Mathf.Clamp01(value);
    }

    private float GetPlayerAccuracy()
    {
        float value = currentClass != null ? currentClass.initialAccuracy : 0.95f;
        if (HasPlayerStatus(StatusEffectType.Blind)) value *= 0.5f;
        return Mathf.Clamp01(value);
    }

    private float GetEnemyAccuracy()
    {
        float value = currentEnemySource != null ? currentEnemySource.accuracy : 0.9f;
        if (HasEnemyWeaponEffect(WeaponEffect.Blind)) value *= 0.5f;
        return Mathf.Clamp01(value);
    }

    private float GetEnemySpeed()
    {
        float baseSpeed = currentEnemySource != null ? currentEnemySource.speed : 4f;
        if (IsEnemyStunned()) return 0.25f;
        return Mathf.Max(0.25f, baseSpeed * (1f + (saveData != null ? saveData.currentFloor : 1) * 0.035f));
    }

    private float SumEquipment(Func<ItemConfig, float> selector)
    {
        float total = 0f;
        foreach (ItemConfig item in equippedItems.Values)
        {
            if (item != null) total += selector(item);
        }
        return total;
    }

    private float SumBuff(Func<EndlessBuffDefinition, float> selector)
    {
        float total = 0f;
        foreach (KeyValuePair<string, int> pair in buffStacks)
        {
            EndlessBuffDefinition buff = FindBuff(pair.Key);
            if (buff != null) total += selector(buff) * Mathf.Max(1, pair.Value);
        }
        return total;
    }

    private int GetCombatGoldReward()
    {
        int baseGold = currentEnemySource != null ? UnityEngine.Random.Range(currentEnemySource.minGoldReward, Mathf.Max(currentEnemySource.minGoldReward + 1, currentEnemySource.maxGoldReward + 1)) : 8;
        float multiplier = 1f + (saveData != null ? saveData.currentFloor : 1) * 0.08f;
        if (currentNodeType == EndlessNodeType.Elite) multiplier *= 1.75f;
        if (currentNodeType == EndlessNodeType.Boss) multiplier *= 3.25f;
        return Mathf.Max(1, Mathf.RoundToInt(baseGold * multiplier));
    }

    private void AddGold(int amount)
    {
        if (saveData == null) return;
        saveData.gold = Mathf.Max(0, saveData.gold + Mathf.Max(0, amount));
    }

    private void HealPlayer(float amount)
    {
        playerHp = Mathf.Min(GetPlayerMaxHp(), playerHp + Mathf.Max(0f, amount));
        if (saveData != null) saveData.currentHp = playerHp;
    }

    private void Save()
    {
        if (saveData == null || currentSlot < 0) return;
        saveData.currentHp = playerHp;
        EndlessDungeonSaveManager.Save(currentSlot, saveData);
    }

    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel == null) return;

        panel.SetActive(active);
        CanvasGroup group = panel.GetComponent<CanvasGroup>();
        if (group == null) return;

        group.alpha = active ? 1f : 0f;
        group.interactable = active;
        group.blocksRaycasts = active;
    }

    private string BuildSaveSlotText(int slot, EndlessDungeonSaveManager.SaveData data)
    {
        string status = data.activeRun ? "continue" : "ended - click for new run";
        return $"Slot {slot + 1}\n{SafeName(data.playerName, data.className)} ({SafeName(data.className, "class")})\nFloor {data.currentFloor} | Best {data.highestFloor}\n{status}";
    }

    private string BuildEquipmentText()
    {
        if (equippedItems.Count == 0) return "equipment: empty";

        List<string> lines = new List<string> { "equipment:" };
        foreach (KeyValuePair<EquipmentSlot, ItemConfig> pair in equippedItems)
        {
            if (pair.Value == null) continue;
            lines.Add($"{pair.Key}: {pair.Value.itemName}");
        }
        return string.Join("\n", lines);
    }

    private string BuildBuffText()
    {
        if (buffStacks.Count == 0) return "buffs: empty";

        List<string> lines = new List<string> { "buffs:" };
        foreach (KeyValuePair<string, int> pair in buffStacks)
        {
            EndlessBuffDefinition buff = FindBuff(pair.Key);
            lines.Add($"{SafeName(buff != null ? buff.displayName : pair.Key, "buff")} x{Mathf.Max(1, pair.Value)}");
        }
        return string.Join("\n", lines);
    }

    private string BuildBuffDescription(EndlessBuffDefinition buff)
    {
        if (buff == null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(buff.description)) return buff.description.Trim();

        List<string> lines = new List<string>();
        AppendBonus(lines, "max hp", buff.maxHpBonus);
        AppendBonus(lines, "attack", buff.attackBonus);
        AppendBonus(lines, "armor", buff.armorBonus);
        AppendBonus(lines, "pen", buff.armorPenetrationBonus);
        AppendBonus(lines, "speed", buff.speedBonus);
        if (buff.critChanceBonus > 0f) lines.Add($"+{Mathf.RoundToInt(buff.critChanceBonus * 100f)}% crit");
        if (buff.dodgeBonus > 0f) lines.Add($"+{Mathf.RoundToInt(buff.dodgeBonus * 100f)}% dodge");
        return lines.Count > 0 ? string.Join(", ", lines) : "Gain a run buff.";
    }

    private void AppendBonus(List<string> lines, string label, float amount)
    {
        if (Mathf.Approximately(amount, 0f)) return;
        lines.Add($"{GameTextFormatter.FormatSignedWhole(amount)} {label}");
    }

    private string BuildEndlessSkillChoiceDescription(CombatSkillDefinition skill)
    {
        if (skill == null) return "Equip a run gacha skill.";

        List<string> lines = new List<string>();
        if (!string.IsNullOrWhiteSpace(skill.description))
        {
            lines.Add(skill.description.Trim());
        }
        else
        {
            lines.Add(BuildEndlessSkillEffectLine(skill));
        }

        lines.Add($"Trigger {Mathf.RoundToInt(Mathf.Clamp01(skill.triggerChance) * 100f)}% | CD {GameTextFormatter.FormatSeconds(skill.cooldown)}");
        return string.Join("\n", lines);
    }

    private string BuildEndlessSkillEffectLine(CombatSkillDefinition skill)
    {
        if (skill == null) return string.Empty;

        switch (skill.effectType)
        {
            case CombatSkillEffectType.MultiHit:
                return $"{Mathf.Max(1, skill.hitCount)} hits";
            case CombatSkillEffectType.Heal:
                return "heal";
            case CombatSkillEffectType.ApplyStatus:
                return skill.statusEffect == StatusEffectType.None ? "status hit" : skill.statusEffect.ToString();
            case CombatSkillEffectType.CleanseSelf:
                return "cleanse";
            case CombatSkillEffectType.BuffSelf:
                return skill.statusEffect == StatusEffectType.None ? "self buff" : $"{skill.statusEffect} buff";
            default:
                return "damage";
        }
    }

    private int GetSkillPriceBonus(CombatSkillDefinition skill)
    {
        return skill != null ? GetSkillRarityPriceBonus(skill.rarity) : 0;
    }

    private int GetSkillRarityPriceBonus(SkillRarity rarity)
    {
        switch (rarity)
        {
            case SkillRarity.C: return 12;
            case SkillRarity.B: return 28;
            case SkillRarity.A: return 52;
            case SkillRarity.S: return 90;
            case SkillRarity.SS: return 140;
            default: return 0;
        }
    }

    private int GetRarityPriceBonus(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return 12;
            case UpgradeRarity.Epic: return 30;
            case UpgradeRarity.Legend: return 55;
            case UpgradeRarity.Ancient: return 75;
            case UpgradeRarity.Mythic: return 100;
            default: return 0;
        }
    }

    private UpgradeRarity ConvertSkillRarity(SkillRarity rarity)
    {
        switch (rarity)
        {
            case SkillRarity.C: return UpgradeRarity.Rare;
            case SkillRarity.B: return UpgradeRarity.Epic;
            case SkillRarity.A: return UpgradeRarity.Legend;
            case SkillRarity.S: return UpgradeRarity.Ancient;
            case SkillRarity.SS: return UpgradeRarity.Mythic;
            default: return UpgradeRarity.Common;
        }
    }

    private EndlessBuffDefinition FindBuff(string buffId)
    {
        string id = NormalizeBuffId(buffId);
        for (int i = 0; i < buffCatalog.Count; i++)
        {
            if (string.Equals(NormalizeBuffId(buffCatalog[i]), id, StringComparison.OrdinalIgnoreCase)) return buffCatalog[i];
        }
        return null;
    }

    private string NormalizeBuffId(EndlessBuffDefinition buff)
    {
        if (buff == null) return string.Empty;
        return NormalizeBuffId(!string.IsNullOrWhiteSpace(buff.buffId) ? buff.buffId : buff.displayName);
    }

    private string NormalizeBuffId(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "buff";
        return value.Trim().ToLowerInvariant().Replace(" ", "_");
    }

    private CharacterClassConfig FindClass(string className)
    {
        CharacterClassConfig[] classes = getClasses?.Invoke();
        if (classes == null) return null;

        for (int i = 0; i < classes.Length; i++)
        {
            CharacterClassConfig config = classes[i];
            if (config != null && string.Equals(config.className, className, StringComparison.OrdinalIgnoreCase)) return config;
        }

        return null;
    }

    private CharacterClassConfig FirstClass()
    {
        CharacterClassConfig[] classes = getClasses?.Invoke();
        if (classes == null) return null;
        for (int i = 0; i < classes.Length; i++)
        {
            if (classes[i] != null) return classes[i];
        }
        return null;
    }

    private EnemyConfig FindEnemyByName(string enemyName)
    {
        List<EnemyConfig> enemies = GetSoulEnemyPool();
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null && string.Equals(enemies[i].enemyName, enemyName, StringComparison.OrdinalIgnoreCase)) return enemies[i];
        }
        return null;
    }

    private ItemConfig FindItemByName(string itemName)
    {
        List<ItemConfig> items = GetEquipmentPool();
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && string.Equals(items[i].itemName, itemName, StringComparison.OrdinalIgnoreCase)) return items[i];
        }
        return null;
    }

    private EndlessRuntimeNode FindNodeByRefIndex(int refIndex)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i] != null && nodes[i].refIndex == refIndex) return nodes[i];
        }
        return null;
    }

    private bool IsNodeSelectable(EndlessRuntimeNode node)
    {
        if (node == null || saveData == null || !saveData.activeRun) return false;

        if (IsGroupedMapMode())
        {
            if (node.type == EndlessNodeType.Boss) return HasBossNode() && saveData.routeColumn >= GetRouteColumnCount() - 1;
            // Endless columns branch fully: any selected note opens all 3 notes in the next column.
            return node.column == saveData.routeColumn + 1;
        }

        return node.IsSelectable(saveData.routeColumn, saveData.routeRow, GetRouteColumnCount());
    }

    private bool IsGroupedMapMode()
    {
        return refs != null && refs.nodeGroups != null && GetConfiguredNodeGroupCount() > 0;
    }

    private int BuildGroupedRefIndex(int groupIndex, int slotIndex)
    {
        return GroupedNodeIndexOffset + groupIndex * Rows + slotIndex;
    }

    private int GetConfiguredNodeGroupCount()
    {
        if (refs == null || refs.nodeGroups == null) return 0;

        int count = 0;
        for (int i = 0; i < refs.nodeGroups.Length; i++)
        {
            if (GetNodeGroupSlotCount(refs.nodeGroups[i]) > 0) count = i + 1;
        }

        return count;
    }

    private int GetNodeGroupSlotCount(GameSceneUIStyler.EndlessNodeGroupRefs group)
    {
        if (group == null) return 0;
        if (group.noteRefs == null || group.noteRefs.Length == 0) return 0;

        int count = 0;
        int maxSlots = Mathf.Min(Rows, group.noteRefs.Length);
        for (int i = 0; i < maxSlots; i++)
        {
            if (HasNodeRef(group.noteRefs[i])) count = i + 1;
        }

        return count;
    }

    private bool HasBossNode()
    {
        if (refs == null) return false;
        return HasNodeRef(refs.bossNodeRef);
    }

    private bool HasNodeRef(GameSceneUIStyler.EndlessNodeRefs nodeRefs)
    {
        return nodeRefs != null &&
               (nodeRefs.button != null ||
                nodeRefs.iconImage != null);
    }

    private GameSceneUIStyler.EndlessNodeRefs GetNodeRefsFromGroup(GameSceneUIStyler.EndlessNodeGroupRefs group, int slotIndex)
    {
        if (group == null || group.noteRefs == null || slotIndex < 0 || slotIndex >= group.noteRefs.Length) return null;
        return group.noteRefs[slotIndex];
    }

    private void SetNodeGroupActive(GameSceneUIStyler.EndlessNodeGroupRefs group, bool active)
    {
        if (group == null) return;
        if (group.groupObject != null)
        {
            group.groupObject.SetActive(active);
            return;
        }

        int slotCount = GetNodeGroupSlotCount(group);
        for (int i = 0; i < slotCount; i++)
        {
            GameSceneUIStyler.EndlessNodeRefs nodeRefs = GetNodeRefsFromGroup(group, i);
            if (nodeRefs != null) SetNodeRefVisible(nodeRefs, active);
        }
    }

    private void BindGroupedNodeButtons()
    {
        if (!IsGroupedMapMode()) return;

        for (int groupIndex = 0; groupIndex < refs.nodeGroups.Length; groupIndex++)
        {
            GameSceneUIStyler.EndlessNodeGroupRefs group = refs.nodeGroups[groupIndex];
            int slotCount = GetNodeGroupSlotCount(group);
            for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
            {
                int refIndex = BuildGroupedRefIndex(groupIndex, slotIndex);
                GameSceneUIStyler.EndlessNodeRefs nodeRefs = GetNodeRefsFromGroup(group, slotIndex);
                if (nodeRefs != null && nodeRefs.button != null) BindButton(nodeRefs.button, () => SelectNode(refIndex), false);
            }
        }

        if (refs.bossNodeRef != null && refs.bossNodeRef.button != null)
        {
            BindButton(refs.bossNodeRef.button, () => SelectNode(GroupedBossRefIndex), false);
        }
    }

    private int GetRouteColumnCount()
    {
        if (routeColumnCount > 0) return routeColumnCount;
        return Mathf.Max(1, GetConfiguredNodeGroupCount());
    }

    private Sprite GetNodeIcon(EndlessNodeType type)
    {
        if (refs == null) return null;
        switch (type)
        {
            case EndlessNodeType.Start: return refs.startIcon;
            case EndlessNodeType.Combat: return refs.combatIcon;
            case EndlessNodeType.Elite: return refs.eliteIcon != null ? refs.eliteIcon : refs.combatIcon;
            case EndlessNodeType.Boss: return refs.bossIcon;
            case EndlessNodeType.Shop: return refs.shopIcon;
            case EndlessNodeType.Buff: return refs.buffIcon;
            case EndlessNodeType.Skill: return refs.skillIcon;
            case EndlessNodeType.Soul: return refs.soulIcon;
            case EndlessNodeType.Heal: return refs.healIcon;
            case EndlessNodeType.Treasure: return refs.treasureIcon;
            default: return null;
        }
    }

    private string GetEnemyName(EnemyConfig enemy)
    {
        return SafeName(enemy != null ? enemy.enemyName : null, "enemy");
    }

    private string SafeName(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private void TickSkillCooldowns(float deltaTime)
    {
        if (skillCooldowns.Count == 0) return;
        List<string> keys = new List<string>(skillCooldowns.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            skillCooldowns[keys[i]] = Mathf.Max(0f, skillCooldowns[keys[i]] - deltaTime);
        }
    }

    private void SetBar(GameSceneUIStyler.GameHudBars bars, float current, float max, bool visible)
    {
        if (bars == null) return;
        if (bars.hpSlider != null)
        {
            bars.hpSlider.gameObject.SetActive(visible);
            bars.hpSlider.maxValue = Mathf.Max(1f, max);
            bars.hpSlider.value = Mathf.Clamp(current, 0f, Mathf.Max(1f, max));
        }
        if (bars.hpLabel != null)
        {
            bars.hpLabel.gameObject.SetActive(visible);
            bars.hpLabel.text = visible ? $"{GameTextFormatter.FormatWholeNonZero(current)}/{GameTextFormatter.FormatWholeNonZero(max)}" : "";
        }
        if (bars.expSlider != null) bars.expSlider.gameObject.SetActive(false);
        if (bars.expLabel != null) bars.expLabel.gameObject.SetActive(false);
        if (bars.cadenceSlider != null) bars.cadenceSlider.gameObject.SetActive(visible);
        if (bars.cadenceLabel != null) bars.cadenceLabel.gameObject.SetActive(false);
    }

    private void RestoreStoryBattlePanelVisibility(GameSceneUIStyler.CombatPanelRefs combatRefs)
    {
        if (combatRefs == null) return;

        SetSafeActive(combatRefs.playerNameText != null ? combatRefs.playerNameText.gameObject : null, true);
        SetSafeActive(combatRefs.playerLevelText != null ? combatRefs.playerLevelText.gameObject : null, true);
        SetSafeActive(combatRefs.playerAttackText != null ? combatRefs.playerAttackText.gameObject : null, true);
        SetSafeActive(combatRefs.playerImage != null ? combatRefs.playerImage.gameObject : null, true);
        SetHudBarObjectsVisible(combatRefs.playerBars, true, true);

        SetSafeActive(combatRefs.enemyNameText != null ? combatRefs.enemyNameText.gameObject : null, true);
        SetSafeActive(combatRefs.enemyLevelText != null ? combatRefs.enemyLevelText.gameObject : null, true);
        SetSafeActive(combatRefs.enemyAttackText != null ? combatRefs.enemyAttackText.gameObject : null, true);
        SetSafeActive(combatRefs.enemyImage != null ? combatRefs.enemyImage.gameObject : null, true);
        SetHudBarObjectsVisible(combatRefs.enemyBars, true, false);

        SetSafeActive(combatRefs.playerStatusGrid != null ? combatRefs.playerStatusGrid.gameObject : null, true);
        SetSafeActive(combatRefs.enemyStatusGrid != null ? combatRefs.enemyStatusGrid.gameObject : null, true);
        SetSafeActive(combatRefs.quickUseButton != null ? combatRefs.quickUseButton.gameObject : null, true);
        SetSafeActive(combatRefs.quickUseImage != null ? combatRefs.quickUseImage.gameObject : null, true);
    }

    private void SetHudBarObjectsVisible(GameSceneUIStyler.GameHudBars bars, bool visible, bool includeExp)
    {
        if (bars == null) return;

        SetSafeActive(bars.hpSlider != null ? bars.hpSlider.gameObject : null, visible);
        SetSafeActive(bars.hpLabel != null ? bars.hpLabel.gameObject : null, visible);
        SetSafeActive(bars.cadenceSlider != null ? bars.cadenceSlider.gameObject : null, visible);
        SetSafeActive(bars.cadenceLabel != null ? bars.cadenceLabel.gameObject : null, visible);
        SetSafeActive(bars.expSlider != null ? bars.expSlider.gameObject : null, visible && includeExp);
        SetSafeActive(bars.expLabel != null ? bars.expLabel.gameObject : null, visible && includeExp);
    }

    private void RefreshEndlessQuickUsePlaceholder(GameSceneUIStyler.CombatPanelRefs combatRefs)
    {
        if (combatRefs == null) return;

        if (combatRefs.quickUseButton != null)
        {
            combatRefs.quickUseButton.gameObject.SetActive(true);
            combatRefs.quickUseButton.interactable = false;
        }

        if (combatRefs.quickUseImage != null)
        {
            combatRefs.quickUseImage.gameObject.SetActive(true);
            GameSceneUIStyler.SetItemIcon(combatRefs.quickUseImage, null);
        }

        if (combatRefs.quickUseQuantityText != null)
        {
            combatRefs.quickUseQuantityText.text = "";
            combatRefs.quickUseQuantityText.gameObject.SetActive(false);
        }

        if (combatRefs.quickUseCooldownText != null)
        {
            combatRefs.quickUseCooldownText.text = "";
            combatRefs.quickUseCooldownText.gameObject.SetActive(false);
        }
    }

    private float GetPlayerCadenceNormalized()
    {
        if (!combatActive) return 0f;
        float interval = Mathf.Max(0.35f, BaseActionSeconds / Mathf.Max(0.25f, GetPlayerSpeed()));
        return Mathf.Clamp01(playerActionTimer / interval);
    }

    private float GetEnemyCadenceNormalized()
    {
        if (!combatActive) return 0f;
        if (enemyStunTimer > 0f) return 0f;
        float interval = Mathf.Max(0.45f, BaseActionSeconds / Mathf.Max(0.25f, GetEnemySpeed()));
        return Mathf.Clamp01(enemyActionTimer / interval);
    }

    private int GetEndlessBattleBackgroundIndex()
    {
        return Mathf.Max(1, saveData != null ? saveData.currentFloor : 1);
    }

    private void ClearChildren(Transform parent)
    {
        if (parent == null) return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child != null) UnityEngine.Object.Destroy(child.gameObject);
        }
    }

    private void SetIcon(Image image, Sprite sprite)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.color = sprite != null ? Color.white : Color.clear;
        image.preserveAspect = true;
    }

    private void SetNotice(string message)
    {
        if (refs != null && refs.noticeText != null) refs.noticeText.text = message ?? string.Empty;
    }

    private void SetShopNotice(string message)
    {
        if (refs != null && refs.shopRefs != null && refs.shopRefs.noticeText != null) refs.shopRefs.noticeText.text = message ?? string.Empty;
        SetNotice(message);
    }

    private void SetPlayerAction(string message)
    {
        if (refs != null && refs.overlayRefs != null && refs.overlayRefs.playerActionText != null) refs.overlayRefs.playerActionText.text = message ?? string.Empty;
    }

    private void SetEnemyAction(string message)
    {
        if (refs != null && refs.overlayRefs != null && refs.overlayRefs.enemyActionText != null) refs.overlayRefs.enemyActionText.text = message ?? string.Empty;
    }

    private void SetSafeActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    private void BindButton(Button button, UnityEngine.Events.UnityAction action, bool installChildGraphicState = true)
    {
        if (button == null || action == null) return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
        if (installChildGraphicState) ButtonChildGraphicState.Ensure(button);
    }

    private void ConfigureStaticUI()
    {
        if (refs == null) return;
        EnsureNodeGroupRefs();
        if (refs.panelObject != null) SetPanelActive(refs.panelObject, false);
        if (refs.battlePanelObject != null) SetPanelActive(refs.battlePanelObject, false);
        if (refs.shopRefs != null && refs.shopRefs.panelObject != null) SetPanelActive(refs.shopRefs.panelObject, false);
        HideConfiguredMapRefs();
    }

    private void EnsureNodeGroupRefs()
    {
        if (refs == null) return;
        if (refs.startNodeRef == null) refs.startNodeRef = new GameSceneUIStyler.EndlessNodeRefs();
        if (refs.bossNodeRef == null) refs.bossNodeRef = new GameSceneUIStyler.EndlessNodeRefs();
        if (refs.nodeGroups == null || refs.nodeGroups.Length == 0) return;

        for (int groupIndex = 0; groupIndex < refs.nodeGroups.Length; groupIndex++)
        {
            GameSceneUIStyler.EndlessNodeGroupRefs group = refs.nodeGroups[groupIndex];
            if (group == null) continue;

            if (group.noteRefs == null || group.noteRefs.Length != Rows)
            {
                GameSceneUIStyler.EndlessNodeRefs[] resizedRefs = new GameSceneUIStyler.EndlessNodeRefs[Rows];
                if (group.noteRefs != null)
                {
                    int copyCount = Mathf.Min(group.noteRefs.Length, resizedRefs.Length);
                    for (int i = 0; i < copyCount; i++) resizedRefs[i] = group.noteRefs[i];
                }

                group.noteRefs = resizedRefs;
            }

            for (int slotIndex = 0; slotIndex < group.noteRefs.Length; slotIndex++)
            {
                if (group.noteRefs[slotIndex] == null) group.noteRefs[slotIndex] = new GameSceneUIStyler.EndlessNodeRefs();
            }
        }
    }

    private void HideConfiguredMapRefs()
    {
        if (refs == null) return;
        SetNodeRefVisible(refs.startNodeRef, false);
        SetNodeRefVisible(refs.bossNodeRef, false);
        if (refs.nodeGroups == null) return;

        for (int groupIndex = 0; groupIndex < refs.nodeGroups.Length; groupIndex++)
        {
            SetNodeGroupActive(refs.nodeGroups[groupIndex], false);
        }
    }

    private void SetNodeRefVisible(GameSceneUIStyler.EndlessNodeRefs nodeRefs, bool active)
    {
        if (nodeRefs == null) return;

        if (nodeRefs.button != null) nodeRefs.button.gameObject.SetActive(active);
        if (nodeRefs.iconImage != null) nodeRefs.iconImage.gameObject.SetActive(active);
    }

    private void SetNodeRefInteractable(GameSceneUIStyler.EndlessNodeRefs nodeRefs, bool interactable)
    {
        if (nodeRefs == null) return;
        if (nodeRefs.button != null) nodeRefs.button.interactable = interactable;
    }

    private sealed class EndlessRuntimeNode
    {
        public int refIndex;
        public EndlessNodeType type;
        public int column;
        public int row;

        public bool IsSelectable(int currentColumn, int currentRow, int routeColumnCount)
        {
            if (type == EndlessNodeType.Start || type == EndlessNodeType.None) return false;
            if (type == EndlessNodeType.Boss) return currentColumn >= routeColumnCount - 1;
            if (column != currentColumn + 1) return false;
            if (currentColumn < 0) return true;
            return Mathf.Abs(row - currentRow) <= 1;
        }
    }

    public sealed class BattleEffectHooks
    {
        public Action<string> triggerPlayerAttack;
        public Action<string> triggerEnemyAttack;
        public Action<float, bool> triggerPlayerHit;
        public Action<float, bool> triggerEnemyHit;
        public Action onEnemyDeath;
        public Action onPlayerDeath;
        public Action onMiss;
        public Action<bool> triggerMissPopup;
        public Action<StatusEffectType, bool> triggerStatusEffectPopup;
        public Action<WeaponEffect, bool> triggerWeaponEffectPopup;
        public Action<IReadOnlyList<ActiveEffect>, IReadOnlyList<ActiveWeaponEffect>> refreshStatusIcons;
        public Action<SkillCinematicRequest> playSkillCinematic;
        public Action<Action<QuickTimeResult>> requestQuickTimeEvent;
    }

    private sealed class EndlessRuntimeShopOffer
    {
        public EndlessShopOfferType type;
        public ItemConfig item;
        public CombatSkillDefinition skill;
        public EnemyConfig soulEnemy;
        public EndlessBuffDefinition buff;
        public int price;
        public bool sold;

        public string DisplayName
        {
            get
            {
                switch (type)
                {
                    case EndlessShopOfferType.Equipment: return item != null ? item.itemName : "Equipment";
                    case EndlessShopOfferType.Skill: return CombatSkillUtility.ResolveName(skill);
                    case EndlessShopOfferType.Soul: return soulEnemy != null ? EnemySoulUtility.Resolve(soulEnemy).DisplayName : "Soul";
                    case EndlessShopOfferType.Buff: return buff != null ? buff.displayName : "Buff";
                    default: return "Offer";
                }
            }
        }

        public string Detail
        {
            get
            {
                switch (type)
                {
                    case EndlessShopOfferType.Equipment: return item != null ? $"{item.slot} | atk {GameTextFormatter.FormatSignedWhole(item.attackBonus)} hp {GameTextFormatter.FormatSignedWhole(item.hpBonus)}" : "";
                    case EndlessShopOfferType.Skill: return skill != null ? CombatSkillUtility.Describe(skill) : "";
                    case EndlessShopOfferType.Soul: return soulEnemy != null ? EnemySoulUtility.Resolve(soulEnemy).Description : "";
                    case EndlessShopOfferType.Buff: return buff != null ? buff.description : "";
                    default: return "";
                }
            }
        }

        public Sprite Icon
        {
            get
            {
                switch (type)
                {
                    case EndlessShopOfferType.Equipment: return item != null ? item.itemIcon : null;
                    case EndlessShopOfferType.Skill: return skill != null ? skill.icon : null;
                    case EndlessShopOfferType.Soul: return soulEnemy != null ? EnemySoulUtility.Resolve(soulEnemy).Icon : null;
                    case EndlessShopOfferType.Buff: return buff != null ? buff.icon : null;
                    default: return null;
                }
            }
        }
    }
}
