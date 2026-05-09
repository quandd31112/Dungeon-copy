using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct GlossaryEntry
{
    public readonly string Title;
    public readonly string Body;

    public GlossaryEntry(string title, string body)
    {
        Title = string.IsNullOrWhiteSpace(title) ? string.Empty : title.Trim();
        Body = string.IsNullOrWhiteSpace(body) ? string.Empty : body.Trim();
    }
}

public static class GlossaryDatabase
{
    private static readonly Dictionary<string, GlossaryEntry> Entries = new Dictionary<string, GlossaryEntry>(StringComparer.OrdinalIgnoreCase)
    {
        ["HP"] = new GlossaryEntry("HP", "Current life. When it reaches 0, the player dies and returns to base after the respawn delay."),
        ["ATK"] = new GlossaryEntry("ATK", "Base damage dealt before crits, defense reduction, armor penetration and special effects are applied."),
        ["DEF"] = new GlossaryEntry("DEF", "Flat damage reduction. Higher defense lowers incoming physical damage, but armor penetration can cut through part of it."),
        ["PEN"] = new GlossaryEntry("PEN", "Armor Penetration. Ignores part of the target's defense before damage is calculated. Strong against tanky enemies."),
        ["SPD"] = new GlossaryEntry("SPD", "Action speed. Higher speed makes your cadence fill faster so you attack more often."),
        ["CRT"] = new GlossaryEntry("CRT", "Critical Chance. Gives a chance for an attack to become a crit and use your critical damage multiplier."),
        ["CDMG"] = new GlossaryEntry("CDMG", "Critical Damage. Multiplies damage when a critical hit happens. Higher CDMG makes every crit hit harder."),
        ["DOUBLE"] = new GlossaryEntry("DOUBLE", "Double Attack. Gives a chance to strike a second time after a successful hit."),
        ["DODGE"] = new GlossaryEntry("DODGE", "Chance to avoid an incoming attack entirely. Dodged hits deal no damage and do not apply on-hit effects."),
        ["ACC"] = new GlossaryEntry("ACC", "Accuracy. Determines how reliably attacks connect. Low accuracy increases the chance to miss or be dodged."),
        ["RES"] = new GlossaryEntry("RES", "Effect Resistance. Reduces the final chance for enemy debuffs to land on you. High RES makes stun, blind, poison and similar effects less reliable."),
        ["DOT"] = new GlossaryEntry("DOT", "Damage Over Time. Repeated damage that ticks every second instead of hitting all at once. Burn, poison and bleed are DOT effects."),
        ["CRIT_OVERFLOW"] = new GlossaryEntry("Crit Overflow", "When raw crit chance goes above the soft cap, the extra value is converted into bonus critical damage instead of wasting the roll."),
        ["DOUBLE_OVERFLOW"] = new GlossaryEntry("Double Overflow", "When raw double-attack chance goes above the soft cap, the overflow is converted into bonus power for the second hit."),
        ["BURN"] = new GlossaryEntry("Burn", "A DOT debuff that deals fire damage every second for its duration."),
        ["POISON"] = new GlossaryEntry("Poison", "A DOT debuff that deals toxic damage every second for its duration."),
        ["BLEED"] = new GlossaryEntry("Bleed", "A DOT debuff that causes the target to lose HP every second for its duration."),
        ["STUN"] = new GlossaryEntry("Stun", "The target cannot act while stunned. One of the strongest control effects in the game."),
        ["BLIND"] = new GlossaryEntry("Blind", "Severely lowers hit reliability, making attacks much more likely to fail."),
        ["REGEN"] = new GlossaryEntry("Regeneration", "Restores HP every second while the buff is active."),
        ["EXEC"] = new GlossaryEntry("Execute", "Instantly kills enemies below a specific HP threshold when the effect triggers."),
        ["LOW_HP_DMG"] = new GlossaryEntry("Low HP Damage Boost", "Increases damage while the owner's current HP is below the defined low-life threshold."),
        ["BOSS"] = new GlossaryEntry("Boss", "A major enemy for its zone. Bosses have stronger stats, unique pressure in combat, and should be treated as milestone fights."),
        ["SOUL"] = new GlossaryEntry("Soul", "A passive essence earned by defeating the same enemy 20 times. Socket one soul to gain stats and sometimes a themed combat effect."),
        ["SOUL_SOCKET"] = new GlossaryEntry("Soul Socket", "The active slot for your equipped soul. Only one soul can be socketed at a time, so choose the bonus that best fits your build.")
    };

    public static TooltipContent GetTooltip(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return default;
        return Entries.TryGetValue(key.Trim(), out GlossaryEntry entry)
            ? new TooltipContent(entry.Title, entry.Body)
            : new TooltipContent(key.Trim(), "No glossary entry available yet.");
    }

    public static TooltipContent GetStatTooltip(StatUpgradeType statType)
    {
        return GetTooltip(GetStatKey(statType));
    }

    public static TooltipContent GetStatusTooltip(StatusEffectType effect)
    {
        return effect switch
        {
            StatusEffectType.Burn => GetTooltip("BURN"),
            StatusEffectType.Poison => GetTooltip("POISON"),
            StatusEffectType.Bleed => GetTooltip("BLEED"),
            StatusEffectType.Stun => GetTooltip("STUN"),
            StatusEffectType.Blind => GetTooltip("BLIND"),
            StatusEffectType.Regeneration => GetTooltip("REGEN"),
            StatusEffectType.AttackBuff => new TooltipContent("Attack Buff", "Increases attack for a limited duration."),
            StatusEffectType.DefenseBuff => new TooltipContent("Defense Buff", "Increases defense for a limited duration."),
            StatusEffectType.SpeedBuff => new TooltipContent("Speed Buff", "Increases action speed for a limited duration."),
            StatusEffectType.Invincible => new TooltipContent("Invincible", "The target ignores incoming damage while this buff lasts."),
            _ => new TooltipContent(effect.ToString(), "Temporary combat effect.")
        };
    }

    public static TooltipContent GetWeaponEffectTooltip(WeaponEffect effect)
    {
        return effect switch
        {
            WeaponEffect.Burn => GetTooltip("BURN"),
            WeaponEffect.Poison => GetTooltip("POISON"),
            WeaponEffect.Bleed => GetTooltip("BLEED"),
            WeaponEffect.Stun => GetTooltip("STUN"),
            WeaponEffect.Blind => GetTooltip("BLIND"),
            WeaponEffect.Execute => GetTooltip("EXEC"),
            WeaponEffect.LowHpDamageBoost => GetTooltip("LOW_HP_DMG"),
            WeaponEffect.HealOverTime => GetTooltip("REGEN"),
            _ => new TooltipContent(effect.ToString(), "Special weapon effect.")
        };
    }

    public static TooltipContent GetConsumableTooltip(ConsumableEffect effect)
    {
        return effect switch
        {
            ConsumableEffect.HealHP => new TooltipContent("Heal", "Restores HP instantly when used."),
            ConsumableEffect.BuffAttack => new TooltipContent("Attack Buff", "Temporarily increases ATK."),
            ConsumableEffect.BuffSpeed => new TooltipContent("Speed Buff", "Temporarily increases SPD."),
            ConsumableEffect.BuffMaxHP => new TooltipContent("Max HP Buff", "Temporarily increases maximum HP."),
            _ => new TooltipContent("Consumable", "Single-use item effect.")
        };
    }

    public static string BuildCodexBody()
    {
        List<string> lines = new List<string>
        {
            "<b>Core Stats</b>",
            FormatCodexLine("HP"),
            FormatCodexLine("ATK"),
            FormatCodexLine("DEF"),
            FormatCodexLine("PEN"),
            FormatCodexLine("SPD"),
            "",
            "<b>Combat Chances</b>",
            FormatCodexLine("CRT"),
            FormatCodexLine("CDMG"),
            FormatCodexLine("DOUBLE"),
            FormatCodexLine("DODGE"),
            FormatCodexLine("ACC"),
            FormatCodexLine("RES"),
            "",
            "<b>Advanced Rules</b>",
            FormatCodexLine("DOT"),
            FormatCodexLine("CRIT_OVERFLOW"),
            FormatCodexLine("DOUBLE_OVERFLOW"),
            "",
            "<b>Debuffs and Effects</b>",
            FormatCodexLine("BURN"),
            FormatCodexLine("POISON"),
            FormatCodexLine("BLEED"),
            FormatCodexLine("STUN"),
            FormatCodexLine("BLIND"),
            FormatCodexLine("REGEN"),
            FormatCodexLine("EXEC"),
            FormatCodexLine("LOW_HP_DMG"),
            "",
            "<b>Enemies</b>",
            FormatCodexLine("BOSS"),
            "",
            "<b>Souls</b>",
            FormatCodexLine("SOUL"),
            FormatCodexLine("SOUL_SOCKET")
        };

        return string.Join("\n", lines);
    }

    public static string GetStatKey(StatUpgradeType statType)
    {
        return statType switch
        {
            StatUpgradeType.MaxHP => "HP",
            StatUpgradeType.Attack => "ATK",
            StatUpgradeType.Armor => "DEF",
            StatUpgradeType.ArmorPenetration => "PEN",
            StatUpgradeType.Speed => "SPD",
            StatUpgradeType.CritChance => "CRT",
            StatUpgradeType.CritDamage => "CDMG",
            StatUpgradeType.DoubleAttackRate => "DOUBLE",
            StatUpgradeType.DodgeRate => "DODGE",
            StatUpgradeType.Accuracy => "ACC",
            StatUpgradeType.EffectResistance => "RES",
            _ => statType.ToString()
        };
    }

    private static string FormatCodexLine(string key)
    {
        TooltipContent content = GetTooltip(key);
        return $"<b>{content.Title}</b>\n<size=78%>{content.Body}</size>";
    }
}
