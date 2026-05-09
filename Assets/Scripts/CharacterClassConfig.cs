using UnityEngine;

[CreateAssetMenu(fileName = "NewClassConfig", menuName = "GameData/Character Class")]
public class CharacterClassConfig : ScriptableObject
{
    public string className;
    public Sprite classIcon;
    [TextArea] public string description;

    [Header("Base Stats")]
    public float initialMaxHP = 100f;
    public float initialAttack = 10f;
    public float initialArmor = 5f;
    public float initialArmorPenetration = 0f;
    public float initialSpeed = 5f;
    public float initialCritChance = 0.05f;
    public float initialCritDamage = 1.5f;
    public float initialDoubleAttackRate = 0.05f;
    public float initialDodgeRate = 0.05f;
    public float initialAccuracy = 0.95f;
    public float initialEffectResistance = 0f;

    [Header("Exclusive Active Skill")]
    public CombatSkillDefinition exclusiveSkill = new CombatSkillDefinition();

    [Header("Class-Specific Pools")]
    [Tooltip("Random buff pool used when this class levels up.")]
    public UpgradeOption[] levelUpOptions; 
    
    [Tooltip("Fixed stat nodes used by this class skill tree.")]
   [Header("Skill Tree Data")]
    public SkillNodeConfig[] skillTreeConfig;

    private void OnEnable()
    {
        UpgradeOptionMetadata.Decorate(levelUpOptions);
    }

    private void OnValidate()
    {
        UpgradeOptionMetadata.Decorate(levelUpOptions);
    }
}
