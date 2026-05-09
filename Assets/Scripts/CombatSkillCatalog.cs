using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GachaRarityWeight
{
    public SkillRarity rarity = SkillRarity.D;
    [Min(0f)]
    public float weight = 1f;
}

[CreateAssetMenu(fileName = "NewCombatSkillCatalog", menuName = "GameData/Combat Skill Catalog")]
public class CombatSkillCatalog : ScriptableObject
{
    [Min(0)]
    public int gachaRollCost = CombatSkillUtility.GachaRollCost;
    public CombatSkillDefinition[] gachaSkills;
    public GachaRarityWeight[] rarityWeights =
    {
        new GachaRarityWeight { rarity = SkillRarity.D, weight = 54.8f },
        new GachaRarityWeight { rarity = SkillRarity.C, weight = 28f },
        new GachaRarityWeight { rarity = SkillRarity.B, weight = 12f },
        new GachaRarityWeight { rarity = SkillRarity.A, weight = 4f },
        new GachaRarityWeight { rarity = SkillRarity.S, weight = 1f },
        new GachaRarityWeight { rarity = SkillRarity.SS, weight = 0.2f }
    };

    public bool HasGachaSkills => gachaSkills != null && gachaSkills.Length > 0;

    public List<CombatSkillDefinition> GetGachaPool()
    {
        List<CombatSkillDefinition> skills = new List<CombatSkillDefinition>();
        if (gachaSkills == null) return skills;

        for (int i = 0; i < gachaSkills.Length; i++)
        {
            CombatSkillDefinition normalized = NormalizeCatalogSkill(gachaSkills[i], i);
            if (normalized != null) skills.Add(normalized);
        }

        return skills;
    }

    public CombatSkillDefinition FindGachaSkill(string skillId)
    {
        string normalizedId = CombatSkillUtility.NormalizeSkillId(skillId);
        if (string.IsNullOrWhiteSpace(normalizedId) || gachaSkills == null) return null;

        for (int i = 0; i < gachaSkills.Length; i++)
        {
            CombatSkillDefinition skill = NormalizeCatalogSkill(gachaSkills[i], i);
            if (skill != null && string.Equals(CombatSkillUtility.NormalizeSkillId(skill.skillId), normalizedId, StringComparison.OrdinalIgnoreCase))
            {
                return skill;
            }
        }

        return null;
    }

    public CombatSkillDefinition RollGachaSkill()
    {
        return RollGachaSkill(RollRarity(), false);
    }

    public CombatSkillDefinition RollGachaSkill(SkillRarity rarity)
    {
        return RollGachaSkill(rarity, true);
    }

    private CombatSkillDefinition RollGachaSkill(SkillRarity rolledRarity, bool requireRarity)
    {
        List<CombatSkillDefinition> pool = GetGachaPool();
        if (pool.Count == 0) return null;

        List<CombatSkillDefinition> candidates = new List<CombatSkillDefinition>();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null && pool[i].rarity == rolledRarity) candidates.Add(pool[i]);
        }

        if (requireRarity && candidates.Count == 0) return null;
        if (candidates.Count == 0) candidates.AddRange(pool);
        return candidates.Count > 0 ? CombatSkillUtility.Clone(candidates[UnityEngine.Random.Range(0, candidates.Count)]) : null;
    }

    public SkillRarity RollRarity()
    {
        if (rarityWeights == null || rarityWeights.Length == 0) return CombatSkillUtility.RollRarity();

        float totalWeight = 0f;
        for (int i = 0; i < rarityWeights.Length; i++)
        {
            if (rarityWeights[i] != null) totalWeight += Mathf.Max(0f, rarityWeights[i].weight);
        }

        if (totalWeight <= 0f) return CombatSkillUtility.RollRarity();

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        for (int i = 0; i < rarityWeights.Length; i++)
        {
            if (rarityWeights[i] == null) continue;
            float weight = Mathf.Max(0f, rarityWeights[i].weight);
            if (weight <= 0f) continue;
            if (roll < weight) return rarityWeights[i].rarity;
            roll -= weight;
        }

        return rarityWeights[rarityWeights.Length - 1] != null ? rarityWeights[rarityWeights.Length - 1].rarity : SkillRarity.D;
    }

    private CombatSkillDefinition NormalizeCatalogSkill(CombatSkillDefinition skill, int index)
    {
        if (skill == null) return null;

        CombatSkillDefinition clone = CombatSkillUtility.Clone(skill);
        if (string.IsNullOrWhiteSpace(clone.skillId))
        {
            string sourceName = string.IsNullOrWhiteSpace(clone.skillName) ? $"SKILL_{index + 1}" : clone.skillName;
            clone.skillId = $"GACHA_{NormalizeIdSegment(sourceName)}";
        }

        if (string.IsNullOrWhiteSpace(clone.skillName)) clone.skillName = clone.skillId;
        clone.triggerChance = Mathf.Clamp(clone.triggerChance <= 0f ? 0.04f : clone.triggerChance, 0.005f, 0.2f);
        clone.cooldown = Mathf.Max(0.5f, clone.cooldown <= 0f ? 9f : clone.cooldown);
        clone.castDuration = Mathf.Max(0.1f, clone.castDuration <= 0f ? 0.85f : clone.castDuration);
        clone.powerMultiplier = Mathf.Max(0f, clone.powerMultiplier);
        clone.hitCount = Mathf.Max(1, clone.hitCount);
        return clone;
    }

    private static string NormalizeIdSegment(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "UNKNOWN";
        char[] chars = value.Trim().ToUpperInvariant().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
        }

        return new string(chars).Trim('_');
    }
}
