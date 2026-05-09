using System;

public enum GameArea 
{ 
    Base, 
    Area 
}

public enum EquipmentSlot 
{ 
    Weapon,
    Helmet, 
    Armor, 
    Pants, 
    Boots, 
    Accessory 
}

public enum ItemCategory 
{ 
    Equipment, 
    Consumable, 
    Material 
}

public enum ItemRarity 
{ 
    Common,  
    Rare,    
    Epic,    
    Ancient, 
    Mythic   
}

public enum ConsumableEffect 
{ 
    None, 
    HealHP, 
    BuffAttack, 
    BuffSpeed, 
    BuffMaxHP 
}

public enum StatUpgradeType 
{ 
    MaxHP, 
    Attack, 
    Armor, 
    ArmorPenetration,
    Speed, 
    CritChance, 
    CritDamage, 
    DoubleAttackRate, 
    DodgeRate, 
    Accuracy,
    EffectResistance
}

public enum UpgradeRarity
{
    Common,
    Rare,
    Epic,
    Legend,
    Ancient,
    Mythic
}

public enum BossArchetype
{
    None,
    GateCaptain,
    Bear,
    SpiderQueen,
    TideSovereign,
    FireDragon,
    GraveMatron,
    DarkKing,
    DarkKnight
}

public enum GameState 
{ 
    MainMenu, 
    Combat, 
    LevelUpChoice, 
    SkillTree
}

public enum QuickTimeResult
{
    None,
    Miss,
    Good,
    Perfect
}

public enum WeaponEffect
{
    None,
    Stun,               
    Blind,              
    Burn,               
    HealOverTime,       
    Execute,            
    LowHpDamageBoost,
    Poison,
    Bleed
}

public enum StatusEffectType
{
    None,
    Stun,           
    Burn,           
    Poison,         
    Bleed,          
    Blind,          
    AttackBuff,     
    DefenseBuff,    
    SpeedBuff,      
    Regeneration,   
    Invincible      
}

public enum SkillRarity
{
    D,
    C,
    B,
    A,
    S,
    SS
}

public enum CombatSkillEffectType
{
    Damage,
    MultiHit,
    Heal,
    ApplyStatus,
    CleanseSelf,
    BuffSelf
}

public enum EndlessNodeType
{
    None,
    Start,
    Combat,
    Elite,
    Boss,
    Shop,
    Buff,
    Skill,
    Soul,
    Heal,
    Treasure
}

public enum EndlessShopOfferType
{
    None,
    Equipment,
    Skill,
    Soul,
    Buff
}
