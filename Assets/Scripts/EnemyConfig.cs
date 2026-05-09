using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyConfig", menuName = "GameData/Enemy Config")]
public class EnemyConfig : ScriptableObject
{
    public string enemyName;
    public Sprite enemyImage;
    public bool isBoss = false;
    public int level = 1;
    
    [Header("Base Stats")]
    public float hp = 30f;
    public float atk = 5f;
    public float armor = 1f;
    public float armorPenetration = 0f;
    public float speed = 4f;
    
    [Header("Advanced Stats")]
    public float critChance = 0.05f;
    public float critDamage = 1.5f;
    public float doubleAttackRate = 0.0f;
    public float dodgeRate = 0.05f;
    public float accuracy = 0.9f;
    [Range(0f, 0.9f)] public float effectResistance = 0f;

    [Header("On-Hit Effect (Debuff)")]
    public StatusEffectType onHitEffect = StatusEffectType.None;
    [Range(0f, 1f)] public float effectChance = 0f;
    public float effectDuration = 0f;

    [Header("Exclusive Active Skill")]
    public CombatSkillDefinition exclusiveSkill = new CombatSkillDefinition();

    [Header("Boss Framework")]
    public string bossId;
    public BossArchetype bossArchetype = BossArchetype.None;
    public string bossTheme;
    public string bossPassiveName;
    [TextArea(2, 5)] public string bossPassiveDescription;
    public BossSkillDefinition[] bossSkills;
    public int firstClearGoldBonus = 0;
    public ItemConfig[] firstClearRewardItems;
    public string firstClearUnlockText;
    public string echoName;
    [Range(0.1f, 1f)] public float echoHpMultiplier = 0.6f;
    [Range(0.1f, 1f)] public float echoAttackMultiplier = 0.7f;
    [Range(0.1f, 1f)] public float echoArmorMultiplier = 0.65f;
    [Range(0.1f, 1f)] public float echoPenMultiplier = 0.7f;
    [Range(0.1f, 1f)] public float echoSpeedMultiplier = 0.9f;
    [Range(0.1f, 1f)] public float echoExpMultiplier = 0.55f;
    [Range(0.1f, 1f)] public float echoGoldMultiplier = 0.5f;
    [Range(0.05f, 1f)] public float echoLootMultiplier = 0.35f;
    [Range(0f, 1f)] public float echoSpawnChance = 0.35f;

    [Header("Rewards")]
    public int expReward = 15;
    
    [Tooltip("Minimum gold dropped when this enemy dies.")]
    public int minGoldReward = 10;
    
    [Tooltip("Maximum gold dropped when this enemy dies.")]
    public int maxGoldReward = 20;
    
    public LootDrop[] lootTable; 

    [Header("Soul Reward")]
    public EnemySoulDefinition soul = new EnemySoulDefinition();
}
