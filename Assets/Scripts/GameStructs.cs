using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LootDrop
{
    public ItemConfig item;
    [Range(0f, 1f)]
    public float dropChance = 0.1f; 
}

[Serializable]
public class UpgradeOption
{
    public StatUpgradeType statType;
    public float amount; 
    public float weight = 10f; 
    public UpgradeRarity rarity = UpgradeRarity.Common;
    public string specialId;
    public string displayName;
    public string description;
}

[Serializable]
public class ChoicePanelOption
{
    public string title;
    [TextArea(2, 5)]
    public string description;
    public UpgradeRarity rarity = UpgradeRarity.Common;
    public string rarityLabelOverride;
    public string rarityHexOverride;
}

[Serializable]
public class EndlessBuffDefinition
{
    public string buffId;
    public string displayName;
    [TextArea(2, 5)]
    public string description;
    public Sprite icon;
    public UpgradeRarity rarity = UpgradeRarity.Common;
    [Min(0f)] public float weight = 10f;
    public float maxHpBonus;
    public float attackBonus;
    public float armorBonus;
    public float armorPenetrationBonus;
    public float speedBonus;
    [Range(0f, 1f)] public float critChanceBonus;
    [Range(0f, 2f)] public float critDamageBonus;
    [Range(0f, 1f)] public float dodgeBonus;
    [Range(0f, 1f)] public float effectResistanceBonus;
}

public static class UpgradeOptionMetadata
{
    public static void Decorate(UpgradeOption[] options)
    {
        if (options == null) return;

        for (int i = 0; i < options.Length; i++)
        {
            Decorate(options[i]);
        }
    }

    public static void Decorate(UpgradeOption option)
    {
        if (option == null || !string.IsNullOrWhiteSpace(option.specialId)) return;

        option.rarity = InferRarity(option);

        if (string.IsNullOrWhiteSpace(option.displayName))
        {
            option.displayName = BuildDisplayName(option);
        }

        if (string.IsNullOrWhiteSpace(option.description))
        {
            option.description = BuildDescription(option);
        }
    }

    public static UpgradeRarity InferRarity(UpgradeOption option)
    {
        if (option == null) return UpgradeRarity.Common;
        if (!string.IsNullOrWhiteSpace(option.specialId)) return UpgradeRarity.Legend;
        if (option.weight <= 1.5f) return UpgradeRarity.Epic;
        if (option.weight <= 6f) return UpgradeRarity.Rare;
        return UpgradeRarity.Common;
    }

    public static string BuildDisplayName(UpgradeOption option)
    {
        if (option == null) return "Upgrade";

        switch (option.statType)
        {
            case StatUpgradeType.MaxHP: return "Vitality";
            case StatUpgradeType.Attack: return "Ferocity";
            case StatUpgradeType.Armor: return "Iron Guard";
            case StatUpgradeType.ArmorPenetration: return "Sunder";
            case StatUpgradeType.Speed: return "Swiftness";
            case StatUpgradeType.CritChance: return "Critical Eye";
            case StatUpgradeType.CritDamage: return "Executioner";
            case StatUpgradeType.DoubleAttackRate: return "Twin Assault";
            case StatUpgradeType.DodgeRate: return "Shadowstep";
            case StatUpgradeType.Accuracy: return "Precision";
            case StatUpgradeType.EffectResistance: return "Steadfast";
            default: return option.statType.ToString();
        }
    }

    public static string BuildDescription(UpgradeOption option)
    {
        if (option == null) return "";

        string amount = FormatAmount(option);
        switch (option.statType)
        {
            case StatUpgradeType.MaxHP: return $"Increase base max HP by {amount}.";
            case StatUpgradeType.Attack: return $"Increase base attack by {amount}.";
            case StatUpgradeType.Armor: return $"Increase base defense by {amount}.";
            case StatUpgradeType.ArmorPenetration: return $"Increase armor penetration by {amount}.";
            case StatUpgradeType.Speed: return $"Increase base speed by {amount}.";
            case StatUpgradeType.CritChance: return $"Increase critical chance by {amount}.";
            case StatUpgradeType.CritDamage: return $"Increase critical damage by {amount}.";
            case StatUpgradeType.DoubleAttackRate: return $"Increase double attack chance by {amount}.";
            case StatUpgradeType.DodgeRate: return $"Increase dodge chance by {amount}.";
            case StatUpgradeType.Accuracy: return $"Increase accuracy by {amount}.";
            case StatUpgradeType.EffectResistance: return $"Increase effect resistance by {amount}.";
            default: return $"Improve {option.statType} by {amount}.";
        }
    }

    public static string FormatAmount(UpgradeOption option)
    {
        if (option == null) return "0";

        if (option.statType == StatUpgradeType.CritChance ||
            option.statType == StatUpgradeType.CritDamage ||
            option.statType == StatUpgradeType.DoubleAttackRate ||
            option.statType == StatUpgradeType.DodgeRate ||
            option.statType == StatUpgradeType.Accuracy ||
            option.statType == StatUpgradeType.EffectResistance)
        {
            return $"{Mathf.RoundToInt(option.amount * 100)}%";
        }

        return GameTextFormatter.FormatWholeNonZero(option.amount);
    }
}

// Skill tree node config with weighted generation.
[Serializable]
public class SkillNodeConfig
{
    public StatUpgradeType statType;
    public float amount; 
    
    [Header("Tree Spawn Weight")]
    [Tooltip("Higher values make this node appear more often in the generated grid.")]
    public int weight = 10; 
}

[Serializable]
public class GameAreaDefinition
{
    public GameArea area;
    public string displayName;
    public bool hasEnemies = true;
    public EnemyConfig[] possibleEnemies;
    public int requiredPreviousAreaIndex = -1;
    public bool requireAllUniqueEnemiesDefeated = false;
    [Min(0)]
    public int requiredKillsPerEnemyToUnlock = 8;
    public EnemyConfig bossEnemy;
}

[Serializable]
public class StoryPanelContent
{
    public string title;
    [TextArea(3, 8)]
    public string body;
    public Sprite background;
}

[Serializable]
public class FixedShopDefinition
{
    public string shopName;
    public ItemConfig[] stock;
}

[Serializable]
public class NamedCountEntry
{
    public string name;
    public int count;
}

[Serializable]
public class BossSkillDefinition
{
    public string skillName;
    [TextArea(2, 4)]
    public string description;
    [Min(0.5f)]
    public float cooldown = 8f;
    [Range(0f, 1f)]
    public float triggerChance = 1f;
}

[Serializable]
public class CombatSkillDefinition
{
    public string skillId;
    public string skillName;
    [TextArea(2, 5)]
    public string description;
    public SkillRarity rarity = SkillRarity.D;
    public Sprite icon;
    public CombatSkillEffectType effectType = CombatSkillEffectType.Damage;
    public StatusEffectType statusEffect = StatusEffectType.None;
    [Range(0f, 1f)]
    public float triggerChance = 0.04f;
    [Min(0.5f)]
    public float cooldown = 9f;
    [Min(0.1f)]
    public float castDuration = 0.85f;
    [Min(0f)]
    public float powerMultiplier = 1.15f;
    [Min(1)]
    public int hitCount = 1;
    [Min(0f)]
    public float flatPower = 0f;
    [Min(0f)]
    public float statusDuration = 3f;
    [Min(0f)]
    public float statusMagnitude = 0f;
}

[Serializable]
public class SavedSkillLoadoutData
{
    public List<string> unlockedSkillIds = new List<string>();
    public List<string> equippedSkillIds = new List<string>();
    public bool firstGachaRollUsed = false;
    public bool secondGachaRollUsed = false;
}

[Serializable]
public class SkillCinematicRequest
{
    public string skillName;
    public bool casterIsPlayer;
    public float duration = 0.85f;
}

[Serializable]
public class EnemySoulDefinition
{
    public string soulDisplayName;
    [TextArea(2, 5)]
    public string soulDescription;
    public Sprite soulImage;
    public UpgradeRarity soulRarity = UpgradeRarity.Common;
    [Range(0f, 1f)] public float unlockChanceOverride = 0f;
    public float hpBonus = 0f;
    public float attackBonus = 0f;
    public float armorBonus = 0f;
    public float armorPenetrationBonus = 0f;
    public float speedBonus = 0f;
    [Range(0f, 0.9f)] public float effectResistanceBonus = 0f;
    public WeaponEffect weaponEffect = WeaponEffect.None;
    [Range(0f, 1f)] public float effectChance = 0f;
    public float effectMagnitude = 0f;
}

[Serializable]
public class SavedSoulData
{
    public string soulId;
}

[Serializable]
public class SavedUnlockedSoulData
{
    public string soulId;
}

[Serializable]
public class RunSummaryData
{
    public string className;
    public int deepestAreaIndex;
    public string deepestAreaName;
    public int enemiesKilled;
    public int bossesDefeated;
    public int goldEarned;
    public string deathCause;
    public List<string> bossNames = new List<string>();
    public List<string> unlocks = new List<string>();
    public List<NamedCountEntry> rareDrops = new List<NamedCountEntry>();
}
