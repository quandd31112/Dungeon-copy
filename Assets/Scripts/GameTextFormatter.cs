using UnityEngine;

public static class GameTextFormatter
{
    public static string FormatWhole(float value)
    {
        return Mathf.RoundToInt(value).ToString();
    }

    public static string FormatWholeNonZero(float value)
    {
        int rounded = Mathf.RoundToInt(value);
        if (rounded == 0 && !Mathf.Approximately(value, 0f)) return value > 0f ? "1" : "-1";
        return rounded.ToString();
    }

    public static string FormatSignedWhole(float value)
    {
        if (Mathf.Approximately(value, 0f)) return "0";
        string valueText = FormatWholeNonZero(Mathf.Abs(value));
        return value > 0f ? $"+{valueText}" : $"-{valueText}";
    }

    public static string FormatSeconds(float seconds)
    {
        return $"{Mathf.CeilToInt(Mathf.Max(0f, seconds))}s";
    }

    public static string FormatMultiplierPercent(float multiplier)
    {
        return $"{Mathf.RoundToInt(multiplier * 100f)}%";
    }

    public static string FormatPlayerSummary(
        bool showDetailedStats,
        int level, int hp, int maxHp, int atk, int armor, int speed,
        float armorPen, float crit, float critDamage, float doubleAttack, float dodge, float accuracy, float effectResistance,
        int exp, int expToNext, int skillTreePoints, int coins, int gems)
    {
        return showDetailedStats
            ? FormatPlayerStats(atk, armor, armorPen, speed, crit, critDamage, doubleAttack, dodge, accuracy, effectResistance, coins, gems, skillTreePoints)
            : FormatPlayerCompactStats(coins, gems, skillTreePoints);
    }

    public static string FormatPlayerStats(
        int atk, int armor, float armorPen, int speed, float crit, float critDamage, 
        float doubleAttack, float dodge, float accuracy, float effectResistance, int coins, int gems, int skillPoints)
    {
        return
            $"<size=18><color=#7A4A00>Gold: {coins} | Gems: {gems}</color></size>\n" +
            $"<size=16><color=#143A5A>SP: {skillPoints}</color></size>\n\n" +
            $"<b>ATK</b> {atk}\n" +
            $"<b>ARMOR</b> {armor}\n" +
            $"<b>PEN</b> {FormatWholeNonZero(armorPen)}\n" +
            $"<b>SPEED</b> {speed}\n" +
            $"<b>CRIT</b> {Mathf.RoundToInt(crit * 100f)}%\n" +
            $"<b>CRIT DMG</b> {Mathf.RoundToInt(critDamage * 100f)}%\n" +
            $"<b>DOUBLE</b> {Mathf.RoundToInt(doubleAttack * 100f)}%\n" +
            $"<b>DODGE</b> {Mathf.RoundToInt(dodge * 100f)}%\n" +
            $"<b>ACC</b> {Mathf.RoundToInt(accuracy * 100f)}%\n" +
            $"<b>RES</b> {Mathf.RoundToInt(effectResistance * 100f)}%";
    }

    public static string FormatPlayerCompactStats(int coins, int gems, int skillPoints)
    {
        return $"<color=#7A4A00>Gold: {coins}</color> | <color=#143A5A>SP: {skillPoints}</color>";
    }

    public static string FormatEnemySummary(bool showDetailedStats, int level, int hp, int maxHp, int atk, int armor)
    {
        if (level <= 0) return "Safe Zone";
        return showDetailedStats 
            ? $"<b>ATK</b> {atk}\n<b>ARM</b> {armor}" 
            : $"<b>ATK</b> {atk}";
    }
}
