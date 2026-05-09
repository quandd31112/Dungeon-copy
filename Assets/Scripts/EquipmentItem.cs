using System;

[Serializable]
public class EquipmentItem
{
    public string id;
    public ItemConfig config;
    public EquipmentSlot slot;
    
    // --- ĐÃ FIX: Thêm biến category để ShopPanel có thể đọc được ---
    public ItemCategory category; 
    
    public ItemRarity rarity;
    public int level;

    public string setId;
    public string setDisplayName;
    public int setPieceCount;
    public string setBonusDescription;
    public int setBonusRequiredPieces;
    public float setBonusHp;
    public float setBonusAttack;
    public float setBonusArmor;
    public float setBonusArmorPenetration;
    public float setBonusSpeed;
    public float setBonusEffectResistance;
    
    public float hpBonus;
    public float attackBonus;
    public float armorBonus;
    public float armorPenetrationBonus;
    public float speedBonus;
    public float effectResistanceBonus;
    
    public WeaponEffect weaponEffect;
    public float effectChance;
    public float effectMagnitude;
    
    public int buyPrice;
    public int sellPrice;
    public string displayName;

    // --- HỆ THỐNG TÍCH LŨY (STACK) ---
    public int quantity = 1;
    
    // Nếu không phải là Trang bị (Equipment) thì max là 30, ngược lại là 1
    public int MaxStack => (category != ItemCategory.Equipment) ? 30 : 1;

    public static EquipmentItem FromConfig(ItemConfig c)
    {
        EquipmentItem item = new EquipmentItem
        {
            id = Guid.NewGuid().ToString("N"),
            config = c,
            slot = c.slot,
            
            // --- ĐÃ FIX: Gán category từ file cấu hình ---
            category = c.category, 
            
            rarity = c.rarity,
            level = 1,
            setId = c.setId,
            setDisplayName = c.setDisplayName,
            setPieceCount = c.setPieceCount,
            setBonusDescription = c.setBonusDescription,
            setBonusRequiredPieces = c.setBonusRequiredPieces,
            setBonusHp = c.setBonusHp,
            setBonusAttack = c.setBonusAttack,
            setBonusArmor = c.setBonusArmor,
            setBonusArmorPenetration = c.setBonusArmorPenetration,
            setBonusSpeed = c.setBonusSpeed,
            setBonusEffectResistance = c.setBonusEffectResistance,
            hpBonus = c.hpBonus,
            attackBonus = c.attackBonus,
            armorBonus = c.armorBonus,
            armorPenetrationBonus = c.armorPenetrationBonus,
            speedBonus = c.speedBonus,
            effectResistanceBonus = c.effectResistanceBonus,
            weaponEffect = c.weaponEffect,
            effectChance = c.effectChance,
            effectMagnitude = c.effectMagnitude,
            buyPrice = c.buyPrice,
            sellPrice = c.sellPrice,
            displayName = c.itemName,
            quantity = 1 // Mặc định rớt ra là 1 cái
        };
        return item;
    }
}
