using UnityEngine;

[CreateAssetMenu(fileName = "NewItemConfig", menuName = "GameData/Item Config")]
public class ItemConfig : ScriptableObject
{
    public string itemName;
    public Sprite itemIcon;
    public EquipmentSlot slot;
    public ItemCategory category;
    public ItemRarity rarity;

    [Header("Equipment Set")]
    public string setId;
    public string setDisplayName;
    public int setPieceCount;
    [TextArea(2, 4)] public string setBonusDescription;
    public int setBonusRequiredPieces;
    public float setBonusHp;
    public float setBonusAttack;
    public float setBonusArmor;
    public float setBonusArmorPenetration;
    public float setBonusSpeed;
    public float setBonusEffectResistance;

    [Header("Equipment Base Stats")]
    public float hpBonus;
    public float attackBonus;
    public float armorBonus;
    public float armorPenetrationBonus;
    public float speedBonus;
    public float effectResistanceBonus;

    [Header("Passive/Weapon Effects")]
    public WeaponEffect weaponEffect;
    public float effectChance;
    public float effectMagnitude;

    [Header("Economy")]
    public int buyPrice;
    public int sellPrice;

    [Header("Consumable / Effect")]
    public ConsumableEffect effectType;
    public float effectAmount;
    public float effectDuration; 
}
