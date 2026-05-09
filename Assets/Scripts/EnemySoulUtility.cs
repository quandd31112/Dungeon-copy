using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct ResolvedSoulData
{
    public readonly string SoulId;
    public readonly string DisplayName;
    public readonly string Description;
    public readonly string SourceEnemyName;
    public readonly Sprite Icon;
    public readonly UpgradeRarity Rarity;
    public readonly float HpBonus;
    public readonly float AttackBonus;
    public readonly float ArmorBonus;
    public readonly float ArmorPenetrationBonus;
    public readonly float SpeedBonus;
    public readonly float EffectResistanceBonus;
    public readonly WeaponEffect WeaponEffect;
    public readonly float EffectChance;
    public readonly float EffectMagnitude;

    public ResolvedSoulData(
        string soulId,
        string displayName,
        string description,
        string sourceEnemyName,
        Sprite icon,
        UpgradeRarity rarity,
        float hpBonus,
        float attackBonus,
        float armorBonus,
        float armorPenetrationBonus,
        float speedBonus,
        float effectResistanceBonus,
        WeaponEffect weaponEffect,
        float effectChance,
        float effectMagnitude)
    {
        SoulId = string.IsNullOrWhiteSpace(soulId) ? string.Empty : soulId.Trim();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Unknown Soul" : displayName.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? string.Empty : description.Trim();
        SourceEnemyName = string.IsNullOrWhiteSpace(sourceEnemyName) ? "Unknown Enemy" : sourceEnemyName.Trim();
        Icon = icon;
        Rarity = rarity;
        HpBonus = hpBonus;
        AttackBonus = attackBonus;
        ArmorBonus = armorBonus;
        ArmorPenetrationBonus = armorPenetrationBonus;
        SpeedBonus = speedBonus;
        EffectResistanceBonus = effectResistanceBonus;
        WeaponEffect = weaponEffect;
        EffectChance = effectChance;
        EffectMagnitude = effectMagnitude;
    }

    public bool HasStatBonuses =>
        !Mathf.Approximately(HpBonus, 0f) ||
        !Mathf.Approximately(AttackBonus, 0f) ||
        !Mathf.Approximately(ArmorBonus, 0f) ||
        !Mathf.Approximately(ArmorPenetrationBonus, 0f) ||
        !Mathf.Approximately(SpeedBonus, 0f) ||
        !Mathf.Approximately(EffectResistanceBonus, 0f);

    public bool HasEffect => WeaponEffect != WeaponEffect.None && EffectChance > 0f;
}

public static class EnemySoulUtility
{
    public const int SoulUnlockKillRequirement = 20;
    private static readonly Dictionary<string, string[]> LegacyEnemyNameTargets = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        { "Tho dong co", new[] { "Meadow Hare" } },
        { "Nhim dong", new[] { "Field Porcupine" } },
        { "Lon rung long cung", new[] { "Bristle Boarlet" } },
        { "Cho canh gac", new[] { "Watch Hound" } },
        { "Cho dau dan", new[] { "Alpha Hound" } },
        { "Nai do", new[] { "Red Doe" } },
        { "Khi gai", new[] { "Thorn Monkey" } },
        { "Ran luc co", new[] { "Grass Viper" } },
        { "Soi xam", new[] { "Grey Wolf" } },
        { "Heo rung", new[] { "Wild Boar" } },
        { "Heo rung giap sat", new[] { "Ironback Boar" } },
        { "Huou gia", new[] { "Elder Stag" } },
        { "Dai bang vang", new[] { "Golden Eagle" } },
        { "Gau nau", new[] { "Brown Bear" } },
        { "Bo rung reu", new[] { "Mossback Bison" } },
        { "Bao may", new[] { "Clouded Leopard" } },
        { "Linh cau van", new[] { "Striped Hyena" } },
        { "Ho rang kiem", new[] { "Saber Tiger" } },
        { "Tran da", new[] { "Rock Python" } },
        { "Ca sau song Nile", new[] { "Nile Crocodile" } },
        { "Nhen me", new[] { "Broodmother Spider" } },
        { "Ech doc", new[] { "Poison Dart Frog" } },
        { "Ky nhong bun", new[] { "Mud Salamander" } },
        { "Coc nguyet am", new[] { "Hex Toad" } },
        { "Ca sawfish", new[] { "Sawfish" } },
        { "Ca map ran", new[] { "Reef Shark" } },
        { "Luon Siren", new[] { "Siren Eel" } },
        { "Leviathan", new[] { "Leviathan" } },
        { "Buom huyt gio", new[] { "Whistle Moth" } },
        { "Ky da", new[] { "Monitor Lizard" } },
        { "Soi Bac Cuc", new[] { "Arctic Wolf" } },
        { "Nhen bang", new[] { "Frost Spider" } },
        { "Heo rung ky bang ha", new[] { "Ice-Age Boar" } },
        { "Gau Bac Cuc", new[] { "Polar Bear" } },
        { "Rong lua", new[] { "Fire Dragon" } },
        { "Ho mang chua", new[] { "King Cobra" } },
        { "Huou bong ma", new[] { "Phantom Stag" } },
        { "Cho mo", new[] { "Grave Hound" } },
        { "Huou co thu", new[] { "Elderwood Stag" } },
        { "Ken ken tro", new[] { "Ash Vulture" } },
        { "Bo cap tu than", new[] { "Deathstalker Scorpion" } },
        { "Ran xuong", new[] { "Bone Serpent" } },
        { "Ky lan mat troi", new[] { "Sun Kirin" } },
        { "Chimera dem", new[] { "Night Chimera" } },
        { "Bao den bong toi", new[] { "Shadow Panther" } },
        { "Cu meo hu khong", new[] { "Void Owl" } },
        { "Ma mut hac thach", new[] { "Obsidian Mammoth" } },
        { "Hydra hu khong", new[] { "Void Hydra" } },
        { "Ghost Void", new[] { "Void Ghost" } },
        { "Axy Void", new[] { "Void Axebearer" } },
        { "Witch Void", new[] { "Void Witch" } },
        { "Knight Void", new[] { "Void Knight" } },
        { "###????", new[] { "Void Aberration" } },
        { "Titan Void", new[] { "Void Titan" } },
        { "Void's entourage", new[] { "Void Retinue" } },
    };

    public static string GetSoulId(EnemyConfig enemy)
    {
        if (enemy == null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(enemy.bossId)) return $"BOSS::{enemy.bossId.Trim().ToUpperInvariant()}";
        return $"ENEMY::{(enemy.enemyName ?? string.Empty).Trim().ToUpperInvariant()}";
    }

    public static IEnumerable<string> GetModernEnemyNames(string enemyName)
    {
        if (string.IsNullOrWhiteSpace(enemyName)) yield break;

        string trimmedName = enemyName.Trim();
        if (LegacyEnemyNameTargets.TryGetValue(trimmedName, out string[] targets) && targets != null && targets.Length > 0)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(targets[i])) yield return targets[i].Trim();
            }

            yield break;
        }

        yield return trimmedName;
    }

    public static IEnumerable<string> GetModernSoulIds(string soulId)
    {
        if (string.IsNullOrWhiteSpace(soulId)) yield break;

        string trimmedSoulId = soulId.Trim();
        const string enemyPrefix = "ENEMY::";
        if (!trimmedSoulId.StartsWith(enemyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            yield return trimmedSoulId;
            yield break;
        }

        string enemyName = trimmedSoulId.Substring(enemyPrefix.Length);
        bool migrated = false;
        foreach (string modernName in GetModernEnemyNames(enemyName))
        {
            migrated = true;
            yield return $"ENEMY::{modernName.ToUpperInvariant()}";
        }

        if (!migrated) yield return trimmedSoulId;
    }

    public static EnemyConfig FindBySoulId(string soulId, IEnumerable<EnemyConfig> enemyPool)
    {
        if (string.IsNullOrWhiteSpace(soulId) || enemyPool == null) return null;

        foreach (string modernSoulId in GetModernSoulIds(soulId))
        {
            foreach (EnemyConfig enemy in enemyPool)
            {
                if (enemy == null) continue;
                if (string.Equals(GetSoulId(enemy), modernSoulId, StringComparison.OrdinalIgnoreCase))
                {
                    return enemy;
                }
            }
        }

        return null;
    }

    public static string GetRarityLabel(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return "Rare";
            case UpgradeRarity.Epic: return "Epic";
            case UpgradeRarity.Legend: return "Legend";
            case UpgradeRarity.Ancient: return "Ancient";
            case UpgradeRarity.Mythic: return "Mythic";
            default: return "Common";
        }
    }

    public static ResolvedSoulData Resolve(EnemyConfig enemy)
    {
        if (enemy == null)
        {
            return new ResolvedSoulData(string.Empty, "Unknown Soul", string.Empty, "Unknown Enemy", null, UpgradeRarity.Common, 0f, 0f, 0f, 0f, 0f, 0f, WeaponEffect.None, 0f, 0f);
        }

        EnemySoulDefinition customSoul = enemy.soul ?? new EnemySoulDefinition();
        bool hasCustomSoul = HasCustomSoulDefinition(customSoul);

        UpgradeRarity rarity = hasCustomSoul ? customSoul.soulRarity : InferRarity(enemy);
        float rarityMultiplier = GetRarityMultiplier(rarity);

        float hpBonus = hasCustomSoul ? customSoul.hpBonus : InferHpBonus(enemy, rarityMultiplier);
        float attackBonus = hasCustomSoul ? customSoul.attackBonus : InferAttackBonus(enemy, rarityMultiplier);
        float armorBonus = hasCustomSoul ? customSoul.armorBonus : InferArmorBonus(enemy, rarityMultiplier);
        float armorPenBonus = hasCustomSoul ? customSoul.armorPenetrationBonus : InferArmorPenBonus(enemy, rarityMultiplier);
        float speedBonus = hasCustomSoul ? customSoul.speedBonus : InferSpeedBonus(enemy, rarityMultiplier);
        float effectResistanceBonus = hasCustomSoul ? customSoul.effectResistanceBonus : InferEffectResistanceBonus(enemy, rarityMultiplier);

        WeaponEffect weaponEffect = hasCustomSoul ? customSoul.weaponEffect : InferWeaponEffect(enemy);
        float effectChance = hasCustomSoul ? customSoul.effectChance : InferWeaponEffectChance(enemy, weaponEffect);
        float effectMagnitude = hasCustomSoul ? customSoul.effectMagnitude : InferWeaponEffectMagnitude(enemy, weaponEffect, rarityMultiplier);

        string displayName = !string.IsNullOrWhiteSpace(customSoul.soulDisplayName)
            ? customSoul.soulDisplayName.Trim()
            : BuildDefaultSoulName(enemy);

        string description = !string.IsNullOrWhiteSpace(customSoul.soulDescription)
            ? customSoul.soulDescription.Trim()
            : BuildDefaultDescription(enemy, rarity, hpBonus, attackBonus, armorBonus, armorPenBonus, speedBonus, effectResistanceBonus, weaponEffect, effectChance, effectMagnitude);

        Sprite soulIcon = customSoul.soulImage != null ? customSoul.soulImage : enemy.enemyImage;

        return new ResolvedSoulData(
            GetSoulId(enemy),
            displayName,
            description,
            string.IsNullOrWhiteSpace(enemy.enemyName) ? "Unknown Enemy" : enemy.enemyName.Trim(),
            soulIcon,
            rarity,
            hpBonus,
            attackBonus,
            armorBonus,
            armorPenBonus,
            speedBonus,
            Mathf.Clamp(effectResistanceBonus, 0f, 0.9f),
            weaponEffect,
            Mathf.Clamp01(effectChance),
            effectMagnitude);
    }

    public static string BuildCompactStats(ResolvedSoulData soul)
    {
        List<string> parts = new List<string>();
        AddStatPart(parts, "HP", soul.HpBonus);
        AddStatPart(parts, "ATK", soul.AttackBonus);
        AddStatPart(parts, "DEF", soul.ArmorBonus);
        AddStatPart(parts, "PEN", soul.ArmorPenetrationBonus);
        AddStatPart(parts, "SPD", soul.SpeedBonus);
        AddPercentPart(parts, "RES", soul.EffectResistanceBonus);

        if (parts.Count == 0) parts.Add("No flat stat bonus");
        if (soul.HasEffect) parts.Add(DescribeWeaponEffect(soul));
        return string.Join("\n", parts);
    }

    public static string DescribeWeaponEffect(ResolvedSoulData soul)
    {
        if (!soul.HasEffect) return "No soul effect";

        int procChance = Mathf.RoundToInt(soul.EffectChance * 100f);
        switch (soul.WeaponEffect)
        {
            case WeaponEffect.Stun:
                return $"{procChance}% chance to stun for {GameTextFormatter.FormatSeconds(soul.EffectMagnitude)}";
            case WeaponEffect.Blind:
                return $"{procChance}% chance to blind for {GameTextFormatter.FormatSeconds(soul.EffectMagnitude)}";
            case WeaponEffect.Burn:
                return $"{procChance}% chance to burn for {GameTextFormatter.FormatWholeNonZero(soul.EffectMagnitude)} HP/s";
            case WeaponEffect.Poison:
                return $"{procChance}% chance to poison for {GameTextFormatter.FormatWholeNonZero(soul.EffectMagnitude)} HP/s";
            case WeaponEffect.Bleed:
                return $"{procChance}% chance to bleed for {GameTextFormatter.FormatWholeNonZero(soul.EffectMagnitude)} HP/s";
            case WeaponEffect.Execute:
                return $"{procChance}% chance to execute below {Mathf.RoundToInt(soul.EffectMagnitude * 100f)}% HP";
            case WeaponEffect.LowHpDamageBoost:
                return $"Damage {GameTextFormatter.FormatMultiplierPercent(soul.EffectMagnitude)} while below low HP";
            case WeaponEffect.HealOverTime:
                return $"{procChance}% chance to regenerate {GameTextFormatter.FormatWholeNonZero(soul.EffectMagnitude)} HP/s";
            default:
                return $"{procChance}% chance to trigger {soul.WeaponEffect}";
        }
    }

    public static float GetUnlockChance(EnemyConfig enemy, int killCount)
    {
        if (enemy == null) return 0f;

        EnemySoulDefinition soul = enemy.soul;
        if (soul != null && soul.unlockChanceOverride > 0f)
        {
            return Mathf.Clamp01(soul.unlockChanceOverride);
        }

        int safeKills = Mathf.Max(0, killCount);
        UpgradeRarity rarity = Resolve(enemy).Rarity;
        float baseChance;
        float pityBonus;

        switch (rarity)
        {
            case UpgradeRarity.Rare:
                baseChance = 0.015f;
                pityBonus = Mathf.Min(0.02f, safeKills * 0.0002f);
                break;
            case UpgradeRarity.Epic:
                baseChance = 0.0035f;
                pityBonus = Mathf.Min(0.008f, safeKills * 0.00008f);
                break;
            case UpgradeRarity.Legend:
                baseChance = 0.00075f;
                pityBonus = Mathf.Min(0.0035f, safeKills * 0.000025f);
                break;
            case UpgradeRarity.Ancient:
                baseChance = 0.0005f;
                pityBonus = Mathf.Min(0.0025f, safeKills * 0.000018f);
                break;
            case UpgradeRarity.Mythic:
                baseChance = 0.00025f;
                pityBonus = Mathf.Min(0.0015f, safeKills * 0.000012f);
                break;
            default:
                baseChance = 0.05f;
                pityBonus = Mathf.Min(0.04f, safeKills * 0.0005f);
                break;
        }

        if (enemy.isBoss || enemy.bossArchetype != BossArchetype.None)
        {
            pityBonus *= 0.75f;
        }

        return Mathf.Clamp01(baseChance + pityBonus);
    }

    public static string FormatUnlockChancePercent(float chance)
    {
        float percent = Mathf.Max(0f, chance) * 100f;
        if (percent <= 0f) return "0%";
        if (percent < 1f) return "Under 1%";
        return $"{Mathf.RoundToInt(percent)}%";
    }

    public static WeaponEffect ConvertStatusToWeaponEffect(StatusEffectType statusEffect)
    {
        switch (statusEffect)
        {
            case StatusEffectType.Stun: return WeaponEffect.Stun;
            case StatusEffectType.Burn: return WeaponEffect.Burn;
            case StatusEffectType.Poison: return WeaponEffect.Poison;
            case StatusEffectType.Bleed: return WeaponEffect.Bleed;
            case StatusEffectType.Blind: return WeaponEffect.Blind;
            default: return WeaponEffect.None;
        }
    }

    private static bool HasCustomSoulDefinition(EnemySoulDefinition soul)
    {
        if (soul == null) return false;

        return !string.IsNullOrWhiteSpace(soul.soulDisplayName) ||
               !string.IsNullOrWhiteSpace(soul.soulDescription) ||
               soul.soulImage != null ||
               soul.soulRarity != UpgradeRarity.Common ||
               !Mathf.Approximately(soul.unlockChanceOverride, 0f) ||
               !Mathf.Approximately(soul.hpBonus, 0f) ||
               !Mathf.Approximately(soul.attackBonus, 0f) ||
               !Mathf.Approximately(soul.armorBonus, 0f) ||
               !Mathf.Approximately(soul.armorPenetrationBonus, 0f) ||
               !Mathf.Approximately(soul.speedBonus, 0f) ||
               !Mathf.Approximately(soul.effectResistanceBonus, 0f) ||
               soul.weaponEffect != WeaponEffect.None ||
               !Mathf.Approximately(soul.effectChance, 0f) ||
               !Mathf.Approximately(soul.effectMagnitude, 0f);
    }

    private static UpgradeRarity InferRarity(EnemyConfig enemy)
    {
        if (enemy == null) return UpgradeRarity.Common;
        if (enemy.isBoss || enemy.bossArchetype != BossArchetype.None) return UpgradeRarity.Legend;
        if (enemy.level >= 40) return UpgradeRarity.Epic;
        if (enemy.level >= 15) return UpgradeRarity.Rare;
        return UpgradeRarity.Common;
    }

    private static float GetRarityMultiplier(UpgradeRarity rarity)
    {
        switch (rarity)
        {
            case UpgradeRarity.Rare: return 1.2f;
            case UpgradeRarity.Epic: return 1.4f;
            case UpgradeRarity.Legend: return 1.7f;
            case UpgradeRarity.Ancient: return 2f;
            case UpgradeRarity.Mythic: return 2.4f;
            default: return 1f;
        }
    }

    private static string BuildDefaultSoulName(EnemyConfig enemy)
    {
        string enemyName = enemy != null && !string.IsNullOrWhiteSpace(enemy.enemyName) ? enemy.enemyName.Trim() : "Unknown";
        return $"{enemyName} Soul";
    }

    private static string BuildDefaultDescription(
        EnemyConfig enemy,
        UpgradeRarity rarity,
        float hpBonus,
        float attackBonus,
        float armorBonus,
        float armorPenBonus,
        float speedBonus,
        float effectResistanceBonus,
        WeaponEffect weaponEffect,
        float effectChance,
        float effectMagnitude)
    {
        string enemyName = enemy != null && !string.IsNullOrWhiteSpace(enemy.enemyName) ? enemy.enemyName.Trim() : "Unknown enemy";
        List<string> lines = new List<string>
        {
            $"{enemyName}'s lingering essence. {GetRarityLabel(rarity)} soul."
        };

        List<string> statParts = new List<string>();
        AddStatPart(statParts, "HP", hpBonus);
        AddStatPart(statParts, "ATK", attackBonus);
        AddStatPart(statParts, "DEF", armorBonus);
        AddStatPart(statParts, "PEN", armorPenBonus);
        AddStatPart(statParts, "SPD", speedBonus);
        AddPercentPart(statParts, "RES", effectResistanceBonus);
        if (statParts.Count > 0) lines.Add(string.Join(" | ", statParts));

        if (weaponEffect != WeaponEffect.None && effectChance > 0f)
        {
            ResolvedSoulData preview = new ResolvedSoulData(string.Empty, string.Empty, string.Empty, enemyName, null, rarity, hpBonus, attackBonus, armorBonus, armorPenBonus, speedBonus, effectResistanceBonus, weaponEffect, effectChance, effectMagnitude);
            lines.Add(DescribeWeaponEffect(preview));
        }

        return string.Join("\n", lines);
    }

    private static float InferHpBonus(EnemyConfig enemy, float rarityMultiplier)
    {
        if (enemy == null) return 0f;
        float baseValue = enemy.hp >= 120f || enemy.armor >= 8f ? enemy.hp * 0.08f : enemy.hp * 0.04f;
        return RoundBonus(Mathf.Max(0f, baseValue) * rarityMultiplier);
    }

    private static float InferAttackBonus(EnemyConfig enemy, float rarityMultiplier)
    {
        if (enemy == null) return 0f;
        float baseValue = enemy.atk * (enemy.hp <= 80f ? 0.22f : 0.15f);
        return RoundBonus(Mathf.Max(0f, baseValue) * rarityMultiplier);
    }

    private static float InferArmorBonus(EnemyConfig enemy, float rarityMultiplier)
    {
        if (enemy == null) return 0f;
        float baseValue = enemy.armor > 0f ? enemy.armor * 0.22f : 0f;
        return RoundBonus(baseValue * rarityMultiplier);
    }

    private static float InferArmorPenBonus(EnemyConfig enemy, float rarityMultiplier)
    {
        if (enemy == null) return 0f;
        float baseValue = 0f;
        if (enemy.armorPenetration > 0f)
        {
            baseValue = enemy.armorPenetration * 0.45f;
        }
        else if (enemy.hp < Mathf.Max(25f, enemy.atk * 10f) && enemy.speed >= 5.5f)
        {
            baseValue = 0.35f;
        }

        return RoundBonus(baseValue * rarityMultiplier);
    }

    private static float InferSpeedBonus(EnemyConfig enemy, float rarityMultiplier)
    {
        if (enemy == null) return 0f;
        float baseValue = enemy.speed >= 5.5f || enemy.dodgeRate >= 0.12f ? enemy.speed * 0.12f : enemy.speed * 0.05f;
        return RoundBonus(baseValue * rarityMultiplier);
    }

    private static float InferEffectResistanceBonus(EnemyConfig enemy, float rarityMultiplier)
    {
        if (enemy == null) return 0f;
        float baseValue = enemy.effectResistance > 0f ? enemy.effectResistance * 0.4f : 0f;
        return Mathf.Clamp(RoundBonus(baseValue * rarityMultiplier), 0f, 0.3f);
    }

    private static WeaponEffect InferWeaponEffect(EnemyConfig enemy)
    {
        if (enemy == null) return WeaponEffect.None;

        WeaponEffect converted = ConvertStatusToWeaponEffect(enemy.onHitEffect);
        if (converted != WeaponEffect.None) return converted;

        switch (enemy.bossArchetype)
        {
            case BossArchetype.Bear: return WeaponEffect.Bleed;
            case BossArchetype.SpiderQueen: return WeaponEffect.Poison;
            case BossArchetype.FireDragon: return WeaponEffect.Burn;
            case BossArchetype.DarkKing: return WeaponEffect.Stun;
            case BossArchetype.DarkKnight: return WeaponEffect.Blind;
            default: return WeaponEffect.None;
        }
    }

    private static float InferWeaponEffectChance(EnemyConfig enemy, WeaponEffect effect)
    {
        if (enemy == null || effect == WeaponEffect.None) return 0f;
        float baseChance = enemy.effectChance > 0f ? enemy.effectChance * 0.55f : 0.08f;
        if (enemy.isBoss || enemy.bossArchetype != BossArchetype.None) baseChance += 0.04f;
        return Mathf.Clamp(baseChance, 0.04f, 0.22f);
    }

    private static float InferWeaponEffectMagnitude(EnemyConfig enemy, WeaponEffect effect, float rarityMultiplier)
    {
        if (enemy == null || effect == WeaponEffect.None) return 0f;

        float baseValue = enemy.effectDuration > 0f ? enemy.effectDuration : 1.5f;
        switch (effect)
        {
            case WeaponEffect.Stun:
            case WeaponEffect.Blind:
                baseValue = enemy.effectDuration > 0f ? enemy.effectDuration : 1.2f;
                break;
            case WeaponEffect.Burn:
            case WeaponEffect.Poison:
            case WeaponEffect.Bleed:
                baseValue = Mathf.Max(1f, enemy.atk * 0.18f);
                break;
            case WeaponEffect.Execute:
                baseValue = 0.1f;
                break;
            case WeaponEffect.LowHpDamageBoost:
                baseValue = 1.25f;
                break;
        }

        return RoundBonus(baseValue * Mathf.Clamp(rarityMultiplier, 1f, 1.7f));
    }

    private static void AddStatPart(List<string> parts, string label, float value)
    {
        if (parts == null || Mathf.Approximately(value, 0f)) return;
        parts.Add($"{label} {FormatSigned(value)}");
    }

    private static void AddPercentPart(List<string> parts, string label, float value)
    {
        if (parts == null || Mathf.Approximately(value, 0f)) return;
        parts.Add($"{label} {FormatSignedPercent(value)}");
    }

    private static string FormatSigned(float value)
    {
        return GameTextFormatter.FormatSignedWhole(value);
    }

    private static string FormatSignedPercent(float value)
    {
        int percent = Mathf.RoundToInt(value * 100f);
        return percent >= 0 ? $"+{percent}%" : $"{percent}%";
    }

    private static float RoundBonus(float value)
    {
        return Mathf.Round(value * 100f) / 100f;
    }
}
